#!/usr/bin/env bash

USAGE='Usage: bash scripts/azure/email.sh --label <local-dev|production> --address <address> --name <name> [--dry-run] [--params <file>]
       bash scripts/azure/email.sh --label <local-dev|production> --off [--dry-run] [--params <file>]

Writes how the ERP of a label sends its emails: Erp:Platform:Email:SenderAddress
and SenderName first and Erp:Platform:Email:Delivery last, so an API that starts
in between still sends none. With --off only Delivery changes, to none.

production sends through Microsoft 365. The mailbox --address names must exist,
carry --name as its display name, because people see the name of the mailbox,
and refuse sign-ins; docs/operations/runbooks/email.md creates it and gives the
ERP the right to send from it. local-dev writes every email as a file, so its
address and name are only what the files show and need no mailbox.

The API reads the three settings when it starts, so a change reaches a running
API through a restart alone. Safe to run repeatedly; writes only what differs.

Options:
  --label <label>      The label to write: local-dev or production.
  --address <address>  The address the emails come from, such as erp@example.com.
  --name <name>        The name people see as the sender, 1 to 64 characters.
  --off                Stop the emails of the label.
  --dry-run            Print every change that would be made; change nothing.
  --params <file>      Parameter file (default: scripts/azure/params.env).
  --help               Show this help.'

# shellcheck source=lib/common.sh
source "$(dirname -- "${BASH_SOURCE[0]}")/lib/common.sh"
# shellcheck source=lib/appconfig.sh
source "$(dirname -- "${BASH_SOURCE[0]}")/lib/appconfig.sh"
# shellcheck source=lib/email.sh
source "$(dirname -- "${BASH_SOURCE[0]}")/lib/email.sh"

readonly SENDER_NAME_MAX_LENGTH=64

LABEL=''
ADDRESS=''
SENDER_NAME=''
OFF=0

parse_email_args() {
  local -a rest=()
  while (( $# > 0 )); do
    case "$1" in
      --label | --address | --name)
        [[ -n "${2:-}" ]] || die "$1 requires a value"
        case "$1" in
          --label) LABEL="$2" ;;
          --address) ADDRESS="$2" ;;
          --name) SENDER_NAME="$2" ;;
        esac
        shift
        ;;
      --label=*) LABEL="${1#--label=}" ;;
      --address=*) ADDRESS="${1#--address=}" ;;
      --name=*) SENDER_NAME="${1#--name=}" ;;
      --off) OFF=1 ;;
      *) rest+=("$1") ;;
    esac
    shift
  done
  parse_args "${rest[@]}"
  (( ${#ARGS[@]} == 0 )) || die "unexpected argument '${ARGS[0]}'"
  case "$LABEL" in
    local-dev | production) ;;
    '') die "--label is required: local-dev or production" ;;
    *) die "--label must be local-dev or production; '$LABEL' was rejected" ;;
  esac
  if (( OFF )); then
    [[ -z "$ADDRESS$SENDER_NAME" ]] || die "--off takes neither --address nor --name"
    return 0
  fi
  local address_pattern='^[^][:space:][:cntrl:]"<>()[,;:\\@]+@[^][:space:][:cntrl:]"<>()[,;:\\@]+\.[^][:space:][:cntrl:]"<>()[,;:\\@]+$'
  [[ "$ADDRESS" =~ $address_pattern ]] || die "--address must be one email address, such as erp@example.com; '$ADDRESS' was rejected"
  [[ "$SENDER_NAME" == *[![:space:]]* ]] || die "--name is required: the name people see as the sender"
  [[ "$SENDER_NAME" != *[[:cntrl:]]* ]] || die "--name must not hold a control character"
  (( ${#SENDER_NAME} <= SENDER_NAME_MAX_LENGTH )) || die "--name must be at most $SENDER_NAME_MAX_LENGTH characters; '$SENDER_NAME' has ${#SENDER_NAME}"
}

check_mailbox() {
  log_step "The mailbox $ADDRESS"
  local account_id display_name enabled
  account_id="$(sender_account_field "$ADDRESS" id)" || die "cannot look the account '$ADDRESS' up in the directory"
  [[ -n "$account_id" ]] || die "no account of the tenant signs in as '$ADDRESS'; create the shared mailbox first ($EMAIL_RUNBOOK)"
  display_name="$(sender_account_field "$ADDRESS" displayName)" || die "cannot read the name of '$ADDRESS'"
  [[ "$display_name" == "$SENDER_NAME" ]] \
    || die "the mailbox is called '$display_name', and that is the name people see, not '$SENDER_NAME'; rename the mailbox or pass its name ($EMAIL_RUNBOOK)"
  enabled="$(sender_account_field "$ADDRESS" accountEnabled)" || die "cannot read whether '$ADDRESS' accepts sign-ins"
  [[ "${enabled,,}" == false ]] || die "someone could sign in as '$ADDRESS'; run: az ad user update --id $ADDRESS --account-enabled false"
  log_info "exists, is called '$display_name' and refuses sign-ins"
}

main() {
  parse_email_args "$@"
  load_params
  cd -- "$REPO_ROOT" || die "cannot change to $REPO_ROOT"
  require_command az node

  log_step "Checking the Azure CLI sign-in"
  ensure_login

  if (( OFF )); then
    log_step "Label $LABEL: no emails"
    ensure_kv "$EMAIL_DELIVERY_KEY" "$LABEL" "$EMAIL_DELIVERY_NONE"
  else
    [[ "$LABEL" != production ]] || check_mailbox
    log_step "Label $LABEL: emails from $SENDER_NAME <$ADDRESS>"
    ensure_kv "$EMAIL_SENDER_ADDRESS_KEY" "$LABEL" "$ADDRESS"
    ensure_kv "$EMAIL_SENDER_NAME_KEY" "$LABEL" "$SENDER_NAME"
    ensure_kv "$EMAIL_DELIVERY_KEY" "$LABEL" "$(email_delivery "$LABEL")"
  fi

  log_step "Summary"
  if (( DRY_RUN )); then
    log_info "dry run: nothing was changed"
  elif [[ "$LABEL" == production ]]; then
    log_info "recreate the server's api container to apply it (docs/operations/runbooks/secrets.md, section 4)"
  else
    log_info "restart the local API to apply it"
  fi
  log_info "next step: bash scripts/azure/verify.sh --labels"
}

main "$@"
