#!/usr/bin/env bash

if [[ -n "${ERP_AZURE_EMAIL_SH_LOADED:-}" ]]; then
  return 0
fi
readonly ERP_AZURE_EMAIL_SH_LOADED=1

# shellcheck source=common.sh
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

readonly EMAIL_DELIVERY_KEY='Erp:Platform:Email:Delivery'
readonly EMAIL_SENDER_ADDRESS_KEY='Erp:Platform:Email:SenderAddress'
readonly EMAIL_SENDER_NAME_KEY='Erp:Platform:Email:SenderName'
readonly EMAIL_DELIVERY_NONE='none'
readonly EMAIL_RUNBOOK='docs/operations/runbooks/email.md'

email_delivery() {
  case "$1" in
    local-dev) printf 'folder' ;;
    production) printf 'microsoft365' ;;
    *) die "email_delivery: unknown label '$1'" ;;
  esac
}

sender_account_field() {
  local address="$1" field="$2"
  az_read rest --method get --url 'https://graph.microsoft.com/v1.0/users' \
    --url-parameters "\$filter=userPrincipalName eq $(odata_string_literal "$address")" "\$select=id,displayName,accountEnabled" \
    --query "value[0].$field" --output tsv
}
