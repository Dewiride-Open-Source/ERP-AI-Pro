#!/usr/bin/env bash

if [[ -n "${ERP_DEPLOY_RELEASE_SH_LOADED:-}" ]]; then
  return 0
fi
readonly ERP_DEPLOY_RELEASE_SH_LOADED=1

# shellcheck source=lib/common.sh
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

readonly RELEASE_REPOSITORY='Dewiride-Open-Source/ERP-AI-Pro'
# With --bundle, gh compares the repository by name alone, and a name can pass to another repository; its id cannot.
readonly RELEASE_REPOSITORY_ID='1377214678'
readonly RELEASE_REGISTRY='ghcr.io/dewiride-open-source/erp-ai-pro'
readonly RELEASE_IMAGES=(api web proxy)
readonly RELEASE_KEYS=(IMAGE_TAG API_IMAGE_DIGEST WEB_IMAGE_DIGEST PROXY_IMAGE_DIGEST)
# A server may run images of its own in place of these two, each named whole under the key API_IMAGE or WEB_IMAGE.
readonly REPLACEABLE_IMAGES=(api web)
readonly RELEASE_KEY_LINE='^[[:space:]]*(export[[:space:]]+)?(IMAGE_TAG|API_IMAGE_DIGEST|WEB_IMAGE_DIGEST|PROXY_IMAGE_DIGEST|API_IMAGE|WEB_IMAGE)[[:space:]]*[=:]'
readonly RELEASE_IMAGES_ASSET='release-images.env'
readonly RELEASE_ASSETS=(
  "$RELEASE_IMAGES_ASSET"
  api.provenance.sigstore.json api.sbom.sigstore.json
  web.provenance.sigstore.json web.sbom.sigstore.json
  proxy.provenance.sigstore.json proxy.sbom.sigstore.json
)
readonly PROVENANCE_PREDICATE='https://slsa.dev/provenance/v1'
readonly SBOM_PREDICATE='https://spdx.dev/Document/v2.3'
readonly TAG_PATTERN='^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$'
readonly VERSION_PATTERN='^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$'
readonly DIGEST_PATTERN='^sha256:[0-9a-f]{64}$'
readonly OWN_IMAGE_PATTERN='^[a-z0-9]+([.-][a-z0-9]+)*(:[0-9]{1,5})?(/[a-z0-9]+((\.|__?|-+)[a-z0-9]+)*)+:(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)@sha256:[0-9a-f]{64}$'
readonly MAX_OWN_IMAGE_LENGTH=255
readonly COMMIT_PATTERN='^[0-9a-f]{40}$'
readonly MAX_RELEASE_FILE_BYTES=1024
readonly MAX_ASSET_BYTES=67108864

# tests/release-decisions.sh runs these scripts in a folder that stands for this server's root.
readonly HOST_ROOT="${ERP_DEPLOY_TEST_ROOT:-}"
readonly RELEASE_CHECKOUT="$HOST_ROOT$DEPLOY_CHECKOUT"
readonly RELEASE_LOCK="$HOST_ROOT$DEPLOY_LOCK"
readonly REBOOT_REQUIRED_FILE="$HOST_ROOT/var/run/reboot-required"
readonly COMPOSE_DIR="$REPO_ROOT/infra/compose"
readonly ENV_FILE="$COMPOSE_DIR/.env"
readonly PREVIOUS_ENV_FILE="$COMPOSE_DIR/.env.previous"
readonly NIGHTLY_UPDATES_SETTINGS="$HOST_CONFIG_DIR/apt/52erp-ai-pro-unattended-upgrades.conf"
readonly ROLLOUT_WAIT_SECONDS=300
readonly RELEASE_LOCK_WAIT_SECONDS=840
readonly READINESS_ATTEMPTS=24
readonly READINESS_INTERVAL_SECONDS=5
readonly RESTART_WINDOW_MINUTES=30
readonly INDIA_OFFSET_MINUTES=330

GH_VERSION_CHECKED=0
READINESS_STATE=''

is_one_of() {
  local wanted="$1" item
  shift
  for item in "$@"; do
    if [[ "$item" == "$wanted" ]]; then
      return 0
    fi
  done
  return 1
}

