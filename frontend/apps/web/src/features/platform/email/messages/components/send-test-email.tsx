"use client";

import { MailCheckIcon } from "lucide-react";

import { useLaterRefreshes } from "../hooks/use-later-refreshes";
import { sendTestEmail } from "../server/actions";

import { EmailAction } from "./email-action";

export function SendTestEmail() {
  const refreshLater = useLaterRefreshes();

  return (
    <EmailAction
      label="Send me a test email"
      icon={MailCheckIcon}
      send={sendTestEmail}
      onSent={refreshLater}
      align="start"
      testId="email-send-test"
    />
  );
}
