# Runbook: the ERP's emails

The ERP sends every email from one shared mailbox through Microsoft Graph, in local development as in production. This runbook creates the mailbox, gives the ERP the right to send from it and from no other, sets the domain's records, turns the emails on, and says what to do when an email does not arrive. Design: [ADR-0070](../../adr/0070-emails-queued-in-the-senders-transaction-sent-by-one-job-through-microsoft-graph-from-one-shared-mailbox.md); how the ERP queues and sends: [emails](../../architecture/email.md).

The address below is `erp@example.com` and the name `ERP`; use the company's own. Neither belongs in the repository.

## What sends the emails

| Part | What it is |
|---|---|
| The mailbox | a shared mailbox of Exchange Online: free up to 50 GB in a tenant that has Exchange Online, and closed to sign-ins. The name people see as the sender is the mailbox's display name. It keeps no copy of what the ERP sends; its Inbox receives the reports of emails that could not be delivered, which can quote the email, and the replies people write although the email says nobody reads them |
| The right to send | the Exchange role `Application Mail.Send`, given to the enterprise application of each sign-in registration (`ERP-AI-Pro Web (production)` and `ERP-AI-Pro Web (local-dev)`) over a scope that holds this one mailbox. Never the permission `Mail.Send` in Microsoft Entra ID: the two add up, and that one covers every mailbox of the company |
| The settings | `Erp:Platform:Email:Delivery`, `SenderAddress` and `SenderName` under the labels `production` and `local-dev`, written together by `scripts/azure/email.sh`, one label a run |
| The domain's records | SPF, DKIM and DMARC in the domain's DNS, by which other mail services recognise the company's emails |

## Set it up

As an Exchange Administrator or a Global Administrator, in PowerShell with the module `ExchangeOnlineManagement`, and in Git Bash signed in with `az login` as the operator.

### 1. Create the mailbox and close it to sign-ins

```powershell
Connect-ExchangeOnline
New-Mailbox -Shared -Name "ERP" -DisplayName "ERP" -Alias erp -PrimarySmtpAddress erp@example.com
Get-Mailbox erp@example.com | Format-List DisplayName, PrimarySmtpAddress, UserPrincipalName, RecipientTypeDetails
```

`RecipientTypeDetails` must be `SharedMailbox`, and `UserPrincipalName` must equal the address, because Microsoft Graph finds the mailbox by it; when it differs, `Set-Mailbox erp@example.com -MicrosoftOnlineServicesID erp@example.com` sets it. A mailbox made in PowerShell comes with an account that could sign in, with a password nobody knows. Close it:

```bash
az ad user update --id erp@example.com --account-enabled false
```

The person who looks after the ERP opens the mailbox in Outlook to read the reports of undelivered emails:

```powershell
Add-MailboxPermission erp@example.com -User <their address> -AccessRights FullAccess -InheritanceType All
```

### 2. Give the ERP the right to send from it

Both ids are the enterprise application's; the object id shown on the app registration's page is another one and does not work here. `<client id>` is `Erp:Platform:Identity:ClientId` under the label `production`, which `entra.sh` prints as `PRODUCTION_CLIENT_ID`, and under `local-dev`, printed as `LOCAL_DEV_CLIENT_ID`: look each application up by it and never by its name, which a second one can carry.

```powershell
$app = az ad sp show --id <client id> --query "{appId: appId, id: id}" --output json | ConvertFrom-Json
Get-Recipient -Filter "EmailAddresses -eq 'erp@example.com'"
New-ServicePrincipal -AppId $app.appId -ObjectId $app.id -DisplayName "ERP-AI-Pro Web (production)"
New-ManagementScope -Name "ERP-AI-Pro sender" -RecipientRestrictionFilter "EmailAddresses -eq 'erp@example.com'"
New-ManagementRoleAssignment -Name "ERP-AI-Pro sends from its mailbox" -App $app.appId -Role "Application Mail.Send" -CustomResourceScope "ERP-AI-Pro sender"
```

For local development, `$app` is read again with the client id of `local-dev`, and the same scope is given to it:

```powershell
New-ServicePrincipal -AppId $app.appId -ObjectId $app.id -DisplayName "ERP-AI-Pro Web (local-dev)"
New-ManagementRoleAssignment -Name "ERP-AI-Pro (local-dev) sends from its mailbox" -App $app.appId -Role "Application Mail.Send" -CustomResourceScope "ERP-AI-Pro sender"
```

`Get-Recipient` shows what the scope will hold and must list the one mailbox. Then prove the right of each application, and that it ends there:

```powershell
Test-ServicePrincipalAuthorization -Identity $app.appId -Resource erp@example.com | Format-Table RoleName, GrantedPermissions, AllowedResourceScope, InScope
Test-ServicePrincipalAuthorization -Identity $app.appId -Resource <any other mailbox> | Format-Table RoleName, GrantedPermissions, AllowedResourceScope, InScope
```

`InScope` is `True` for the first and `False` for the second. The test reads the right at once; Exchange itself takes 30 minutes to 2 hours to honour it for an application already in use, and the ERP keeps trying an email that long. `bash scripts/azure/verify.sh --entra` fails while a sign-in registration holds an application permission of any API in Entra besides `User.Read.All` of Microsoft Graph, or the runtime, migrator or backup registration holds one at all, because one over mailboxes reaches every mailbox whatever this scope says.

### 3. The domain's records

Read what the domain has first, because it may have sent email for years:

