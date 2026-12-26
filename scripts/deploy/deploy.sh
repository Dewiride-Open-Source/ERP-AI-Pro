#!/usr/bin/env bash

USAGE='Usage: bash scripts/deploy/deploy.sh <tag> [--api-image <image>] [--web-image <image>] [--release-images] [--dry-run]

Deploys the release <tag> of ERP-AI-Pro, such as v0.1.0, to this server. It runs as the deploy account erp-ai-pro in the
deployment checkout /srv/erp-ai-pro/ERP-AI-Pro and holds the lock /srv/erp-ai-pro/deploy.lock, which rollback.sh and the
systemd units share; it refuses to start in the half hour before a restart that an installed update waits for.

Before it changes anything it checks that the tag is a release cut from main and that each of the release'"'"'s three images
carries the provenance and the SBOM that the release workflow signed for that tag and its commit. Then it moves the checkout
to that commit and continues with the commit'"'"'s own deploy script, which checks the release again, pulls the images by
digest, asks the release'"'"'s migrator about the database (it stops at migrations the release does not know), applies
the migrations, writes the release into infra/compose/.env and the one it replaces into .env.previous, rolls the api, web
and proxy containers and waits until the API answers ready. A rollout that fails before any migration of the release was
applied goes back to the replaced release, and one that fails after them stays on the new release for a fix; a rollout of
the release .env already names stays on it.

A server may run an api image, a web image or both of its own in place of the release'"'"'s: images built over this very
release and already on this server (docker load, docker pull), which hold what the release'"'"'s hold at the same paths. This
script finds them by digest, compares the version they state and refuses another image under the version that runs; it never
pulls them and cannot tell who built them, so whoever puts them here checks that first. It writes them into .env as API_IMAGE
and WEB_IMAGE, beside the release'"'"'s values.
Runbook: docs/operations/runbooks/deploy.md

Options:
  --api-image <image>   Run this image of the server'"'"'s own as the api and the migrator, named by its version and its digest:
                        <repository>:1.2.3@sha256:<digest>.
  --web-image <image>   Run this image of the server'"'"'s own as the web app, named the same way.
  --release-images      Run the release'"'"'s own image wherever no option names another. A server that runs images of its own
                        refuses a deployment that names fewer of them without this option.
  --dry-run             Check the release and pull its images, changing neither .env nor the checkout.
  --help                Show this help.'

# shellcheck source=lib/release.sh
source "$(dirname -- "${BASH_SOURCE[0]}")/lib/release.sh"

TAG=''
VERSION=''
COMMIT=''
TARGET=''
CURRENT=''
PREVIOUS_BEFORE=''
ASSETS=''
RETURN_COMMIT=''
CONTINUED=0
MIGRATIONS_PENDING=0
ENV_WRITTEN=0
RELEASE_IMAGES_WANTED=0
declare -A OWN_IMAGES=()

# Until .env names the release, the checkout must stay at the commit .env runs, which a start at boot reads its compose files from.
finish() {
  local status=$?
  # The trap of a second signal would end this function, and the way back with it.
  trap '' HUP INT PIPE TERM
  if [[ -n "$ASSETS" ]]; then
    rm -rf -- "$ASSETS"
  fi
  if (( status != 0 && ! ENV_WRITTEN )) && [[ -n "$RETURN_COMMIT" && "$(head_commit 2> /dev/null || true)" != "$RETURN_COMMIT" ]]; then
    if move_checkout "$RETURN_COMMIT"; then
      log_info "the checkout is back at ${RETURN_COMMIT:0:12}, the commit of the release .env names"
    else
      log_error "cannot move the checkout back to $RETURN_COMMIT; do it before the server restarts: git -C $REPO_ROOT checkout --detach $RETURN_COMMIT"
    fi
  fi
  exit "$status"
}

set_own_image() {
  local option="$1" value="$2" image="${1#--}"
  image="${image%-image}"
  [[ -n "$value" ]] || die "$option requires a value"
  [[ -z "${OWN_IMAGES[$image]:-}" ]] || die "$option names an image twice"
  release_value_valid "${image^^}_IMAGE" "$value" || die "$option: '$(printable "$value")' is not $(release_value_shape "${image^^}_IMAGE")"
  OWN_IMAGES["$image"]="$value"
}

