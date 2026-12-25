# ADR-0073: A server's own api and web images over a release, and the facts of an image described by its source tree

Status: accepted
Date: 2026-12-25

## Context

- **Modules of one's own could be composed, but not deployed.** ADR-0071 lets anybody compose the Community's modules with their own in programs and a web app of their own. The server this repository prepares ran the Community's three images alone: `compose.production.yaml` named nothing else, and `deploy.sh` pulled, verified and rolled out nothing else. Whoever has a module of their own had to edit files of the deployment checkout, which `deploy.sh` refuses, or give up the scripts and with them the migrator's answer before a rollout, the way back, the nightly retention and the heal unit.
- **What an image is was written in code.** The image contents check, the notices and the SBOM knew the titles, licences, programs and licence files of the Community's images as constants, so an image of another tree could be neither checked nor described with them.
- **What Docker does with a name that holds a tag and a digest.** It finds the image by its digest and ignores the tag, so `<repository>:1.0.0@<digest of 1.0.1>` runs 1.0.1 without a word. With the containerd image store, the default of a fresh installation from version 29 on, an image loaded from an archive keeps the digest it was built with, and loading a second image under the same name takes the name from the first, which nothing finds by its digest from then on. Without that store, Docker finds no loaded image by a digest.
- **What Docker Compose does with the same variable in several places.** A variable of the environment wins over every `--env-file`, an empty one included, and a later file wins over an earlier one only for the variables it holds.
- **The rule for extension points** (ADR-0030): one exists here for a Community reason, with a Community implementation and a Community test.

## Decision

- **`API_IMAGE` and `WEB_IMAGE` name an image that runs in place of the release's**, in `compose.yaml` and `compose.production.yaml` alike. Unset or empty, the release's image runs. The proxy is always the release's: no module adds anything to it, and its TLS policy and limits are what the release checked.
- **Such an image holds what the release's holds at the same paths**, the migrator under its name included. One compose file then runs either, and a rollback, which runs earlier images with the compose files of their release, goes from one to the other.
- **A server deploys a release and runs its own images over it**: `deploy.sh v0.5.0 --api-image <image> --web-image <image>`, either or both, each named whole, `<repository>:<version>@sha256:<digest>`. The compose files, the proxy, the units and the scripts stay those of the release, which is verified whole as ever. The own api image's migrator is the one asked and run.
- **The script finds an own image on the server and never fetches it.** It stops before it changes anything when Docker finds no image under the digest, when the version the image states (`org.opencontainers.image.version`) is not the one it is named by, or when the own image that runs bears that version under another digest. Who built it is not its question: whoever puts it on the server checks that first.
- **A deployment names the server's own images every time.** One that names fewer of them than run is refused unless it carries `--release-images`, because the release's programs know nothing of what the own ones brought into the database, and a forgotten option must not put them back.
- **The two files stay the whole state.** `.env` names the own images beside the release's four values and `.env.previous` keeps them, so `rollback.sh`, the start at boot, the nightly retention and the backup follow without knowing more. `release-images.env`, which a release publishes, stays exactly the four values. When the scripts run Compose on another release than `.env` names, they state both variables in its environment, empty for the release's image, because `.env` would otherwise keep its own in force.
- **`infra/docker/images.json` describes the images of its source tree**: the product, the registry, the repository, the vendor, the licence files, the statement that opens the notices, and per image its title, its description, its licences and what it holds. The contents check, the notices, their drift check and the compose smoke test read it, from this tree or from the one `--root` names, and the SBOM reads the image alone.
- **The checks of a tree take that tree**: `folder-size.ts` and `comment-policy.ts` take `--root`, `drift.ts` of `scripts/api-client` compares the client of another program (`--document`, `--package`), and the architecture rules hold for a tree that has no module yet.

## Options rejected

- **A compose file of the server's own beside the two**: it could change anything, the hardening included, and nothing here could check it; the scripts and the units would all have to name it.
- **Pulling the own images from a registry**: a private one needs a credential kept on the server, and no rule of this repository could say whose signature counts. Loading an archive needs neither, and a server that can read a registry pulls first and deploys then.
- **Naming an own image by its tag alone**: a tag moves, and the digest is what the rollback and the clean-up compare.
- **Following the running images when a deployment names none**: the images built over the release before would run with the compose files and the proxy of this one.
- **An own proxy image**: it would take the one place where TLS, body limits and the log's rules hold out of what a release checks.
- **The facts of an image as options of each check**: five commands would repeat them, and a forgotten one would pass.

## Consequences

- **Whoever hosts modules of their own keeps every script of this repository**: the migrator's answer, the rollout, the way back, the nightly runs and the restore.
- **The first release that knows the options is the one after v0.4.0.** A deployment continues with the release's own script, so an earlier release refuses them, and the checkout goes back.
- **An image built over another release than the one it is deployed with is not noticed.** The scripts ask an own image for its version alone, so whoever builds it states the release it was built over, beside the image or in a label of their own.
- **A rebuilt server needs its own images put on it again** before the deployment, because no public registry keeps them.
- **The two images of the release are verified even when neither runs**, so one path covers both cases.
- **Not proven here**: an image of another tree, built and run. The example tree of ADR-0071 is part of no image; what the scripts do with one is proven against stand-ins, and what the checks expect of one by their unit tests.
