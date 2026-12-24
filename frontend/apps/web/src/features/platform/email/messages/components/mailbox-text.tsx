import type { Mailbox } from "./email-rows";

export function MailboxText({ mailbox: { name, address } }: { mailbox: Mailbox }) {
  return (
    <span className="grid min-w-0 gap-0.5 wrap-anywhere">
      <span>
        <BreakAtSign text={name} />
      </span>
      {address === name ? null : (
        <span className="text-sm text-muted-foreground">
          <BreakAtSign text={address} />
        </span>
      )}
    </span>
  );
}

function BreakAtSign({ text }: { text: string }) {
  const at = text.lastIndexOf("@");
  if (at < 0) return text;

  return (
    <>
      {text.slice(0, at)}
      <wbr />
      {text.slice(at)}
    </>
  );
}