parse_deploy_args() {
  local -a rest=()
  while (( $# > 0 )); do
    case "$1" in
      --api-image | --web-image)
        set_own_image "$1" "${2:-}"
        shift
        ;;
      --api-image=* | --web-image=*) set_own_image "${1%%=*}" "${1#*=}" ;;
      --release-images) RELEASE_IMAGES_WANTED=1 ;;
      *) rest+=("$1") ;;
    esac
    shift
  done
  parse_args "${rest[@]}"
}

read_continuation() {
  local assets="${ERP_DEPLOY_ASSETS:-}" return_commit="${ERP_DEPLOY_RETURN_COMMIT:-}"
  unset ERP_DEPLOY_ASSETS ERP_DEPLOY_RETURN_COMMIT
  if [[ "${ERP_DEPLOY_LOCK_PID:-}" != "$$" ]]; then
    return 0
  fi
  [[ "$return_commit" =~ $COMMIT_PATTERN ]] || die "the deploy script this run continues named no commit to go back to"
  RETURN_COMMIT="$return_commit"
  [[ -n "$assets" && -d "$assets" ]] || die "the deploy script this run continues left no release files behind"
  ASSETS="$assets"
  CONTINUED=1
}

read_release_files() {
  CURRENT="$(release_of_env_file "$ENV_FILE")" || die "fix $ENV_FILE first; nothing was changed"
  PREVIOUS_BEFORE="$(saved_release "$PREVIOUS_ENV_FILE")" \
    || die "fix or remove $PREVIOUS_ENV_FILE first, which only deploy.sh and rollback.sh write; nothing was changed"
  if [[ -z "$CURRENT" && -n "$PREVIOUS_BEFORE" ]]; then
    die "$PREVIOUS_ENV_FILE names the release v${PREVIOUS_BEFORE%% *}, but .env names none; remove .env.previous when no release ran here, or put the running release back into .env"
  fi
}

# Docker finds an image by its digest whatever version is named before it, so the version is compared with the one the image states.
# It keeps one image under a name, so another image under the version that runs has taken the name, and with it the way back, from it.
require_own_images() {
  local image running named stated version
  for image in "${REPLACEABLE_IMAGES[@]}"; do
    named="${OWN_IMAGES[$image]:-}"
    running="$(own_image_of "$CURRENT" "$image")"
    if [[ -z "$named" ]]; then
      if [[ -n "$running" ]] && (( ! RELEASE_IMAGES_WANTED )); then
        die "this server runs an own $image image, $running, and this deployment names none; name the one built over $TAG with --$image-image, or add --release-images to run the release's own $image image again; nothing was changed"
      fi
      continue
    fi
    stated="$(host_docker image inspect --format '{{index .Config.Labels "org.opencontainers.image.version"}}' "$named")" \
      || die "Docker finds no $image image $named here (see its error above); put it on this server first (docker load or docker pull); nothing was changed"
    version="${named%@*}"
    [[ "$stated" == "${version##*:}" ]] \
      || die "the $image image with the digest ${named##*@} states the version '$(printable "$stated")', not ${version##*:}; nothing was changed"
    if [[ "$version" == "${running%@*}" && "$named" != "$running" ]]; then
      die "the $image image $version runs here with the digest ${running##*@}, and this deployment names another image of that version; build it under a version of its own, and load the running one again, which the way back needs; nothing was changed"
    fi
    log_info "this server's own $image image: $named"
  done
}

find_release() {
  log_step "Release $TAG"
  if (( ! CONTINUED )); then
    repo_git fetch --quiet --tags origin || die "cannot fetch main and the tags from origin; nothing was changed"
  fi
  COMMIT="$(release_commit "$TAG")" || die "origin has no tag $TAG, so no such release exists"
  require_on_main "$COMMIT" "$TAG"
  log_info "$TAG is commit $COMMIT on main"
}

