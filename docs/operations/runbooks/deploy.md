# Runbook: releasing and deploying

A release is a tag `vX.Y.Z` on main's newest commit. The release workflow (`.github/workflows/release.yml`) builds the api, web and proxy images of that commit once, checks what they contain, pushes them to `ghcr.io/dewiride-open-source/erp-ai-pro/{api,web,proxy}` with their provenance and SBOM attestations, and publishes the GitHub release whose files the server reads. On the server, `scripts/deploy/deploy.sh` verifies a release and deploys it, and `scripts/deploy/rollback.sh` returns to the release that ran before. Design: [ADR-0053](../../adr/0053-the-release-public-images-a-dependabot-gate-attestations-verified-on-the-server-and-the-deployment-scripts.md); the server and its two accounts: [host setup runbook](host-setup.md); the migrator's commands and exit codes: [migrations runbook](migrations.md).

## Cutting a release

1. **Main is ready.** Everything the release carries is merged, and every check run on main's newest commit has finished. The workflow's `gate` job refuses a commit while any check run of it is unfinished, or while the newest run of any of its checks failed, besides the named checks of `ci-backend`, `ci-frontend`, `docker-build`, `e2e`, `codeql` and `roadmap`. That includes GitHub's own `submit-nuget`, the Dependabot runs that Dependabot attaches to main's newest commit on Monday mornings, and a scheduled `npm advisories` run. Once they have passed, re-run the refused run's failed jobs (`gh run rerun <run id> --failed`), which runs the gate again. A failed Dependabot run whose title ends in `for <dependencies>` refreshed that one pull request, and only a later passing run with the same title on that commit clears it, so once that pull request is closed without a merge the release is a new tag on a later commit of main.
2. **Dependabot is cleared.** No Dependabot alert and no Dependabot pull request may be open (owner decision of 2026-10-19). Every update Dependabot proposes, base image digests and the BuildKit of `infra/buildkit/Dockerfile` included, is adopted or closed first. An adopted update that moves a package or a base image carries the regenerated notices (`node scripts/notices/generate.ts`), or `docker-build` fails on their drift, and its compose smoke test fails when a built image holds a package the notices leave out. The gate prints only counts and numbers, because a public repository's logs are public. Dependabot's alerts and pull requests describe main's newest commit alone, so the gate refuses any other commit: when it refuses a tag over Dependabot, a re-run of that run releases the same commit and passes only while main has not moved, and after adopting an update the release is a new tag on main's newest commit, which carries it.
3. **Push the tag** on main's newest commit, from a clone of the repository:

   ```bash
   git fetch origin
   git tag --annotate v0.1.0 --message "ERP-AI-Pro v0.1.0" origin/main
   git push origin v0.1.0
   ```

   Pushing a tag is one of the GitHub actions that needs the owner's permission (root `CLAUDE.md` §16).

The workflow then runs `gate`, `build` (one job per image), `attest` and `release`. It publishes the release `ERP-AI-Pro v0.1.0` with these files:

| File | Content |
|---|---|
| `release-images.env` | four lines: `IMAGE_TAG` (the version without the `v`) and `API_IMAGE_DIGEST`, `WEB_IMAGE_DIGEST`, `PROXY_IMAGE_DIGEST` |
| `<image>.provenance.sigstore.json` | the Sigstore bundle of the image's SLSA provenance |
| `<image>.sbom.sigstore.json` | the Sigstore bundle of the image's SBOM attestation |
| `<image>.spdx.json` | the SPDX 2.3 SBOM itself |

A run that fails part-way can be re-run, and every re-run reads main and Dependabot again before it publishes. It deletes the drafts of its tag that `github-actions[bot]` left, and refuses a tag that a published release, or a draft by anyone else, already uses. Image versions that a failed run pushed stay in the registry without attestations: `deploy.sh` refuses them, and deleting them is the owner's decision.

### The first release