```powershell
Resolve-DnsName example.com -Type TXT
Resolve-DnsName _dmarc.example.com -Type TXT
Get-DkimSigningConfig -Identity example.com | Format-List Enabled, Status, Selector1CNAME, Selector2CNAME
```

In this order, each where the domain's DNS is managed:

1. **SPF**: one TXT record on the domain that names every service allowed to send for it. With Microsoft 365 alone it is `v=spf1 include:spf.protection.outlook.com -all`. A domain has one such record at most: when one exists, add the `include` to it.
2. **DKIM**: two CNAME records, `selector1._domainkey` and `selector2._domainkey`, pointing to the two values `Get-DkimSigningConfig` shows; a domain it does not list yet gets them from `New-DkimSigningConfig -DomainName example.com -Enabled $false`. Once DNS answers with them, `Set-DkimSigningConfig -Identity example.com -Enabled $true` starts the signing.
3. **DMARC**: a TXT record on `_dmarc`, tightened in steps: `v=DMARC1; p=none; rua=mailto:<an address that reads the reports>` first, then `p=quarantine`, then `p=reject`, each only after the reports show that every service the company really sends with passes. Never start with `p=reject`: it makes other companies refuse the company's own email wherever SPF and DKIM are incomplete.

These records cover every email of the domain, the people's included, so a change to one that exists is agreed with whoever manages the company's email.

### 4. Turn the emails on

```bash
bash scripts/azure/email.sh --label production --address erp@example.com --name "ERP" --dry-run
bash scripts/azure/email.sh --label production --address erp@example.com --name "ERP"
bash scripts/azure/verify.sh --labels
```

The same with `--label local-dev` turns them on for `dotnet run`. The script refuses an address no account of the tenant has, a name that is not the mailbox's own and a mailbox that accepts sign-ins. The API reads the three settings when it starts, so recreate the server's api container as the [secrets runbook](secrets.md), section 4, shows, or start `dotnet run` again. Then open **Emails** in the ERP as an administrator, send yourself a test email, and check in the message that arrived that the sender's name is right and that its headers say `spf=pass`, `dkim=pass` and `dmarc=pass`.

## Local development

An ERP on a developer's computer sends real emails from the same mailbox, to whoever its own database names: an approval asked for there reaches the approver at their work address. Its links lead to `http://localhost:3000`, which opens only on that computer. `bash scripts/azure/email.sh --label local-dev --off` and a restart of `dotnet run` stop them.

## When an email does not arrive

Open **Emails** in the ERP and find it by its recipient or subject.

| What the page says | What to do |
|---|---|
| This ERP is not set up to send emails | the setting `Delivery` is `none` or the API has not started since it was written: section "Turn the emails on" |
| Microsoft 365 could not be reached or could not take the email | nothing: the ERP tries 12 times over about six hours. After an outage longer than that, **Send again** |
| Microsoft 365 does not let the ERP send from its email address | the role is missing, holds another mailbox, or is less than two hours old: `Test-ServicePrincipalAuthorization` of section 2. Then **Send again** |
| Microsoft 365 has no mailbox with the ERP's email address | the address in the settings is wrong, or the mailbox was deleted (it can be restored for 30 days) |
| Microsoft 365 did not accept this email. One of its addresses may be wrong | correct the person's or the customer's address, then have the ERP make the email again; sending the same one again meets the same refusal |
| Sent | Microsoft 365 took it. Look for a report of failed delivery in the mailbox's Inbox, and delete it once it is dealt with, because it can quote the email; ask the person to look in their junk mail, then follow the message with **Message trace** in the Exchange admin center |

The reason also stands on the page **Background jobs**, at the job "Send an email", and the api's log names the status and code Microsoft Graph answered, never an address or a subject.

An address outside the company that puts the ERP's emails into junk mail usually misses one of the domain's records: the headers of the received message show which of `spf`, `dkim` and `dmarc` did not pass.

## Limits

An Exchange Online mailbox sends at most 30 messages a minute and to 10,000 recipients a day; what goes beyond the minute's 30 waits at Microsoft. Microsoft Graph takes four emails at a time from the ERP, which sends no more than two (`Erp:Platform:Jobs:MaxConcurrentRuns`), and the files of one email are at most 3,000,000 bytes together. A module that must write to thousands of people needs another service, never this mailbox.

## Changes

- **Another name**: `Set-Mailbox erp@example.com -DisplayName "<name>"`, then `email.sh` with the same name, then the restart.
- **Another address**: a new mailbox through sections 1 and 2, `email.sh` for both labels, the restarts, and the old scope and assignments removed with `Remove-ManagementRoleAssignment` and `Remove-ManagementScope`.
- **No emails for a while**: `bash scripts/azure/email.sh --label production --off` and the restart. An email still on its way then is given up as "not set up to send emails". **Send again** answers the same while they are off, and sends it once they are on again. Nothing is queued meanwhile: afterwards only the approvers of a request that started to wait in between and still waits get their email after all.
- **A new sign-in certificate** changes nothing here. A sign-in registration made anew does: its enterprise application has other ids, so section 2 is done again.

## Never

- Never grant `Mail.Send`, or any other permission over mailboxes, to the ERP's registrations in Microsoft Entra ID.
- Never open the mailbox's account for sign-ins or give it a password.
- Never use the mailbox for people's own correspondence: whoever can read it reads the reports of undelivered emails and the replies, with the names, figures and files they quote.