verify_release() {
  local image
  if (( ! CONTINUED )); then
    ASSETS="$(mktemp -d -t erp-ai-pro-release.XXXXXXXX)" || die "cannot create a private folder for the release's files"
    log_step "Downloading the release files of $TAG"
    download_release_assets "$TAG" "$ASSETS" || die "nothing was changed"
  fi
  TARGET="$(release_of_file "$ASSETS/$RELEASE_IMAGES_ASSET")" \
    || die "$RELEASE_IMAGES_ASSET of $TAG is not exactly the four release values; nothing was changed"
  [[ "${TARGET%% *}" == "$VERSION" ]] \
    || die "$RELEASE_IMAGES_ASSET of $TAG names the version ${TARGET%% *}, not $VERSION; nothing was changed"
  log_step "Verifying the images of $TAG"
  verify_release_images "$TAG" "$COMMIT" "$ASSETS" "$TARGET" || die "the images of $TAG are not the ones its release workflow built; nothing was pulled or changed"
  for image in "${REPLACEABLE_IMAGES[@]}"; do
    if [[ -n "${OWN_IMAGES[$image]:-}" ]]; then
      TARGET+=" ${image^^}_IMAGE=${OWN_IMAGES[$image]}"
    fi
  done
}

warn_about_host_changes() {
  local changed
  changed="$(repo_git diff --name-only "$1" "$COMMIT" -- infra/host scripts/deploy/bootstrap.sh scripts/deploy/lib/common.sh || true)"
  if [[ -n "$changed" ]]; then
    log_warn "$TAG changes what bootstrap.sh installs ($(paste -sd ' ' - <<< "$changed")): once it runs, the administrator runs the bootstrap again from a clone of $TAG (docs/operations/runbooks/host-setup.md, section Upkeep, Re-running the bootstrap)"
  fi
}

# The release's own script carries on, so a release that changes how it is deployed is deployed its own way.
continue_with_release_script() {
  local script="$REPO_ROOT/scripts/deploy/deploy.sh"
  repo_git cat-file -e "$COMMIT:scripts/deploy/deploy.sh" 2> /dev/null \
    || die "$TAG has no scripts/deploy/deploy.sh to continue with; nothing was changed"
  local head
  head="$(head_commit)" || die "cannot read the commit of the deployment checkout"
  [[ "$head" =~ $COMMIT_PATTERN ]] || die "the deployment checkout is at '$(printable "$head")', which is not a commit"
  RETURN_COMMIT="$head"
  warn_about_host_changes "$RETURN_COMMIT"
  log_step "Continuing with the deploy script of $TAG"
  move_checkout "$COMMIT" || die "cannot move the checkout to $COMMIT"
  export ERP_DEPLOY_ASSETS="$ASSETS" ERP_DEPLOY_RETURN_COMMIT="$RETURN_COMMIT"
  # Under errexit a failed exec ends the shell without its EXIT trap, which must move the checkout back.
  shopt -s execfail
  set +e
  # shellcheck disable=SC2093 # execfail keeps this shell when the exec fails, so the lines below report it
  exec bash -- "$script" "$@"
  set -e
  die "cannot start $script"
}

pull_release_images() {
  local image
  local -a services=()
  for image in "${RELEASE_IMAGES[@]}"; do
    if [[ -z "${OWN_IMAGES[$image]:-}" ]]; then
      services+=("$image")
    fi
  done
  log_step "Pulling the ${services[*]} image(s) of $TAG by digest"
  write_release_file "$ASSETS/candidate.env" "$TARGET" || die "cannot stage the values of $TAG; nothing was changed"
  release_compose "$ASSETS/candidate.env" pull "${services[@]}" || die "cannot pull the images of $TAG; nothing else was changed"
}

ask_migrator() {
  log_step "Asking the migrator of $TAG about the database"
  local status=0
  release_compose "$ASSETS/candidate.env" run --rm -T migrator status || status=$?
  case "$status" in
    0) log_info "the database holds every migration of $TAG, so none will be applied" ;;
    3)
      MIGRATIONS_PENDING=1
      log_info "migrations of $TAG will be applied"
      ;;
    4) die "the migrator of $TAG $(migrator_status_meaning 4), so $TAG is not deployed; deploy that release or a later one, with the images of the server's own that ran on it" ;;
    *) die "the migrator of $TAG $(migrator_status_meaning "$status") (see its output above); nothing was changed" ;;
  esac
}

