# Local development

## Prerequisites

| Tool | Version | Check |
|---|---|---|
| .NET SDK | 11.0.x (band pinned in `backend/global.json`) | `dotnet --version` |
| Node.js | 26 LTS | `node --version` |
| pnpm | 12 | `npm i -g pnpm@12` then `pnpm --version` |
| Docker Desktop | current, with Compose v2; also runs the Azurite storage emulator the backend tests need (section "Attachments storage") | `docker compose version` |
| Azure CLI | current, with Bicep (`az bicep install`), signed in to the Dewiride tenant | `az account show`, `az bicep version` |
| SQL Server | SQL Server 2025 Developer (default instance, compatibility level 170); Windows sign-in for host processes; TCP/IP, mixed-mode sign-in and a SQL login only for the container stack (section "Containers") | SQL Server Management Studio |
| Git | `core.longpaths true` on Windows | `git config core.longpaths` |

## First run

```bash
git clone https://github.com/Dewiride-Open-Source/ERP-AI-Pro.git
cd ERP-AI-Pro

# backend
cd backend
dotnet restore
dotnet tool restore                                        # dotnet-ef and kiota from .config/dotnet-tools.json
dotnet build --no-restore -warnaserror
dotnet user-secrets set "Erp:Platform:Database:ConnectionString" "Server=localhost;Database=ErpAiPro;Integrated Security=True;Encrypt=True;TrustServerCertificate=True" --project Hosts/Api/Dewiride.Erp.Host.Api
dotnet user-secrets set "Erp:Platform:Attachments:BlobServiceUri" "https://sterpaiprodev.blob.core.windows.net/" --project Hosts/Api/Dewiride.Erp.Host.Api
# before the first dotnet run, run the block in section "Attachments storage" (from the repository root): once with area=Attachments and once with area=FieldProtection: it writes each encryption key to user secrets without displaying it, and the API refuses to start without them
dotnet user-secrets set APPCONFIG_ENDPOINT https://<store>.azconfig.io --project Hosts/Api/Dewiride.Erp.Host.Api   # after az login; the store holds every sign-in setting, and the API refuses to start without them (section "Sign-in")
node ../scripts/ef/ef.ts update --all                     # every context; creates ErpAiPro when it does not exist (docs/guides/migrations.md)
dotnet run --project Hosts/Migrator/Dewiride.Erp.Host.Migrator   # runs the code migrations and the seeders, which ef.ts does not: the countries and GST State codes of Platform/ReferenceData among them (docs/guides/migrations.md)
dotnet test --solution Dewiride.Erp.slnx                   # needs ERP_TEST_SQL_CONNECTION, ERP_TEST_BLOB_EMULATOR_HOST and Azurite running (sections "Configuration and secrets", "Attachments storage")
dotnet run --project Hosts/Api/Dewiride.Erp.Host.Api      # http://localhost:5080 with the local-dev label of the store; attachments go to the development storage account as your az login identity (section "Attachments storage")

# frontend (second terminal)
cd frontend
pnpm install --frozen-lockfile
pnpm dev                                                   # builds @dewiride/erp-api-client, then http://localhost:3000 → redirects to /login
```

`http://localhost:3000/platform/system-info`, once you have signed in with an account that holds `Erp.Admin` (section "Sign-in"), shows data the web server reads through the generated API client (`shared/api/client.ts`), and with `Erp.User` alone says you have no access; signed out it sends you to `/login`, and a run without the store never signs in; the browser reaches `/api/*` through the rewrite in `proxy.ts`. `http://localhost:5080/scalar` shows the API reference in Development.

## Configuration and secrets