The first release creates the three packages, and GitHub creates a package private. Each `attest` job checks its image as `deploy.sh` does, reading the registry without credentials, so the first run stops at **Verify both attestations as deploy.sh does** before anything is published. Set each of `api`, `web` and `proxy` to public on the organisation's **Packages** tab: the package, **Package settings**, **Danger Zone**, **Change visibility**, **Public**, once the organisation's **Settings**, **Packages**, **Package Creation** allows public packages ([repository settings](../github-repository-settings.md#releases)). GitHub's REST API has no endpoint for a package's visibility, and a public package can never be made private again ([repository settings](../github-repository-settings.md#releases)). Then re-run the run's failed jobs (`gh run rerun <run id> --failed`), which checks the images again, reads main and Dependabot again, and publishes the release; when main has moved meanwhile it refuses, and the release is a new tag on main's newest commit. A release that adds an image goes the same way.

## Before a deployment

- Review the SQL of the release's migrations and confirm that the database's point-in-time restore window covers the deployment ([migrations runbook](migrations.md), "Before a deployment").
- Install both client certificates first, then deploy straight away. Until the first deployment writes the release into `.env`, a start of `erp-ai-pro.service` and the nightly `erp-ai-pro-retain.service` fail on the missing digests ([host setup runbook](host-setup.md), "The client certificates").
- Deploy outside the half hour before the server's restart at 03:00 India time on a night an installed update waits for it, which `deploy.sh` and `rollback.sh` refuse.

## Deploying

Sign in as the deploy account (`ssh -i ~/.ssh/erp-ai-pro-deploy erp-ai-pro@<address>`, or `sudo -iu erp-ai-pro`). Check the release first, then deploy it:

```bash
bash /srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/deploy.sh v0.1.0 --dry-run
bash /srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/deploy.sh v0.1.0
```

The dry run checks the release and pulls its images, then stops, changing neither `.env` nor the checkout. A deployment does this, in order, and stops at the first step that fails:

1. It takes the lock `/srv/erp-ai-pro/deploy.lock`, waiting up to 14 minutes while another holder ends. `rollback.sh` and `restore.sh` take the same lock, and so do `erp-ai-pro.service` and `erp-ai-pro-retain.service`, which wait for it, `erp-ai-pro-backup.service`, which waits for it and holds it only while it copies the server's files, and `erp-ai-pro-heal.service`, which holds it for seconds each minute and never waits for it; the stack's start at boot holds it for each attempt, at most 13 minutes, and tries again a minute after a failed one, so a script that waits takes the lock between two attempts.
2. It reads `.env` and `.env.previous`, looks for the images of the server's own that the deployment names ("Images of the server's own" below), fetches main and the tags from origin, and requires the tag's commit on `main` and no local change to a tracked file of the checkout.
3. It downloads `release-images.env` and the six bundles, without credentials, and reads `release-images.env` as data: exactly the four lines, the version equal to the tag's.
4. It verifies each image's provenance and SBOM bundle with the GitHub CLI against the downloaded bundles; the CLI still reads each image's manifest from ghcr.io, without credentials, which the public packages allow. Each must be signed by `release.yml` at that tag, on a GitHub-hosted runner, for that tag's commit, in the repository `Dewiride-Open-Source/ERP-AI-Pro`, whose id `1377214678` it compares as well.
5. It moves the checkout to the tag's commit and continues with that commit's own `deploy.sh`, which verifies the release again. A release that changes how it is deployed is thus deployed its own way.
6. It pulls the three images by digest, but for those that images of the server's own replace.
7. It asks the release's migrator for the database's status (`migrator status`). Exit 4, a database that holds migrations this release does not know, stops the deployment.
8. It runs the release's migrator (`migrate`). When the migrator fails, the running containers are left untouched and the checkout goes back.
9. It writes the release's four values into `.env`, with the images of the server's own, and keeps those of the release it replaces in `.env.previous`. When either file cannot be written, nothing is rolled out and the checkout goes back; when the release's migrations were applied already, it asks the running release's migrator, as after a failed migration, and the fix is to free what stopped the write, such as disk space, and deploy the release again at once.
10. It rolls `api`, `web` and `proxy` with `docker compose up --detach --wait --no-deps --no-build --pull never`, so the migrator never runs a second time.
11. It reads the API's readiness through the proxy container (`http://api:8080/healthz/ready`), up to 24 times 5 seconds apart. `Healthy` succeeds. `Degraded` succeeds with a warning: the API serves, but App Configuration or the attachments storage does not answer.
12. It removes the images that run neither in the new release nor in the one in `.env.previous`, from the three repositories and from those of the server's own images.

It ends with `deployed v0.1.0 (commit <commit>): the API answers Healthy`, and exits 1 after any refusal or failure, naming what happened. A run that was cut off, by a lost connection for example, is finished by the same command. A release that changes `infra/host`, `scripts/deploy/bootstrap.sh` or `scripts/deploy/lib/common.sh` makes it warn: once the deployment has run, the administrator runs the bootstrap again from a clone of the tag ([host setup runbook](host-setup.md), "Upkeep", "Re-running the bootstrap").

### The first deployment

The checkout the bootstrap left was made before `deploy.sh` existed. So the first deployment moves it to the release by hand, after the bootstrap of that release ran (it installs the GitHub CLI), the three packages are public ("The first release") and `.env` holds the go-live values:

```bash
git -C /srv/erp-ai-pro/ERP-AI-Pro fetch --tags origin
git -C /srv/erp-ai-pro/ERP-AI-Pro checkout --detach v0.1.0
bash /srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/deploy.sh v0.1.0 --dry-run
bash /srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/deploy.sh v0.1.0
```

Every later deployment starts from the checkout the previous one left.

### Images of the server's own

A server may run an api image, a web image or both of its own in place of the release's, such as those of a program with more modules ([composing more modules](../../architecture/composing-more-modules.md#an-image), [ADR-0073](../../adr/0073-a-servers-own-api-and-web-images-over-a-release-and-the-facts-of-an-image-described-by-its-source-tree.md)). They are built over the release they are deployed with, whose proxy, compose files and scripts stay in force.

1. Put the images on the server as `erp-ai-pro`: `docker load --input <archive>`, or `docker pull <image>` from a registry the server may read. Check who built them before, because `deploy.sh` cannot. `docker image ls --digests` shows the digest of each. Docker finds a loaded image by its digest only with its containerd image store, which a fresh installation has from version 29 on and one upgraded from an earlier version does not: `docker info --format '{{.DriverStatus}}'` names `io.containerd.snapshotter.v1`. A server without that store pulls its images from a registry.
2. Grant the migrator of an own api image the secrets it reads besides the database's two connection strings, when it reads any: their names in `ERP_AZURE_MIGRATOR_FURTHER_SECRETS`, then `bash scripts/azure/provision.sh` ([azure-bootstrap.md](../azure-bootstrap.md), section 5). A new role may take ten minutes to apply. Until then the migrator stops with exit 2, before anything changes on the server.
3. Deploy the release with them, each named by its version and its digest, first with `--dry-run` as ever:

   ```bash
   bash /srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/deploy.sh v0.5.0 \
     --api-image registry.example.com/erp/api:0.5.0@sha256:<digest> \
     --web-image registry.example.com/erp/web:0.5.0@sha256:<digest>
   ```

The script never pulls an own image. It finds each by its digest and compares the version the image states with the one in its name, because Docker ignores the version of a name that holds a digest. The migrator it asks and runs is the own api image's. `.env` then names the images as `API_IMAGE` and `WEB_IMAGE`, `.env.previous` keeps those of the release before, and `rollback.sh` goes back from them and forward to them.

An image that is built again gets a version of its own. Docker keeps one image under a name, so loading another one under the version that runs takes the name from it, and nothing can go back to it. The script refuses such an image.

Every later deployment names the server's own images again, built over the release it deploys. One that names fewer than run is refused, because the release's programs know nothing of what the own ones brought into the database; `--release-images` runs the release's again. The release v0.4.0 and those before it know none of these options, so their script stops and the checkout goes back.

## Rolling back

```bash
bash /srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/rollback.sh --dry-run
bash /srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/rollback.sh
```

`rollback.sh` returns to the release `.env.previous` names. It goes back only when:

- that release is not the one running;
- its tag's commit is on `main`, and the checkout has no local change;
- its images, those of the server's own that ran with it included, are still on the server (a deployment keeps them);
- its migrator answers `status` with 0, every migration it knows applied and no other.

An older API against a newer database is not supported, so a rollback never crosses a migration. To return to a release older than the database, deploy a release that knows its migrations, or restore the database ([migrations runbook](migrations.md), "Recovering from a bad migration"). Then `rollback.sh` moves the checkout, swaps `.env` and `.env.previous`, rolls the three containers and reads the readiness as `deploy.sh` does. Running it again goes forward to the release it left.

## When a rollout fails

The containers of the new release did not all become healthy within 5 minutes, or the API did not answer `Healthy` or `Degraded` in time. What `deploy.sh` does next depends on whether the release applied migrations:

| Situation | What `deploy.sh` did | What to do |
|---|---|---|
| The release applied no migration, and the release in `.env.previous` answers `status` with 0 | It went back to that release: the checkout, `.env`, `.env.previous` as it was before the run, and the containers. It exits 1 and names the state the API answers in. | Read the new release's logs (below), fix the cause in a new release or in the setting it names, and deploy again. |
| The release applied migrations | It stayed on the new release, because no earlier release supports its schema. | Fix forward with a new release, or restore the database to the point before the deployment and then deploy the previous release ([migrations runbook](migrations.md), "Recovering from a bad migration"). |
| The release in `.env.previous` answers `status` with anything but 0 | It stayed on the new release, naming the exit code. | Exit 4: the database is ahead of that release, so fix forward. Exit 2 or 1: the previous release's migrator cannot read its configuration or the database; fix that first, then run `rollback.sh` or deploy again. |
| Going back failed too | Neither release became ready. | Read both releases' logs, fix the shared cause (a setting, a Key Vault reference, a client certificate, or the database's firewall rule `home`), then deploy the release that should run. |
| The release `.env` named already (deploying it again) | It stayed on that release, with the checkout, `.env` and `.env.previous` as they were, and left its containers for diagnosis. | Read the logs, fix the cause and deploy again, or run `rollback.sh` to go to the release `.env.previous` names. |
| The first deployment, with no earlier release | It left the new release in `.env` with its containers, for diagnosis. | Read the logs, fix the cause, and deploy again. |

The containers' logs, from `/srv/erp-ai-pro/ERP-AI-Pro/infra/compose`:

```bash
docker compose -f compose.yaml -f compose.production.yaml logs --since 30m api web proxy
docker compose -f compose.yaml -f compose.production.yaml ps
```

A failed migration, which `deploy.sh` reports before any container changes, is in the [migrations runbook](migrations.md), "When the migrator fails". When `migrate` fails part-way, the migrations it applied before the failure stay. `deploy.sh` then asks the running release's migrator, and an exit 4 there means the running API now faces a schema it does not know: fix forward, or restore the database.

## What the scripts refuse

| Message (shortened) | Cause | Action |
|---|---|---|
| run this as the deploy account erp-ai-pro | another account ran it | sign in as `erp-ai-pro` |
| run the copy of this script in the deployment checkout | a clone elsewhere ran it | run `/srv/erp-ai-pro/ERP-AI-Pro/scripts/deploy/deploy.sh` |
| a deployment, a rollback, a restore, the nightly retention run or backup, the stack's start at boot or the minute's look for an unhealthy container still holds the lock after 14 minutes | one of them runs on | wait for it (`systemctl status erp-ai-pro.service erp-ai-pro-retain.service erp-ai-pro-backup.service erp-ai-pro-heal.service`), then run it again |
| an installed update waits for the server's restart | less than half an hour to the 03:00 restart | run it after the restart; `/var/run/reboot-required.pkgs` names the updates |
| is not on main | the tag names a commit outside `main` | release from `main` only |
| the deployment checkout has local changes | a tracked file was edited on the server | put it back with `git -C /srv/erp-ai-pro/ERP-AI-Pro checkout -- <file>` |
| gh … is older than 2.102.0, or gh does not run | the GitHub CLI is missing or old | run the bootstrap again ([host setup runbook](host-setup.md)) |
| cannot download … of v0.1.0 | the release is not published, or one of its files is missing | wait for the release workflow, or re-run it |
| the images of v0.1.0 are not the ones its release workflow built | a bundle does not verify | deploy nothing; find out why before anything else, because a verified release never fails here |
| fix … .env first, or fix or remove … .env.previous | a release value in the file is not in its exact form | put the lines back as `deploy.sh` wrote them, or remove `.env.previous` when no release ran before |
| this server runs an own api image …, and this deployment names none | the deployment names fewer images of the server's own than run | name the image built over this release with `--api-image` or `--web-image`, or run the release's again with `--release-images` |
| Docker finds no api image … here | the image is not on this server under that digest, or it was loaded where Docker finds no loaded image by its digest | load or pull it as `erp-ai-pro` ("Images of the server's own"), and take the digest from `docker image ls --digests` |
| the api image with the digest … states the version … | the name and the digest belong to two versions | name the image by the version it states |
| the api image … runs here with the digest …, and this deployment names another image of that version | the image was built again under the version that runs | build it under a version of its own, and load the running one again, which the way back needs |
| the migrator of v0.1.0 exited 2 | it could not load its configuration, which its output names: a setting, its certificate, or a Key Vault secret its identity may not read | fix what it names ([migrations runbook](migrations.md), "When the migrator fails"); a secret of a server's own image is granted as in "Images of the server's own" |
| the migrator of v0.1.0 finds migrations it does not know applied (exit 4) | the database belongs to a newer release, or to images of the server's own with further modules | deploy that release or a later one, naming those images as in "Images of the server's own" |

## Files the scripts keep

| File | Content |
|---|---|
| `/srv/erp-ai-pro/ERP-AI-Pro/infra/compose/.env` | the stack's values; `deploy.sh` and `rollback.sh` write its four release lines, `IMAGE_TAG`, `API_IMAGE_DIGEST`, `WEB_IMAGE_DIGEST` and `PROXY_IMAGE_DIGEST`, and, for images of the server's own, `API_IMAGE` and `WEB_IMAGE`; nobody edits them by hand. `compose.production.yaml` refuses to start without the four |
| `/srv/erp-ai-pro/ERP-AI-Pro/infra/compose/.env.previous` | the same lines for the release before, 0600, read by `rollback.sh` and by a failed rollout going back |
| `/srv/erp-ai-pro/deploy.lock` | the lock the two scripts and the two units share; its content is empty |

Both files are written through a staged copy and one rename, so an interruption leaves each either as it was or complete.