report_running_release() {
  local status=0
  log_step "Asking the migrator of the running release v${CURRENT%% *} about the database"
  release_compose '' run --rm -T migrator status || status=$?
  case "$status" in
    0) log_info "the running release v${CURRENT%% *} finds the database as it expects" ;;
    4) log_error "the database now holds migrations of $TAG that the running release v${CURRENT%% *} does not know, the ones applied before the failure; fix forward with a new release or restore the database (docs/operations/runbooks/migrations.md, section Recovering from a bad migration)" ;;
    *) log_error "the migrator of the running release v${CURRENT%% *} $(migrator_status_meaning "$status")" ;;
  esac
}

migrate_database() {
  log_step "Applying the migrations of $TAG"
  local status=0
  release_compose "$ASSETS/candidate.env" run --rm -T migrator migrate || status=$?
  if (( status == 0 )); then
    return 0
  fi
  log_error "the migrator of $TAG failed with exit $status (see its output above); the running containers were not touched"
  if [[ -n "$RETURN_COMMIT" ]]; then
    if move_checkout "$RETURN_COMMIT"; then
      log_info "the checkout is back at ${RETURN_COMMIT:0:12}, the commit of the release .env names"
    else
      die "cannot move the checkout back to $RETURN_COMMIT; do it before the server restarts: git -C $REPO_ROOT checkout --detach $RETURN_COMMIT"
    fi
  fi
  if [[ -n "$CURRENT" ]]; then
    report_running_release
  fi
  die "$TAG was not deployed"
}

stop_recording() {
  log_error "$1"
  if (( MIGRATIONS_PENDING )) && [[ -n "$CURRENT" ]]; then
    if [[ -n "$RETURN_COMMIT" ]]; then
      move_checkout "$RETURN_COMMIT" \
        || die "cannot move the checkout back to $RETURN_COMMIT; do it before the server restarts: git -C $REPO_ROOT checkout --detach $RETURN_COMMIT"
      log_info "the checkout is back at ${RETURN_COMMIT:0:12}, the commit of the release .env names"
    fi
    report_running_release
  fi
  if (( MIGRATIONS_PENDING )); then
    die "$TAG was not deployed, but its migrations were applied, which the running release may not know; free what stopped the write, such as disk space, and deploy $TAG again at once, or restore the database (docs/operations/runbooks/migrations.md, section Recovering from a bad migration)"
  fi
  die "$TAG was not deployed"
}

restore_previous_file() {
  if [[ -n "$PREVIOUS_BEFORE" ]]; then
    write_release_file "$PREVIOUS_ENV_FILE" "$PREVIOUS_BEFORE"
  else
    rm -f -- "$PREVIOUS_ENV_FILE"
  fi
}

record_release() {
  log_step "Writing $TAG into .env"
  if [[ "$CURRENT" == "$TARGET" ]]; then
    log_info ".env names $TAG already, so .env.previous keeps the release it names"
  else
    if [[ -n "$CURRENT" ]]; then
      write_release_file "$PREVIOUS_ENV_FILE" "$CURRENT" \
        || stop_recording "cannot keep the running release in $PREVIOUS_ENV_FILE; .env and the containers were not changed"
      log_info "kept the running release $(release_name "$CURRENT") in .env.previous for rollback.sh"
    fi
    if ! write_env_release "$ENV_FILE" "$TARGET"; then
      restore_previous_file || log_error "cannot put $PREVIOUS_ENV_FILE back as it was"
      stop_recording "cannot write $TAG into $ENV_FILE; the containers were not changed"
    fi
  fi
  ENV_WRITTEN=1
}

go_back() {
  local previous="$1" version="${1%% *}" commit
  commit="$(release_commit "v$version")" || die "$TAG did not become ready, and no tag v$version tells the commit to go back to, so the server stays on $TAG"
  move_checkout "$commit" || die "$TAG did not become ready, and the checkout cannot move to v$version, so the server stays on $TAG"
  if ! write_env_release "$ENV_FILE" "$previous"; then
    move_checkout "$COMMIT" || log_error "cannot move the checkout back to $COMMIT, the commit of $TAG, which .env names"
    die "$TAG did not become ready, and v$version cannot be written into .env, so the server stays on $TAG"
  fi
  restore_previous_file || log_error "cannot put $PREVIOUS_ENV_FILE back as it was before this run"
  if roll_out; then
    die "$TAG did not become ready (see the errors above), so the server went back to $(release_name "$previous"), whose API answers $READINESS_STATE"
  fi
  die "$TAG did not become ready, and going back to v$version failed too; see docs/operations/runbooks/deploy.md, section When a rollout fails"
}