printable() {
  local text="${1//[^[:alnum:] ._:\/@=+-]/?}"
  printf '%s' "${text:0:120}"
}

release_version_of_tag() {
  local tag="$1"
  if (( ${#tag} > 32 )) || [[ ! "$tag" =~ $TAG_PATTERN ]]; then
    return 1
  fi
  printf '%s' "${tag#v}"
}

release_value_valid() {
  local key="$1" value="$2"
  case "$key" in
    IMAGE_TAG) (( ${#value} <= 31 )) && [[ "$value" =~ $VERSION_PATTERN ]] ;;
    API_IMAGE | WEB_IMAGE) (( ${#value} <= MAX_OWN_IMAGE_LENGTH )) && [[ "$value" =~ $OWN_IMAGE_PATTERN ]] ;;
    *) [[ "$value" =~ $DIGEST_PATTERN ]] ;;
  esac
}

release_value_shape() {
  case "$1" in
    IMAGE_TAG) printf 'a version such as 0.1.0' ;;
    API_IMAGE | WEB_IMAGE) printf 'an image named by its version and its digest, <repository>:1.2.3@sha256:<64 lower-case hexadecimal digits>, in at most %s characters' "$MAX_OWN_IMAGE_LENGTH" ;;
    *) printf 'sha256: followed by 64 lower-case hexadecimal digits' ;;
  esac
}

release_lines() {
  local -a values=()
  read -r -a values <<< "$1"
  printf 'IMAGE_TAG=%s\nAPI_IMAGE_DIGEST=%s\nWEB_IMAGE_DIGEST=%s\nPROXY_IMAGE_DIGEST=%s\n' "${values[@]:0:4}"
  if (( ${#values[@]} > 4 )); then
    printf '%s\n' "${values[@]:4}"
  fi
}

release_digests() {
  local -a values=()
  read -r -a values <<< "$1"
  printf '%s\n' "${values[@]:1:3}"
}

own_image_of() {
  local value
  local -a values=()
  read -r -a values <<< "$1"
  for value in "${values[@]:4}"; do
    if [[ "$value" == "${2^^}_IMAGE="* ]]; then
      printf '%s' "${value#*=}"
    fi
  done
}

own_image_repository() {
  local named="${1%@*}"
  printf '%s' "${named%:*}"
}

image_run_by() {
  local release="$1" image="$2" own index
  local -a digests=()
  own="$(own_image_of "$release" "$image")"
  if [[ -n "$own" ]]; then
    printf '%s@%s' "$(own_image_repository "$own")" "${own##*@}"
    return 0
  fi
  mapfile -t digests < <(release_digests "$release")
  for index in "${!RELEASE_IMAGES[@]}"; do
    if [[ "${RELEASE_IMAGES[$index]}" == "$image" ]]; then
      printf '%s/%s@%s' "$RELEASE_REGISTRY" "$image" "${digests[$index]}"
    fi
  done
}

release_name() {
  local image own names=''
  for image in "${REPLACEABLE_IMAGES[@]}"; do
    own="$(own_image_of "$1" "$image")"
    if [[ -n "$own" ]]; then
      own="${own%@*}"
      names+="${names:+ and }$image ${own##*:}"
    fi
  done
  printf 'v%s' "${1%% *}"
  if [[ -n "$names" ]]; then
    printf " with this server's own %s" "$names"
  fi
}

print_release() {
  local -n named="$1"
  local image key
  printf '%s %s %s %s' "${named[IMAGE_TAG]}" "${named[API_IMAGE_DIGEST]}" "${named[WEB_IMAGE_DIGEST]}" "${named[PROXY_IMAGE_DIGEST]}"
  for image in "${REPLACEABLE_IMAGES[@]}"; do
    key="${image^^}_IMAGE"
    if [[ -n "${named[$key]:-}" ]]; then
      printf ' %s=%s' "$key" "${named[$key]}"
    fi
  done
  printf '\n'
}

# A release travels as one line, "<version> <api digest> <web digest> <proxy digest>" and, behind them, API_IMAGE=<image> and
# WEB_IMAGE=<image> where a server runs its own. It is made only of values that matched their patterns, so it reaches no URL, path
# or command line unchecked. Files are read as data and never sourced; one sets the four values of a release and may set the keys
# named after it.
release_of_file() {
  local file="$1" line key value number=0 size
  local -a keys=("${RELEASE_KEYS[@]}" "${@:2}")
  local -A values=()
  if [[ ! -f "$file" ]]; then
    log_error "$file is missing"
    return 1
  fi
  size="$(wc -c < "$file")"
  if (( size > MAX_RELEASE_FILE_BYTES )); then
    log_error "$file holds $size bytes, more than the values of a release ever take"
    return 1
  fi
  while IFS= read -r line || [[ -n "$line" ]]; do
    number=$(( number + 1 ))
    key="${line%%=*}"
    value="${line#*=}"
    if [[ "$line" != *=* ]] || ! is_one_of "$key" "${keys[@]}"; then
      log_error "line $number of $file is not KEY=value for one of ${keys[*]}"
      return 1
    fi
    if [[ -n "${values[$key]+set}" ]]; then
      log_error "$file sets $key twice"
      return 1
    fi
    if ! release_value_valid "$key" "$value"; then
      log_error "$file sets $key to a value that is not $(release_value_shape "$key")"
      return 1
    fi
    values[$key]="$value"
  done < "$file"
  for key in "${RELEASE_KEYS[@]}"; do
    if [[ -z "${values[$key]+set}" ]]; then
      log_error "$file lacks $key, one of the four values of a release (${RELEASE_KEYS[*]})"
      return 1
    fi
  done
  print_release values
}

saved_release() {
  local image
  local -a own_keys=()
  if [[ ! -e "$1" ]]; then
    return 0
  fi
  for image in "${REPLACEABLE_IMAGES[@]}"; do
    own_keys+=("${image^^}_IMAGE")
  done
  release_of_file "$1" "${own_keys[@]}"
}

# .env holds the stack's other values too; IMAGE_TAG=local or empty, with no digest and no image of the server's own, names no release.
release_of_env_file() {
  local file="$1" line key value number=0 tag image named=''
  local -A values=()
  if [[ ! -f "$file" ]]; then
    log_error "$file is missing; bootstrap.sh writes it from .env.example"
    return 1
  fi
  while IFS= read -r line || [[ -n "$line" ]]; do
    number=$(( number + 1 ))
    if [[ ! "$line" =~ $RELEASE_KEY_LINE ]]; then
      continue
    fi
    key="${BASH_REMATCH[2]}"
    if [[ ! "$line" =~ ^$key=(.*)$ ]]; then
      log_error "line $number of $file sets $key in another form than $key=<value>, the one deploy.sh writes"
      return 1
    fi
    value="${BASH_REMATCH[1]}"
    if [[ -n "${values[$key]+set}" ]]; then
      log_error "$file sets $key twice"
      return 1
    fi
    values[$key]="$value"
  done < "$file"
  tag="${values[IMAGE_TAG]:-}"
  for key in "${!values[@]}"; do
    if [[ "$key" != IMAGE_TAG ]]; then
      named+="${values[$key]}"
    fi
  done
  if [[ ( -z "$tag" || "$tag" == local ) && -z "$named" ]]; then
    return 0
  fi
  for key in "${RELEASE_KEYS[@]}"; do
    if ! release_value_valid "$key" "${values[$key]:-}"; then
      log_error "$file names no whole release: $key is not $(release_value_shape "$key"), and deploy.sh writes IMAGE_TAG and the three image digests together"
      return 1
    fi
  done
  for image in "${REPLACEABLE_IMAGES[@]}"; do
    key="${image^^}_IMAGE"
    if [[ -n "${values[$key]:-}" ]] && ! release_value_valid "$key" "${values[$key]}"; then
      log_error "$file sets $key to a value that is not $(release_value_shape "$key")"
      return 1
    fi
  done
  print_release values
}

# The staged file takes the target's place in one rename, so a crash leaves one whole file or the other, never part of one.
write_lines_atomically() {
  local target="$1" staged
  shift
  if ! staged="$(mktemp "$target.staged.XXXXXX")"; then
    log_error "cannot create a file next to $target"
    return 1
  fi
  if printf '%s\n' "$@" > "$staged" && chmod 600 -- "$staged" && mv -f -- "$staged" "$target"; then
    return 0
  fi
  rm -f -- "$staged"
  log_error "cannot write $target"
  return 1
}

write_release_file() {
  local -a lines=()
  mapfile -t lines < <(release_lines "$2")
  write_lines_atomically "$1" "${lines[@]}"
}

write_env_release() {
  local file="$1" line key
  local -a lines=() release=()
  local -A wanted=() written=()
  mapfile -t release < <(release_lines "$2")
  for line in "${release[@]}"; do
    wanted[${line%%=*}]="$line"
  done
  while IFS= read -r line || [[ -n "$line" ]]; do
    if [[ "$line" =~ $RELEASE_KEY_LINE ]]; then
      key="${BASH_REMATCH[2]}"
      if [[ -n "${wanted[$key]+set}" && -z "${written[$key]+set}" ]]; then
        lines+=("${wanted[$key]}")
        written[$key]=1
      fi
    else
      lines+=("$line")
    fi
  done < "$file"
  for line in "${release[@]}"; do
    if [[ -z "${written[${line%%=*}]+set}" ]]; then
      lines+=("$line")
    fi
  done
  write_lines_atomically "$file" "${lines[@]}"
}

# Docker runs with an environment as bare as the systemd units' own: a variable of the caller's would override the env files,
# a COMPOSE_ variable would change the project or its files, and DOCKER_HOST would name another daemon.
host_docker() {
  env -i HOME="$HOME" PATH="$PATH" docker "$@"
}

# gh runs as bare: an XDG_CONFIG_HOME or GH_CONFIG_DIR of the caller's would point it at a configuration it may not read,
# which stops it before it verifies anything, and GH_HOST or GH_TOKEN would change where and as whom it asks.
host_gh() {
  env -i HOME="$HOME" PATH="$PATH" GH_NO_UPDATE_NOTIFIER=1 gh "$@"
}

# A release file without images of the server's own would leave the ones .env names in force, so the environment, which wins over
# both files, states them, empty for the release's own.
release_compose() {
  local release_file="$1" image key
  shift
  local -a env_files=(--env-file .env) own_images=()
  if [[ -n "$release_file" ]]; then
    env_files+=(--env-file "$release_file")
    for image in "${REPLACEABLE_IMAGES[@]}"; do
      key="${image^^}_IMAGE"
      own_images+=("$key=$(sed -n "s/^$key=//p" "$release_file")")
    done
  fi
  (cd -- "$COMPOSE_DIR" && env -i HOME="$HOME" PATH="$PATH" "${own_images[@]}" docker compose -f compose.yaml -f compose.production.yaml "${env_files[@]}" "$@")
}

migrator_status_meaning() {
  case "$1" in
    0) printf 'finds every migration it knows applied and no other' ;;
    2) printf 'could not load its configuration (exit 2)' ;;
    3) printf 'finds migrations of its own still to apply (exit 3)' ;;
    4) printf 'finds migrations it does not know applied (exit 4): the database belongs to a newer release, or to images with further modules' ;;
    *) printf 'could not report on the database (exit %s)' "$1" ;;
  esac
}

await_readiness() {
  local attempt answer
  READINESS_STATE=''
  for (( attempt = 1; attempt <= READINESS_ATTEMPTS; attempt++ )); do
    if answer="$(release_compose '' exec -T proxy wget -qO- -T 5 http://api:8080/healthz/ready 2> /dev/null)" \
      && [[ "$answer" == Healthy || "$answer" == Degraded ]]; then
      READINESS_STATE="$answer"
      log_info "the API answers $answer to the proxy"
      return 0
    fi
    if (( attempt < READINESS_ATTEMPTS )); then
      sleep "$READINESS_INTERVAL_SECONDS"
    fi
  done
  log_error "the API did not answer Healthy or Degraded at http://api:8080/healthz/ready from the proxy in $READINESS_ATTEMPTS tries $READINESS_INTERVAL_SECONDS seconds apart"
  return 1
}

roll_out() {
  if ! release_compose '' up --detach --wait --wait-timeout "$ROLLOUT_WAIT_SECONDS" --no-deps --no-build --pull never api web proxy; then
    log_error "the api, web and proxy containers were not all running and healthy within $ROLLOUT_WAIT_SECONDS seconds"
    return 1
  fi
  await_readiness
}

# A flock(2) lock belongs to the open file, which exec keeps open, so the deploy script that deploy.sh continues with holds it.
# erp-ai-pro.service holds the lock for each attempt to start the stack, at most TimeoutStartSec (10 minutes) and TimeoutStopSec
# (3) together, and tries again RestartSec (1 minute) after a failed one, so a run that waits 14 minutes takes it between two.
acquire_release_lock() {
  if [[ "${ERP_DEPLOY_LOCK_PID:-}" == "$$" ]]; then
    flock --nonblock 9 || die "this run lost the lock on $RELEASE_LOCK that the deploy script it continues took"
    return 0
  fi
  open_release_lock
  if ! flock --nonblock 9; then
    log_info "a deployment, a rollback, a restore, the nightly retention run or backup, the stack's start at boot or the minute's look for an unhealthy container holds $RELEASE_LOCK; waiting up to $(( RELEASE_LOCK_WAIT_SECONDS / 60 )) minutes for it (systemctl status erp-ai-pro.service erp-ai-pro-retain.service erp-ai-pro-backup.service erp-ai-pro-heal.service)"
    flock --wait "$RELEASE_LOCK_WAIT_SECONDS" 9 \
      || die "a deployment, a rollback, a restore, the nightly retention run or backup, the stack's start at boot or the minute's look for an unhealthy container still holds $RELEASE_LOCK after $(( RELEASE_LOCK_WAIT_SECONDS / 60 )) minutes; run this again once it ends (systemctl status erp-ai-pro.service erp-ai-pro-retain.service erp-ai-pro-backup.service erp-ai-pro-heal.service)"
  fi
  export ERP_DEPLOY_LOCK_PID="$$"
}

open_release_lock() {
  if [[ ! -e "$RELEASE_LOCK" ]]; then
    : >> "$RELEASE_LOCK" || die "cannot create $RELEASE_LOCK"
  fi
  exec 9< "$RELEASE_LOCK" || die "cannot open $RELEASE_LOCK"
}

# unattended-upgrades reads Automatic-Reboot-Time on the host's clock, which bootstrap.sh keeps in UTC.
refuse_before_the_nightly_restart() {
  if [[ ! -e "$REBOOT_REQUIRED_FILE" ]]; then
    return 0
  fi
  local setting restart now minutes india
  setting="$(sed -n 's/^Unattended-Upgrade::Automatic-Reboot-Time "\([0-9][0-9]:[0-9][0-9]\)";$/\1/p' "$NIGHTLY_UPDATES_SETTINGS" 2> /dev/null || true)"
  [[ "$setting" =~ ^([01][0-9]|2[0-3]):([0-5][0-9])$ ]] || die "cannot read the nightly restart time from $NIGHTLY_UPDATES_SETTINGS"
  restart=$(( 10#${BASH_REMATCH[1]} * 60 + 10#${BASH_REMATCH[2]} ))
  now="$(date +%H%M || true)"
  [[ "$now" =~ ^([01][0-9]|2[0-3])([0-5][0-9])$ ]] || die "cannot read this server's clock"
  minutes=$(( (restart - (10#${BASH_REMATCH[1]} * 60 + 10#${BASH_REMATCH[2]}) + 1440) % 1440 ))
  if (( minutes <= RESTART_WINDOW_MINUTES )); then
    india=$(( (restart + INDIA_OFFSET_MINUTES) % 1440 ))
    die "an installed update waits for the server's restart at $setting UTC ($(printf '%02d:%02d' $(( india / 60 )) $(( india % 60 ))) India time), $minutes minute(s) from now, which would cut this run short; run it again once the server is back (/var/run/reboot-required.pkgs names the updates)"
  fi
}

require_release_host() {
  local account
  account="$(id -un)"
  [[ "$account" == "$DEPLOY_USER" ]] \
    || die "run this as the deploy account $DEPLOY_USER, not as $account: sign in with its key, or sudo -iu $DEPLOY_USER (docs/operations/runbooks/deploy.md)"
  [[ "$REPO_ROOT" == "$RELEASE_CHECKOUT" ]] \
    || die "run the copy of this script in the deployment checkout $RELEASE_CHECKOUT, which deployments move; this one is in $REPO_ROOT"
}

repo_git() {
  git -C "$REPO_ROOT" "$@"
}

head_commit() {
  repo_git rev-parse --verify HEAD
}

release_commit() {
  local commit
  commit="$(repo_git rev-parse --verify --quiet "refs/tags/$1^{commit}")" || return 1
  [[ "$commit" =~ $COMMIT_PATTERN ]] || return 1
  printf '%s' "$commit"
}

require_on_main() {
  local commit="$1" name="$2" status=0
  repo_git merge-base --is-ancestor "$commit" refs/remotes/origin/main || status=$?
  case "$status" in
    0) ;;
    1) die "$name (commit ${commit:0:12}) is not on main, and only a release cut from main is deployed" ;;
    *) die "cannot tell whether $name is on main (git merge-base exit $status)" ;;
  esac
}

require_clean_checkout() {
  local changes
  changes="$(repo_git status --porcelain --untracked-files=no)" || die "cannot read the state of the deployment checkout"
  [[ -z "$changes" ]] \
    || die "the deployment checkout has local changes, which no release carries: $(paste -sd ' ' - <<< "$changes"); put them back with git -C $REPO_ROOT checkout -- <file> and run this again"
}

# Ctrl+C and a lost terminal end every program that runs on the terminal. In a session of its own, git finishes the files it writes,
# which would otherwise stay a mix of two releases.
move_checkout() {
  setsid --wait git -C "$REPO_ROOT" -c advice.detachedHead=false checkout --quiet --detach "$1"
}

download_release_assets() {
  local tag="$1" folder="$2" asset
  for asset in "${RELEASE_ASSETS[@]}"; do
    if ! curl -fsSL --retry 3 --proto '=https' --proto-redir '=https' --max-time 300 --max-filesize "$MAX_ASSET_BYTES" \
      --output "$folder/$asset" "https://github.com/$RELEASE_REPOSITORY/releases/download/$tag/$asset"; then
      log_error "cannot download $asset of $tag (see curl's error above); a release is deployed only once all its assets are published"
      return 1
    fi
    log_info "$asset"
  done
}

version_at_least() {
  local index
  local -a have=() want=()
  IFS=. read -r -a have <<< "$1"
  IFS=. read -r -a want <<< "$2"
  for index in 0 1 2; do
    if (( 10#${have[$index]} != 10#${want[$index]} )); then
      (( 10#${have[$index]} > 10#${want[$index]} ))
      return
    fi
  done
  return 0
}

require_gh_version() {
  if (( GH_VERSION_CHECKED )); then
    return 0
  fi
  local output first version
  if ! output="$(host_gh --version 2> /dev/null)"; then
    log_error "gh, the GitHub CLI, does not run here; bootstrap.sh installs it"
    return 1
  fi
  first="${output%%$'\n'*}"
  if [[ ! "$first" =~ ^gh\ version\ ([0-9]{1,6}\.[0-9]{1,6}\.[0-9]{1,6})([^0-9.]|$) ]]; then
    log_error "cannot read gh's version from '$(printable "$first")'"
    return 1
  fi
  version="${BASH_REMATCH[1]}"
  if ! version_at_least "$version" "$MINIMUM_GH_VERSION"; then
    log_error "gh $version is older than $MINIMUM_GH_VERSION, the first release whose checks of the signing workflow and its ref these scripts rely on; bootstrap.sh installs a newer one"
    return 1
  fi
  GH_VERSION_CHECKED=1
}

# The policy every image of a release meets, checked by deploy.sh and by the release workflow on its own bundles: provenance or
# an SBOM signed by release.yml for exactly this tag and commit, on a GitHub-hosted runner, in this repository.
verify_release_image() {
  local image="$1" digest="$2" bundle="$3" predicate="$4" tag="$5" commit="$6" kind output line
  if ! is_one_of "$image" "${RELEASE_IMAGES[@]}"; then
    log_error "'$(printable "$image")' is not an image of a release (${RELEASE_IMAGES[*]})"
    return 1
  fi
  case "$predicate" in
    "$PROVENANCE_PREDICATE") kind=provenance ;;
    "$SBOM_PREDICATE") kind=SBOM ;;
    *)
      log_error "'$(printable "$predicate")' is neither the provenance's predicate type nor the SBOM's"
      return 1
      ;;
  esac
  if [[ ! "$digest" =~ $DIGEST_PATTERN || ! "$commit" =~ $COMMIT_PATTERN ]] || ! release_version_of_tag "$tag" > /dev/null; then
    log_error "the $kind of the $image image needs a digest sha256:<64 hex digits>, a release tag such as v0.1.0 and a 40-digit commit"
    return 1
  fi
  if [[ ! -f "$bundle" || ! -r "$bundle" ]]; then
    log_error "cannot read the $kind bundle $bundle"
    return 1
  fi
  require_gh_version || return 1
  if ! output="$(host_gh attestation verify "oci://$RELEASE_REGISTRY/$image@$digest" \
    --repo "$RELEASE_REPOSITORY" \
    --bundle "$bundle" \
    --signer-workflow "github.com/$RELEASE_REPOSITORY/.github/workflows/release.yml@refs/tags/$tag" \
    --source-ref "refs/tags/$tag" \
    --source-digest "$commit" \
    --deny-self-hosted-runners \
    --predicate-type "$predicate" \
    --format json \
    --jq '.[].verificationResult.signature.certificate.sourceRepositoryIdentifier')"; then
    log_error "gh refused the $kind of the $image image $digest for $tag (see its error above)"
    return 1
  fi
  if [[ -z "$output" ]]; then
    log_error "gh verified no $kind of the $image image $digest"
    return 1
  fi
  while IFS= read -r line; do
    if [[ "$line" != "$RELEASE_REPOSITORY_ID" ]]; then
      log_error "the $kind of the $image image $digest was signed in the repository with the id '$(printable "$line")', not in $RELEASE_REPOSITORY ($RELEASE_REPOSITORY_ID)"
      return 1
    fi
  done <<< "$output"
  log_info "the $kind of the $image image $digest, signed by the release workflow for $tag at ${commit:0:12}"
}

verify_release_images() {
  local tag="$1" commit="$2" folder="$3" index image
  local -a digests=()
  mapfile -t digests < <(release_digests "$4")
  for index in "${!RELEASE_IMAGES[@]}"; do
    image="${RELEASE_IMAGES[$index]}"
    verify_release_image "$image" "${digests[$index]}" "$folder/$image.provenance.sigstore.json" "$PROVENANCE_PREDICATE" "$tag" "$commit" || return 1
    verify_release_image "$image" "${digests[$index]}" "$folder/$image.sbom.sigstore.json" "$SBOM_PREDICATE" "$tag" "$commit" || return 1
  done
}

missing_release_images() {
  local image
  for image in "${RELEASE_IMAGES[@]}"; do
    if ! host_docker image inspect --format '{{.Id}}' "$(image_run_by "$1" "$image")" > /dev/null 2>&1; then
      printf '%s\n' "$image"
    fi
  done
}

# Keeps the images that the first two releases run. Of every other image, only the repositories of the releases' own images and
# of the server's own images that any of the given releases names are looked at.
prune_release_images() {
  local release image own repository digest
  local -a keep=() repositories=()
  for image in "${RELEASE_IMAGES[@]}"; do
    repositories+=("$RELEASE_REGISTRY/$image")
    for release in "${@:1:2}"; do
      if [[ -n "$release" ]]; then
        keep+=("$(image_run_by "$release" "$image")")
      fi
    done
  done
  for release in "$@"; do
    for image in "${REPLACEABLE_IMAGES[@]}"; do
      own="$(own_image_of "$release" "$image")"
      repository="$(own_image_repository "$own")"
      if [[ -n "$own" ]] && ! is_one_of "$repository" "${repositories[@]}"; then
        repositories+=("$repository")
      fi
    done
  done
  for repository in "${repositories[@]}"; do
    while IFS= read -r digest; do
      if [[ ! "$digest" =~ $DIGEST_PATTERN ]] || is_one_of "$repository@$digest" "${keep[@]}"; then
        continue
      fi
      if host_docker image rm "$repository@$digest" > /dev/null; then
        log_info "removed $repository@$digest"
      else
        log_warn "kept $repository@$digest, which Docker would not remove (see its error above)"
      fi
    done < <(host_docker image ls --digests --format '{{.Digest}}' "$repository" | sort -u)
  done
}
