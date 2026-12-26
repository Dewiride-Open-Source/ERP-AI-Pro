"use client";

import { ConfirmDialog } from "@dewiride/erp-ui/components/feedback/confirm-dialog";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import { PencilIcon, Trash2Icon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";
import { toast } from "sonner";

import { clientPath } from "../../clients/components/client-paths";
import {
  ClientActionButton,
  ClientActionRefusalMessage,
  settleClientAction,
} from "../../details/components/client-action-controls";
import {
  alreadyDeleted,
  goneFromList,
  type ClientActionRefusal,
} from "../../details/components/client-action-text";
import { editEngagementPath } from "../../engagements/components/engagement-paths";
import { deleteEngagement } from "../server/actions";

import { engagementDeletion } from "./engagement-action-text";

export function EngagementActions({
  clientId,
  engagementId,
  name,
  ended,
}: {
  clientId: string;
  engagementId: string;
  name: string;
  ended: boolean;
}) {
  return (
    <div className="flex flex-wrap items-start gap-2" data-testid="engagement-actions">
      <Button asChild variant="outline" size="sm">
        <Link href={editEngagementPath(clientId, engagementId)} data-testid="engagement-edit">
          <PencilIcon data-icon="inline-start" aria-hidden />
          Edit details
        </Link>
      </Button>
      <DeleteAction clientId={clientId} engagementId={engagementId} name={name} ended={ended} />
    </div>
  );
}

// A deleted contract has no page any more, so the person goes back to the client, and the address of the contract leaves the history
// rather than answering "not found" on Back. The refresh drops the pages the browser keeps for Back, which still name the contract.
function DeleteAction({
  clientId,
  engagementId,
  name,
  ended,
}: {
  clientId: string;
  engagementId: string;
  name: string;
  ended: boolean;
}) {
  const router = useRouter();
  const [pending, startDeletion] = useTransition();
  const [refusal, setRefusal] = useState<ClientActionRefusal>();
  const question = engagementDeletion(name, ended);

  const confirm = () => {
    setRefusal(undefined);
    startDeletion(async () => {
      const outcome = await settleClientAction(() => deleteEngagement(clientId, engagementId));
      if (!outcome.done) {
        setRefusal(outcome);
        return;
      }
      if (outcome.alreadyDeleted) toast.info(goneFromList(name), { description: alreadyDeleted });
      else toast.success(question.done);
      router.replace(clientPath(clientId));
      router.refresh();
    });
  };

  return (
    <div className="grid justify-items-start gap-1">
      <ConfirmDialog
        trigger={
          <ClientActionButton
            pending={pending}
            icon={Trash2Icon}
            variant="outline"
            size="sm"
            data-testid="engagement-delete-action"
          >
            Delete
          </ClientActionButton>
        }
        title={question.title}
        description={question.description}
        cancelLabel={question.cancel}
        confirmLabel={question.confirm}
        tone="destructive"
        onConfirm={confirm}
      />
      {refusal === undefined ? null : (
        <ClientActionRefusalMessage refusal={refusal} testId="engagement-delete-error" />
      )}
    </div>
  );
}