failed_rollout() {
  local previous status=0
  if (( MIGRATIONS_PENDING )); then
    die "$TAG did not become ready after its migrations were applied, which no earlier release knows, so the server stays on $TAG; fix forward with a new release or restore the database (docs/operations/runbooks/deploy.md, section When a rollout fails)"
  fi
  if [[ "$CURRENT" == "$TARGET" ]]; then
    die "$TAG did not become ready, and .env named it before this run, so the server stays on $TAG with .env, .env.previous and the checkout as they were; its containers stay for diagnosis: docker compose -f compose.yaml -f compose.production.yaml logs api web proxy"
  fi
  previous="$(saved_release "$PREVIOUS_ENV_FILE")" || die "$TAG did not become ready, and $PREVIOUS_ENV_FILE cannot be read, so the server stays on $TAG"
  if [[ -z "$previous" || "$previous" == "$TARGET" ]]; then
    die "$TAG did not become ready, and no other release ran here to go back to; its containers stay for diagnosis: docker compose -f compose.yaml -f compose.production.yaml logs api web proxy"
  fi
  log_step "Going back to $(release_name "$previous")"
  release_compose "$PREVIOUS_ENV_FILE" run --rm -T migrator status || status=$?
  if (( status != 0 )); then
    die "$TAG did not become ready, and the migrator of v${previous%% *} $(migrator_status_meaning "$status"), so the server stays on $TAG; see docs/operations/runbooks/deploy.md, section When a rollout fails"
  fi
  go_back "$previous"
}

succeeded() {
  local previous
  previous="$(saved_release "$PREVIOUS_ENV_FILE" 2> /dev/null || true)"
  if [[ "$READINESS_STATE" == Degraded ]]; then
    log_warn "the API answers Degraded: it serves, but a dependency that only degrades it, App Configuration or the attachments storage, does not answer; see docker compose -f compose.yaml -f compose.production.yaml logs api"
  fi
  log_step "Removing the images of older releases"
  prune_release_images "$TARGET" "$previous" "$CURRENT" "$PREVIOUS_BEFORE"
  printf 'deployed %s (commit %s): the API answers %s\n' "$(release_name "$TARGET")" "${COMMIT:0:12}" "$READINESS_STATE"
  exit 0
}

main() {
  trap finish EXIT
  trap 'exit 129' HUP
  trap 'exit 130' INT
  trap 'exit 141' PIPE
  trap 'exit 143' TERM
  read_continuation
  local -a arguments=("$@")
  parse_deploy_args "$@"
  (( ${#ARGS[@]} == 1 )) || die "name the one release tag to deploy, such as v0.1.0 (see --help)"
  TAG="${ARGS[0]}"
  VERSION="$(release_version_of_tag "$TAG")" || die "'$(printable "$TAG")' is not a release tag such as v0.1.0"
  require_command git docker gh curl flock mktemp setsid
  require_release_host
  acquire_release_lock
  refuse_before_the_nightly_restart
  read_release_files
  require_own_images
  require_gh_version || die "nothing was changed"
  find_release
  require_clean_checkout
  verify_release

  local head
  head="$(head_commit)" || die "cannot read the commit of the deployment checkout"
  if [[ "$head" != "$COMMIT" ]]; then
    if (( CONTINUED )); then
      die "the deploy script of $TAG runs, but the checkout is at ${head:0:12}, not at $TAG's ${COMMIT:0:12}"
    elif (( DRY_RUN )); then
      warn_about_host_changes "$head"
      log_info "a deployment moves the checkout from ${head:0:12} to ${COMMIT:0:12} and continues with the deploy script of $TAG; this dry run pulls with the compose files of ${head:0:12}"
    else
      continue_with_release_script "${arguments[@]}"
    fi
  fi

  pull_release_images
  if (( DRY_RUN )); then
    printf 'dry run: %s (commit %s) is verified and its images are pulled; .env and the checkout are unchanged\n' "$(release_name "$TARGET")" "${COMMIT:0:12}"
    exit 0
  fi
  ask_migrator
  migrate_database
  record_release
  log_step "Rolling the api, web and proxy containers to $(release_name "$TARGET")"
  if roll_out; then
    succeeded
  fi
  failed_rollout
}

main "$@"