- Non-secret defaults are in `backend/Hosts/Api/Dewiride.Erp.Host.Api/appsettings.json` and `appsettings.Development.json`. The Development file raises `Microsoft.AspNetCore` logging to `Information`; the request-start and request-finish lines (`Microsoft.AspNetCore.Hosting.Diagnostics`), which print the query string and with it attachment download tokens, the lines of the endpoint results (`Microsoft.AspNetCore.Http.Result`), which print file names and redirect addresses, and those of the link generator (`Microsoft.AspNetCore.Routing.DefaultLinkGenerator`), which print the links it makes at `Debug`, stay out of the log all the same. Only a level of one logging provider, such as `Logging:Console:LogLevel:Default`, or of one kind of result would let them in, so set none ([observability](observability.md), section "Attachments").
- On a developer machine every request, from the browser through the web server's rewrite and from the web server's own calls, reaches the API from the loopback address and so shares one anonymous rate-limit partition. The `local-dev` label therefore sets `Erp:Platform:RateLimiting:AnonymousPermitLimit` to 6000 per minute (`infra/appconfig/local-dev.json`); a store-less run keeps the default 600. The end-to-end API host the Playwright suite starts sets 6000 itself ([testing](testing.md)).
- The API picks its configuration source at startup. With `APPCONFIG_ENDPOINT` set it loads Azure App Configuration with the `local-dev` label and resolves the Key Vault references from the local-dev vault (including the SQL Server connection string and the two encryption keys); without it a Development host reads its configuration from `appsettings.json`, `dotnet user-secrets` and its environment only, the one Azure service it still contacts is the development storage account that holds attachments (section "Attachments storage"), and it starts only when its environment carries throwaway sign-in values, because only the store holds the real ones (section "Sign-in"). `dotnet ef` always runs the host without the store: the host sets `ERP_CONFIGURATION_SOURCE=LocalDevelopment` at EF design time, so migrations never depend on Azure.
- The database connection string has three homes on a developer machine, all Windows sign-in, none of them a committed file:
  - `dotnet run` with the store reads the Key Vault reference `Erp:Platform:Database:ConnectionString` (secret `Erp--Platform--Database--ConnectionString` in the local-dev vault, created with `az keyvault secret set --file` in the session that introduced the key, with the owner's consent).
  - `dotnet ef` and a store-less `dotnet run` read `dotnet user-secrets`: `cd backend && dotnet user-secrets set "Erp:Platform:Database:ConnectionString" "Server=localhost;Database=ErpAiPro;Integrated Security=True;Encrypt=True;TrustServerCertificate=True" --project Hosts/Api/Dewiride.Erp.Host.Api`.
  - Tests read the user environment variable `ERP_TEST_SQL_CONNECTION`, a server-level string without `Database=`: `setx ERP_TEST_SQL_CONNECTION "Server=localhost;Integrated Security=True;Encrypt=True;TrustServerCertificate=True"`; `setx` writes the user environment, which only shells opened afterwards see.
- Tests also read the user environment variable `ERP_TEST_BLOB_EMULATOR_HOST`, the host of a running Azurite (section "Attachments storage").
- To use the store, which `dotnet run` needs for its sign-in settings (section "Sign-in"): `az login --tenant <tenant id>` once, then `cd backend && dotnet user-secrets set APPCONFIG_ENDPOINT https://<store>.azconfig.io --project Hosts/Api/Dewiride.Erp.Host.Api`. `ERP_ENVIRONMENT=local-dev` and `AZURE_TOKEN_CREDENTIALS=AzureCliCredential` (which makes `DefaultAzureCredential` use the `az login` session and nothing else) come from `Properties/launchSettings.json`; `APPCONFIG_ENDPOINT` itself is never committed. The store's values take precedence over user secrets, the attachments endpoint and encryption key among them (section "Attachments storage").
- Any other machine-specific value goes to `dotnet user-secrets` (backend) and `frontend/apps/web/.env.local` (never committed). The web app validates its variables at startup (`src/shared/config/env.schema.ts`, documented in `frontend/apps/web/.env.example`): `API_INTERNAL_URL` defaults to `http://localhost:5080` in development and is mandatory when `NODE_ENV=production`; `NEXT_PUBLIC_APP_NAME` is inlined by `next build`, so changing it means rebuilding.
- Access to the store and the local-dev vault and the group to join are in [docs/operations/azure-bootstrap.md](../operations/azure-bootstrap.md), section "Developer onboarding".
- The refresh intervals under `Erp:Platform:Configuration` are read from `appsettings.json` before the store is connected; a store value never changes them.
- Integration tests never reach the store: every `ErpApiFactory` blanks `APPCONFIG_ENDPOINT` and forces the in-memory source, so the endpoint in your user secrets cannot switch a test host to Azure (a Development test host still loads the user-secrets file itself, exactly as `dotnet run` does). The `SqlTestDatabase` assembly fixture of every SQL-backed test project creates `ErpAiProTest_<yyyyMMddHHmmss>_<8 hex>` from `ERP_TEST_SQL_CONNECTION` (rights to create databases required), migrates it and drops it when the test process ends; `ErpApiFactory` points every test host at that database, so the user-secrets connection string never reaches a test. Likewise the `BlobTestContainer` assembly fixture creates the storage container `erptest-<yyyyMMddHHmmss>-<8 hex>` on the Azurite at `ERP_TEST_BLOB_EMULATOR_HOST` and deletes it when the test process ends, and `ErpApiFactory` points every test host at that container, so no test reaches the development storage account.

## Attachments storage

Attachments live in Azure Blob Storage, encrypted by the API with its own key before they leave it, so storage only ever holds unreadable data. No storage account key is used or stored anywhere: the account has Shared Key authorization disabled and the API signs in with Entra ID, or it talks to Azurite, Microsoft's Blob Storage emulator, through the emulator's well-known development account.

- `dotnet run` uses the development storage account (`sterpaiprodev` unless `ERP_AZURE_STORAGE_DEV_NAME` in `scripts/azure/params.env` names another) and sign in to it with your `az login` session (`AzureCliCredential`). Your account needs the **Storage Blob Data Contributor** role on the account's `attachments` container ([docs/operations/azure-bootstrap.md](../operations/azure-bootstrap.md), section "Developer onboarding"); a new role assignment can take up to 10 minutes to take effect, and storage refuses uploads and downloads until it has.
- With the store, `scripts/azure/provision.sh` writes the account's endpoint as `Erp:Platform:Attachments:BlobServiceUri` under the `local-dev` label, and the encryption key arrives through the Key Vault reference `Erp:Platform:Attachments:EncryptionKey` (secret `Erp--Platform--Attachments--EncryptionKey` in the local-dev vault, value `<key id>:<32 random bytes in base64>`).
- Without the store (a store-less `dotnet run`) both come from user secrets: `Erp:Platform:Attachments:BlobServiceUri` holds the same endpoint (`provision.sh` prints it as `ATTACHMENTS_BLOB_ENDPOINT_DEV`), and `Erp:Platform:Attachments:EncryptionKey` holds a copy of the vault's key (with `Erp:Platform:Attachments:RetiredEncryptionKeys` once the key has been rotated), written by the block below. Runs with and without the store therefore share one key and can each download what the other uploaded; whenever the store is connected its values take precedence.
- The field protection key (`Erp:Platform:FieldProtection:EncryptionKey`, which protects single values in the database, [field protection](../architecture/field-protection.md)) arrives the same way, and the same block with `area=FieldProtection` copies it into your user secrets; a store-less run needs both.
- The block runs from the repository root in Git Bash, signed in with `az login` to the Dewiride tenant. When the local-dev vault already holds `Erp--Platform--Attachments--EncryptionKey`, as it does for everyone after the first time, the block copies that key, and the retired keys when a rotation left any, into your user secrets. When the vault holds no key, which happens once per vault, it generates one and writes it to the vault before your user secrets; only the operator (Key Vault Secrets Officer) can write there, and for anyone else the block stops at the vault with nothing written. It never replaces a key the vault already holds (rotation is [docs/operations/runbooks/secrets.md](../operations/runbooks/secrets.md), section 5f). No key is ever displayed or passed as a command argument: the value goes from Key Vault or `openssl` into a private temporary file, from there to the vault with `--file` and to `dotnet user-secrets set` as JSON on standard input (which merges into the secrets already there, with the tool's own output discarded), and the file is shredded when the block ends, whether or not a step failed. The subshell stops at the first failed command, so a failed read or generation never stores a partial key. Run it again after every rotation of the development key.

```bash
(
  set -euo pipefail
  umask 077
  vault=kv-erp-ai-pro-dev
  area=Attachments
  case "$area" in Attachments | FieldProtection) ;; *) echo "area must be Attachments or FieldProtection" >&2; exit 1 ;; esac
  key_file="$(mktemp)"
  retired_file="$(mktemp)"
  trap 'shred -u "$key_file" "$retired_file"' EXIT
  key_count="$(az keyvault secret list --vault-name "$vault" --query "length([?name=='Erp--Platform--$area--EncryptionKey'])" --output tsv | tr -d '\r')"
  retired_count="$(az keyvault secret list --vault-name "$vault" --query "length([?name=='Erp--Platform--$area--RetiredEncryptionKeys'])" --output tsv | tr -d '\r')"
  if [ "$key_count" = 1 ]; then
    az keyvault secret show --vault-name "$vault" --name "Erp--Platform--$area--EncryptionKey" --query value --output tsv | tr -d '\r\n' > "$key_file"
    if [ "$retired_count" = 1 ]; then
      az keyvault secret show --vault-name "$vault" --name "Erp--Platform--$area--RetiredEncryptionKeys" --query value --output tsv | tr -d '\r\n' > "$retired_file"
    fi
  elif [ "$key_count" = 0 ]; then
    material="$(openssl rand -base64 32)"
    printf 'dev-%s:%s' "$(date -u +%Y%m%d%H%M%S)" "$material" > "$key_file"
    az keyvault secret set --vault-name "$vault" --name "Erp--Platform--$area--EncryptionKey" --file "$key_file" --encoding utf-8 --output none
  else
    echo "Unexpected answer from Key Vault: '$key_count'" >&2
    exit 1
  fi
  {
    printf '{"Erp:Platform:%s:EncryptionKey":"' "$area"
    cat "$key_file"
    if [ -s "$retired_file" ]; then
      printf '","Erp:Platform:%s:RetiredEncryptionKeys":"' "$area"
      cat "$retired_file"
    fi
    printf '"}'
  } | dotnet user-secrets set --project backend/Hosts/Api/Dewiride.Erp.Host.Api > /dev/null
)
```

`dotnet user-secrets list --project backend/Hosts/Api/Dewiride.Erp.Host.Api | cut -d= -f1` then lists the setting names without their values.

- `Erp:Platform:Attachments:EmulatorHost` never belongs in your user secrets: the API refuses to start when both a storage account and an emulator are configured.
- Every developer shares the development `attachments` container, and a blob is named by its content id alone, with nothing that says whose database refers to it: never delete blobs there in bulk. Dropping your local database leaves the blobs of its attachments behind (encrypted, and swept by nothing, because the sweeper works only from the upload reservations in your own database); they cost only storage.
- Backend tests always use Azurite, never the development account. Start it once in Docker Desktop and set the variable the test fixture reads; `--restart unless-stopped` brings it back after a reboot, `--inMemoryPersistence` keeps nothing on disk, and the port is published on loopback only:

```bash
docker run --detach --name erp-azurite --restart unless-stopped --publish 127.0.0.1:10000:10000 \
  mcr.microsoft.com/azure-storage/azurite:3.38.0@sha256:c26024d62bf4a5b88a40968afd217234c00e1fc9a4790dc6105d1ca7979f6eec \
  azurite-blob --blobHost 0.0.0.0 --blobPort 10000 --inMemoryPersistence --disableTelemetry
setx ERP_TEST_BLOB_EMULATOR_HOST 127.0.0.1
```

The image reference is the one in `infra/compose/compose.override.yaml`, which Dependabot keeps current; `scripts/checks/tests/image-pins.test.ts` fails while this guide or `.github/actions/start-azurite` names another. After a bump, `docker rm --force erp-azurite` and run the command again. Only the tests use this container; the compose stack runs its own (section "Containers").

## Emails

`dotnet run` with the store sends real emails through Microsoft 365 from the company's shared mailbox, as production does, once `scripts/azure/email.sh` has written the `local-dev` label ([email runbook](../operations/runbooks/email.md), section "Local development"). They reach whoever your `ErpAiPro` database names, so ask for approvals and add people there as you would in the company's ERP. The page `/platform/email` lists the emails and sends a test email to your own address. A store-less run and the local containers have no email settings, so they queue no email, and the page says so ([configuration](../configuration.md), section "Email settings by process").

## Sign-in

The API signs people in with Microsoft Entra ID and the browser keeps only its session cookie ([ADR-0031](../adr/0031-sign-in-through-entra-in-the-api.md)). The store supplies every sign-in setting, and nothing is copied into user secrets, `appsettings.Development.json`, `launchSettings.json` or any other local file:

| Setting | Where `dotnet run` reads it |
|---|---|
| `Erp:Platform:Identity:TenantId`, `ClientId` | the `local-dev` label, written by `scripts/azure/entra.sh` (the local-dev sign-in registration) |
| `Erp:Platform:Identity:WebOrigin` | the `local-dev` label, `http://localhost:3000`, written by `entra.sh` |
| `Erp:Platform:Identity:Instance`, `SessionIdleTimeout` (30 minutes), `SessionLifetime` (12 hours) | unlabelled, seeded from `infra/appconfig/defaults.json` |
| `Erp:Platform:Identity:ClientCertificate` | the Key Vault reference to `Erp--Platform--Identity--ClientCertificate` in the local-dev vault, resolved with your `az login` session (Key Vault Secrets User, [azure-bootstrap.md](../operations/azure-bootstrap.md) section 6) |

- To sign in, run `dotnet run` (with `APPCONFIG_ENDPOINT` in your user secrets, section "Configuration and secrets") and `pnpm dev`, open `http://localhost:3000/login` and choose "Continue with Microsoft". Entra shows its sign-in page and returns through `http://localhost:3000/api/auth/signin-oidc`, which sets the session cookie `__Host-erp-session` and redirects to the return address: the start page `/` for the link on the plain sign-in page, or the page that sent you to sign in (`/login?returnUrl=…`). Every page except `/login` needs a session, so opening one without it lands on the sign-in page, which returns you to that page afterwards ([ADR-0036](../adr/0036-web-sign-in-the-session-in-the-browser-and-single-sign-out.md)). To see whether the browser holds a session, open `http://localhost:3000/api/auth/me`: the signed-in person's object id, name, sign-in name, app roles and permissions when signed in, 401 `request.unauthenticated` ("Sign in to use this API.") when not; `http://localhost:3000/api/auth/session` shows when the session ends, without extending it. Only people assigned an app role (`Erp.User` or `Erp.Admin`) on the local-dev sign-in registration can sign in ([azure-bootstrap.md](../operations/azure-bootstrap.md), section 5a, "App roles").
- The API reads every sign-in setting, and `Erp:Platform:DataProtection:KeyIdentifier`, once, when it starts: after `entra.sh` or `provision.sh` changes one, or after a rotation of the sign-in certificate, restart `dotnet run`.
- A restart of `dotnet run` keeps you signed in (ADR-0032): the API keeps its Data Protection key ring, which protects the session cookie, in `%LOCALAPPDATA%\ERP-AI-Pro\DataProtection-Keys`, every key wrapped by `Erp--Platform--DataProtection--Key` in the development vault (named by `Erp:Platform:DataProtection:KeyIdentifier` under `local-dev`), and the token cache in the table `platform_caching.DistributedCacheEntries` of your `ErpAiPro` database, which `node scripts/ef/ef.ts update --all` creates. Your `az login` identity needs to read that key and wrap and unwrap with it (the operator's Key Vault Crypto Officer, or Key Vault Crypto Service Encryption User through the developers group); without it, or when the key folder cannot be written, the API refuses to start and says why. A database failure while the API checks your session answers 500 and leaves you signed in. Signing out (`POST /api/auth/logout`) records your sign-out, forgets the Entra session record of that sign-in and removes your token cache entry, so a copy of the cookie stops working at once and stays refused after you sign in again, and signing out ends every session of that person, on every device and browser, because the token cache holds one entry per person: signing out in one browser also signs you out of every other browser you signed in with.
- Signing in also sets the antiforgery cookies `__Host-erp-antiforgery` and `__Host-erp-xsrf` (ADR-0033), and signing out clears them. The web app sends the value of `__Host-erp-xsrf` in `X-XSRF-TOKEN` on every upload, delete and download link, so a script or tool that changes data with your session cookie must send it too, or gets 400 `antiforgery.token-missing`. `GET /api/auth/antiforgery` issues the pair again, but only for a request without `Sec-Fetch-Site` (a tool outside the browser, such as `curl`) or with `Sec-Fetch-Site: same-origin` (a script of a page of `http://localhost:3000`, for example `fetch('/api/auth/antiforgery')` in that page's developer console); typed into the address bar (`Sec-Fetch-Site: none`) or requested from another site, it answers 400 `request.invalid` and sets no cookie. Chromium, Edge and Firefox keep and send these `Secure` cookies over `http://localhost`; Playwright's WebKit build keeps them but sends none back, and the session cookie neither, so sign in locally with one of the others.
- Deleting the key folder, with the API stopped, signs everyone out: the cookies and the stored tokens become unreadable, and the API treats an unreadable token cache entry as signed out, so the next sign-in simply works. Never copy the folder to another machine and never point a store-less run or a test at it; those keep their key ring in memory.
- The session ends after 30 minutes without a request to the API (at most a minute sooner, because the cookie is renewed on the first request more than a minute after it was last issued, or more than half of `SessionIdleTimeout` when that is shorter than two minutes) and 12 hours after sign-in in any case. Only an answer the browser receives renews its cookie, so an open page renews it itself (`POST /api/auth/session`) on a load, a navigation, a click or a key press, at most once a minute; two minutes before an idle session ends it asks "Are you still there?", five minutes before the 12 hours run out it says the session ends soon, and once the session has ended it offers "Sign in again", which brings you back to the same page.
- Signing out works even when the session already ended while the page was open: the API then signs nothing out itself and sends the browser to Microsoft's sign-out, which asks which account to sign out, so the Microsoft sign-in of that browser ends too (a shared computer never signs the next person in as you).
- Single sign-out: when you sign out of another Microsoft app of the tenant in the same browser, Entra notifies every app with a front-channel logout URL, and the ERP then ends its sessions in that browser, those signed in from the same Microsoft sign-in; your ERP sessions on other devices stay signed in, as Microsoft's own apps behave. Entra accepts that URL only over https, so the local-dev registration (`http://localhost:3000`) has none and a sign-out elsewhere leaves a local session alone; the production registration gets it once its https web origin is set ([azure-bootstrap.md](../operations/azure-bootstrap.md), section 5a).
- Start a sign-in only by opening the page: "Continue with Microsoft", or `http://localhost:3000/api/auth/login?returnUrl=%2F` typed into the address bar. The API refuses a sign-in the browser marks as anything else (an image, a frame, a script's request) with 400 `request.invalid`; a tool that sends no `Sec-Fetch-*` headers, such as `curl`, gets the redirect to Microsoft.
- A failed sign-in lands on `/login?error=sign-in-failed`, where the page says "We could not sign you in. Try again, or ask your administrator for access."; the API log then holds the warning `A sign-in did not complete: <failure> failure with OAuth error <code>` with the category (`identity-provider`, `protocol`, `callback`, `token-validation`, `code-redemption`, `token-cache` when the token cache table could not be read or written, `session` when the session could not be started after the callback, or `unexpected`) and the OAuth error code (`none` when there is none, `unrecognised` for a value that is not one).
- Your first sign-in creates your record among the people of the ERP (the table `identity_users.Users` of your `ErpAiPro` database, which `node scripts/ef/ef.ts update --all` creates; [ADR-0039](../adr/0039-people-and-their-admission.md)) with the name and work email Microsoft holds, and every later sign-in brings both up to date. An account with `Erp.Admin` lists the people at `http://localhost:3000/api/identity/users`; one with only `Erp.User` gets 403 `request.forbidden` there. A person whose record an administrator deactivated lands on `/login?error=account-deactivated`, where the page says "Your account has been deactivated, so you cannot sign in. Ask your administrator if you need access again.", and the API log holds the warning `A sign-in was refused: the person's record is deactivated`; a person deactivated or deleted while signed in is signed out at their next request.
- An account with `Erp.Admin` searches the company directory at `http://localhost:3000/api/identity/users/directory?search=<text>` ([ADR-0040](../adr/0040-directory-invitations.md)): at most 25 people whose display name has a word starting with the text, or whose email address or sign-in name starts with it. Each person carries the `personId` of their record when the ERP already holds them. The API reads Microsoft Graph with your own session's token for `User.ReadBasic.All`, which `entra.sh` grants for the whole organisation; 403 `directory.access-denied` means Entra refused that token (run `bash scripts/azure/verify.sh --entra`, then sign out and in again), and the API log names the MSAL or Graph error code. An invitation (`POST /api/identity/users/invitations` with the person's `entraObjectId`) creates their record linked to their account; they still need an app role on the registration to sign in.
- An account with `Erp.Admin` runs "Check Microsoft accounts" on `http://localhost:3000/identity/users` ([ADR-0047](../adr/0047-user-lifecycle-the-account-check-and-the-team-handover.md)): the API asks Entra, with the application permission `User.Read.All` of the local-dev sign-in registration (`entra.sh`), whether the accounts linked to people's records are enabled, and deactivates in the local database each one disabled or deleted, which an administrator can reactivate; a 403 means the registration lacks the permission or its admin consent (`bash scripts/azure/verify.sh --entra`).
- Runs that cannot reach the store get throwaway sign-in values made for that run, never saved as settings, and none of them can complete a Microsoft sign-in, because no app registration knows their ids or certificate. Tests and the end-to-end API host that Playwright starts, locally and in `e2e.yml` ([testing](testing.md)), run `ErpApiFactory`'s test tenant, a certificate made per process and a fixed discovery document, so `GET /api/auth/login` redirects to that tenant's authorize endpoint without asking Entra, and they sign test people in through `POST /api/__test/sign-in/{persona}` instead (ADR-0035). The local containers (section "Containers") have placeholder ids and a throwaway certificate, and their `GET /api/auth/login` answers 500 because Entra has no discovery document for the placeholder tenant.
- A store-less `dotnet run` (for example against Azurite, section "Attachments storage") starts only with the same kind of throwaway values in its environment. From the repository root in Git Bash, this sets them for the current shell only and never displays the certificate (`MSYS2_ARG_CONV_EXCL` stops Git Bash from turning the certificate subject into a Windows path):

```bash
signin="$(mktemp -d)"
MSYS2_ARG_CONV_EXCL='/CN=' openssl req -x509 -newkey rsa:2048 -noenc -days 2 -subj "/CN=erp-local" -keyout "$signin/key.pem" -out "$signin/certificate.pem"
openssl pkcs12 -export -inkey "$signin/key.pem" -in "$signin/certificate.pem" -passout pass: -out "$signin/certificate.pfx"
export Erp__Platform__Identity__ClientCertificate="$(base64 -w 0 "$signin/certificate.pfx")"
rm -rf -- "$signin"
export Erp__Platform__Identity__TenantId=11111111-1111-1111-1111-111111111111 Erp__Platform__Identity__ClientId=22222222-2222-2222-2222-222222222222 Erp__Platform__Identity__WebOrigin=http://localhost:3000
```

### Manual sign-in check

The Playwright suite signs test people in without Microsoft (ADR-0035), so it never proves the parts only a real sign-in reaches: Entra's own pages and the callback from them, the sign-in certificate in Key Vault, the key ring wrapped by the Key Vault key, the store's settings and the development storage account reached with Entra. Run this check, and record the result in the pull request, whenever a change touches sign-in, the session, the antiforgery tokens, the key ring, attachment storage or the company directory, and before every release.

1. Use an account of the Dewiride tenant that holds the app role `Erp.User` (or `Erp.Admin`) on the local-dev sign-in registration ([azure-bootstrap.md](../operations/azure-bootstrap.md), section 5a, "App roles"): a test user kept for this check, or your own account.
2. Check that the local-dev sign-in registration carries the ID-token optional claim `login_hint` that step 8 relies on: `bash scripts/azure/verify.sh --entra` passes "optional claims are exactly the id token claim login_hint". When it fails, run `bash scripts/azure/entra.sh --dry-run`, then `bash scripts/azure/entra.sh` (owner-consented), and sign in again afterwards: without the claim Microsoft asks which account to sign out.
3. Start the API with the store (`cd backend && dotnet run --project Hosts/Api/Dewiride.Erp.Host.Api`, with `APPCONFIG_ENDPOINT` in your user secrets) and the web app (`cd frontend && pnpm dev`).
4. In Edge, Chrome or Firefox (not Playwright's WebKit, which drops the `Secure` cookies over `http://localhost`), open `http://localhost:3000/platform/attachments`: it sends you to the sign-in page. Choose "Continue with Microsoft" and sign in. Entra returns to `http://localhost:3000/api/auth/signin-oidc`, which sets `__Host-erp-session` and brings you back to the attachments page, with your name on the account menu at the top right.
5. Open `http://localhost:3000/`: the start page greets you by name. `http://localhost:3000/api/auth/me` shows the account's object id, name, sign-in name, app roles and permissions (every permission with `Erp.Admin`; `identity.users.departments.read`, `identity.users.designations.read`, `identity.users.org-chart.read`, `platform.attachments.files.read` and `platform.attachments.files.upload` with `Erp.User` alone), and `http://localhost:3000/api/auth/session` when the session ends. An account with `Erp.User` alone has no System entry in the menu or on the start page, and `http://localhost:3000/platform/system-info` says "You do not have access to this page". With an account that holds `Erp.Admin`, `http://localhost:3000/api/identity/users` lists your own record, `active`, with your name, work email and the time of this sign-in in `lastSignedInAt`; an account with only `Erp.User` gets 403 `request.forbidden` there, while `http://localhost:3000/api/identity/users/org-chart` lists, for every account, the active people who have joined by today with their department, designation and manager. With `Erp.Admin`, `http://localhost:3000/api/identity/users/directory?search=` followed by the first letters of your own name lists you among the people of the directory, with the `personId` of your record.
6. Open `http://localhost:3000/platform/attachments`, upload a small PNG or PDF, download it and compare it with the original, then delete it (the Delete action shows only to an account that holds `Erp.Admin`). The upload carries `X-XSRF-TOKEN` from the browser, and the download link and the delete carry it from the web server; the file is stored, encrypted, in the development storage account.
7. With an account that holds `Erp.Admin`, open `http://localhost:3000/platform/audit`: today's group starts with the deletion and the upload of step 6, each made by you, with the file's name, and the first sign-in of an account that had no record yet shows as the creation of that person's record, made by the person themself. "Download CSV" saves `change-history-<date and time>.csv` without leaving the page. An account with `Erp.User` alone has no Audit trail entry and sees "You do not have access to this page" there.
8. Open the account menu at the top right and choose Sign out. Microsoft signs the browser out without asking which account (the `logout_hint` of the `login_hint` claim) and returns to `http://localhost:3000/login?reason=signed-out`, which says "You have signed out."; `http://localhost:3000/api/auth/me` now answers 401 `request.unauthenticated`, and opening `http://localhost:3000/platform/attachments` sends you to the sign-in page again.

## Containers

`docker compose -f infra/compose/compose.yaml -f infra/compose/compose.override.yaml --profile observability up -d --wait` starts the API, web and proxy images plus the Aspire dashboard (`http://localhost:18888`) for local telemetry; the containers send it telemetry once `OTEL_EXPORTER_OTLP_ENDPOINT` and `WEB_OTEL_EXPORTER_OTLP_ENDPOINT` are set in `infra/compose/.env` ([observability](observability.md)). No SQL Server container exists: the api container reaches the owner's SQL Server through `host.docker.internal` (Docker Desktop maps it to the host) with a SQL login, because a container cannot use Windows sign-in. Attachments go to the stack's own `azurite` service (`compose.override.yaml`: data in the named volume `azurite-data`, no port published to the host); the api container reaches it as `azurite` through `Erp__Platform__Attachments__EmulatorHost`, starts only once it is healthy, and never signs in to Azure storage. The proxy serves the stack at `https://127.0.0.1:8443` (`http://127.0.0.1:8080` redirects there) and sends `/api/*` straight to the api container and everything else to the web container, with a certificate from its own authority, which the browser warns about unless you trust the root the proxy created; it creates a new one whenever its container is recreated ([ADR-0048](../adr/0048-the-edge-proxy-caddy-on-the-servers-local-address.md), [proxy runbook](../operations/runbooks/proxy.md)). The web container also answers on `http://localhost:3000`, where it rewrites `/api/*` to the api container itself through the image's standalone server, which keeps Next.js's 10 MB request body buffer (`experimental.proxyClientMaxBodySize` is raised to `"101mb"` only for `next dev` and `next start`): an upload over 10 MB through `http://localhost:3000` would be cut off at 10 MB. The stack cannot sign anyone in (its sign-in ids are placeholders), so its pages send you to `/login` and every API route but the anonymous ones answers 401; try uploads with `pnpm dev` or `next start`, whose rewrite accepts up to the 100 MiB ceiling. Before the first `up`:

1. Enable TCP/IP for the instance on port 1433 (SQL Server Configuration Manager → SQL Server Network Configuration → Protocols → TCP/IP → Enabled, IPAll → TCP Port 1433) and restart the SQL Server service.
2. Enable mixed-mode sign-in (SQL Server Management Studio → server Properties → Security → SQL Server and Windows Authentication mode) and restart the service.
3. Create a SQL login (`erp_local`) and its user in `ErpAiPro` with `db_datareader` and `db_datawriter` for the api container, which only reads and writes rows, and a second login (`erp_local_migrator`) with `db_ddladmin` as well, for the `migrator` container that applies migrations, seeds and deletes what is past its retention before the api starts. The migration `AddChangeRecords` creates the role `erp_audit_append_only` and denies it `UPDATE`, `DELETE` and `ALTER` on the schema `audit` ([ADR-0043](../adr/0043-change-records-and-the-append-only-audit-schema.md)), so the migrator's user also needs the database permission `CREATE ROLE` and `CONTROL` on `audit`, whose owner is `dbo` because the first `node scripts/ef/ef.ts update --all` (section "First run") created it under your own login; it never needs `db_owner`. Once the migration has run, the api's user joins the role, so the running api may only insert into `audit`. In SQL Server Management Studio, signed in with your own Windows login, run this once:

   ```sql
   USE [ErpAiPro];
   GRANT CREATE ROLE TO [erp_local_migrator];
   GRANT CONTROL ON SCHEMA::[audit] TO [erp_local_migrator];
   ```

   and this once `AddChangeRecords` is applied (by the stack's migrator or by `node scripts/ef/ef.ts update --all`):

   ```sql
   USE [ErpAiPro];
   ALTER ROLE [erp_audit_append_only] ADD MEMBER [erp_local];
   EXECUTE AS USER = N'erp_local';
   SELECT HAS_PERMS_BY_NAME(N'audit', N'SCHEMA', N'INSERT') AS CanInsert,
          HAS_PERMS_BY_NAME(N'audit', N'SCHEMA', N'UPDATE') AS CanUpdate,
          HAS_PERMS_BY_NAME(N'audit', N'SCHEMA', N'DELETE') AS CanDelete,
          HAS_PERMS_BY_NAME(N'audit', N'SCHEMA', N'ALTER') AS CanAlter;
   REVERT;
   ```

   The query answers `1`, `0`, `0` and `0`: the api login may read and insert in `audit`, and never update, delete or alter anything there. Your own Windows login is `sysadmin`, which no denial binds, so `dotnet run` and the tests are never held to the role; only the stack's api is.
4. Write the git-ignored file `infra/compose/secrets/Erp__Platform__Database__ConnectionString` holding `Server=host.docker.internal,1433;Database=ErpAiPro;User ID=<login>;Password=<password>;Encrypt=True;TrustServerCertificate=True`. `compose.override.yaml` mounts it as the compose secret `Erp__Platform__Database__ConnectionString` on the api service, the key-per-file provider reads `/run/secrets/Erp__Platform__Database__ConnectionString` as `Erp:Platform:Database:ConnectionString`, and the compose smoke script refuses to start without the file, naming it.
5. Write the git-ignored file `infra/compose/secrets/Erp__Platform__Database__MigratorConnectionString` with the same shape for the migrator login. `compose.override.yaml` mounts it on the migrator service only, where it becomes `Erp:Platform:Database:MigratorConnectionString`; the api service starts only after the migrator exits with 0, and the smoke script checks that it did.
6. Write the git-ignored file `infra/compose/secrets/Erp__Platform__Attachments__EncryptionKey` holding the attachments encryption key, `<key id>:<32 random bytes in base64>`. From the repository root in Git Bash, `printf 'local:%s' "$(openssl rand -base64 32)" > infra/compose/secrets/Erp__Platform__Attachments__EncryptionKey` generates and writes it without displaying it. `compose.override.yaml` mounts it on the api service only (the migrator never needs it), where it becomes `Erp:Platform:Attachments:EncryptionKey`, and the compose smoke script refuses to start without it. Keep the file: attachments the stack stored cannot be read without the key they were stored under. Write `infra/compose/secrets/Erp__Platform__FieldProtection__EncryptionKey` the same way, with a key of its own, which both the api and the migrator service mount: it becomes `Erp:Platform:FieldProtection:EncryptionKey` and protects single values in your `ErpAiPro`, which `dotnet run` with the store reads under another key, so a value one of them saved does not open in the other.
7. Write the git-ignored file `infra/compose/secrets/Erp__Platform__Identity__ClientCertificate` holding a throwaway sign-in certificate: one line with a passwordless PKCS#12 in base64. The stack cannot sign in to Azure, so it never reads the real sign-in settings: `compose.override.yaml` gives the api service the placeholder ids `11111111-1111-1111-1111-111111111111` and `22222222-2222-2222-2222-222222222222` and its own web origin `http://localhost:3000`, and this file gives it a self-signed certificate that no app registration knows, so the stack starts but can never complete a Microsoft sign-in (sign in through `dotnet run` and `pnpm dev`, section "Sign-in"). From the repository root in Git Bash (`MSYS2_ARG_CONV_EXCL` stops Git Bash from turning the certificate subject into a Windows path):

   ```bash
   signin="$(mktemp -d)"
   MSYS2_ARG_CONV_EXCL='/CN=' openssl req -x509 -newkey rsa:2048 -noenc -days 365 -subj "/CN=erp-compose-local" -keyout "$signin/key.pem" -out "$signin/certificate.pem"
   openssl pkcs12 -export -inkey "$signin/key.pem" -in "$signin/certificate.pem" -passout pass: -out "$signin/certificate.pfx"
   base64 -w 0 "$signin/certificate.pfx" > infra/compose/secrets/Erp__Platform__Identity__ClientCertificate
   rm -rf -- "$signin"
   ```

   `compose.override.yaml` mounts it on the api service only, where it becomes `Erp:Platform:Identity:ClientCertificate`, and the compose smoke script refuses to start without it. Make the file once and reuse it for every `up`: it is test data that no app registration knows and that never signs anyone in, not a setting, so keeping it in a git-ignored file leaves the rule that every sign-in setting lives in the store intact. The api refuses a certificate outside its validity, so run the commands again after a year.

## Everyday commands

See the command table in the repository README. After changing an API route, request or response, refresh the contract and the web client with `node scripts/api-client/generate.ts` (it needs `ERP_TEST_SQL_CONNECTION` and `ERP_TEST_BLOB_EMULATOR_HOST`) and commit `docs/openapi/erp.json` with `frontend/packages/api-client/src/generated`. Before a pull request: `node scripts/verify/verify.ts` (it stops at once when either test variable is missing; add `--e2e` for Playwright, `--docker` for image builds and the compose smoke test).

## Commit signing

The `main` ruleset requires signed commits once signing is configured. SSH signing reuses the key already registered with GitHub:

```bash
git config --global gpg.format ssh
git config --global user.signingkey ~/.ssh/id_ed25519.pub
git config --global commit.gpgsign true
git config --global tag.gpgsign true
```

Add the same public key to GitHub under **Settings → SSH and GPG keys** with the key type **Signing Key** so GitHub shows commits as verified. `git log --show-signature -1` confirms a signature locally.

## Troubleshooting

- `dotnet test` reports "Testing with VSTest target is no longer supported": the solution runs on Microsoft.Testing.Platform; use the .NET 11 SDK from `global.json`.
- Tests fail with a message naming `ERP_TEST_SQL_CONNECTION`: set the variable as in "Configuration and secrets" and open a new terminal, because `setx` does not change the shell it runs in.
- Tests fail with a message naming `ERP_TEST_BLOB_EMULATOR_HOST`, or cannot reach `127.0.0.1:10000`: start Azurite and set the variable as in "Attachments storage" (`docker start erp-azurite` when the container already exists), then open a new terminal.
- The API stops at startup asking for exactly one of `Erp:Platform:Attachments:BlobServiceUri` and `Erp:Platform:Attachments:EmulatorHost`: without the store, set the endpoint in user secrets as in "First run"; when an emulator host is in user secrets, remove it with `cd backend && dotnet user-secrets remove "Erp:Platform:Attachments:EmulatorHost" --project Hosts/Api/Dewiride.Erp.Host.Api`.
- The API stops at startup naming `Erp:Platform:Attachments:EncryptionKey` or `Erp:Platform:FieldProtection:EncryptionKey` (missing or not `<key id>:<32 random bytes in base64>`), or downloading an older attachment shows "not found" in its row after a key rotation (the API refuses a download link for content its configured keys cannot open, and logs an Error naming the content id): run the block in "Attachments storage" again, which copies the vault's current and retired keys into your user secrets.
- The API stops at startup naming an `Erp:Platform:Identity` setting ("… is required" or "… must be …"): `dotnet run` did not reach the store (no `APPCONFIG_ENDPOINT` in your user secrets, or `az account show` names another tenant) or `entra.sh` has not written the value yet; a store-less run needs the throwaway values of section "Sign-in". A `ClientCertificate … is not valid now` from the local containers means their certificate file has expired: write it again as in "Containers", step 7.
- Sign-in ends on "We could not sign you in": read the API's warning `A sign-in did not complete: …` (section "Sign-in"); `identity-provider` with an OAuth error such as `access_denied` comes from Entra itself, `code-redemption` from the certificate exchange.
- An upload of a file over 10 MB is refused with 400 `attachment.incomplete`: it went through the image's standalone web server, which forwards only the first 10 MB (section "Containers"; the local containers themselves answer 401, because nobody can sign in there). Upload through the API port or `pnpm dev`.
- Uploads or downloads fail right after you were given the storage role: role assignments take up to 10 minutes to reach storage; wait and retry, and check `az account show` names the Dewiride tenant.
- `dotnet ef` is not found: `cd backend && dotnet tool restore`.
- The compose smoke script stops naming a file under `infra/compose/secrets/`: create it as in "Containers".
- The stack's migrator exits with 1 at the migration `AddChangeRecords` with a permission error (`CREATE ROLE`, or `DENY` on the schema `audit`), so the api never starts: grant `erp_local_migrator` the two rights of "Containers", step 3, and start the stack again.
- `pnpm install` refuses a package released less than 24 hours ago: `minimumReleaseAge` in `pnpm-workspace.yaml` is deliberate; wait or pin the previous version.
- Playwright browsers missing: `pnpm --filter @dewiride/erp-e2e exec playwright install --with-deps`.
