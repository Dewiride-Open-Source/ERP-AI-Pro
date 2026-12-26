"use client";

import type { ClientStatus } from "@dewiride/erp-api-client";
import { ConfirmDialog } from "@dewiride/erp-ui/components/feedback/confirm-dialog";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import { ArchiveIcon, ArchiveRestoreIcon, PencilIcon, Trash2Icon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";
import { toast } from "sonner";

import { editClientPath } from "../../clients/components/client-paths";
import { clientsNavigation } from "../../nav";
import { changeClientStatus, deleteClient } from "../server/actions";

import { ClientActionButton, ClientActionRefusalMessage, settleClientAction } from "./client-action-controls";
import {
  alreadyDeleted,
  deletion,
  goneFromList,
  statusChange,
  type ClientActionRefusal,
} from "./client-action-text";

export interface ActionableClient {
  readonly id: string;
  readonly name: string;
  readonly status: ClientStatus | undefined;
  readonly version: string | undefined;
}

export function ClientActions({ client }: { client: ActionableClient }) {
  const { id, name, status, version } = client;

  return (
    <div className="flex flex-wrap items-start gap-2" data-testid="client-actions">
      <Button asChild variant="outline" size="sm">
        <Link href={editClientPath(id)} data-testid="client-edit">
          <PencilIcon data-icon="inline-start" aria-hidden />
          Edit details
        </Link>
      </Button>
      {status === undefined || version === undefined ? null : (
        <StatusAction id={id} name={name} status={status} version={version} />
      )}
      <DeleteAction id={id} name={name} status={status} />
    </div>
  );
}

function StatusAction({
  id,
  name,
  status,
  version,
}: {
  id: string;
  name: string;
  status: ClientStatus;
  version: string;
}) {
  const [pending, startChange] = useTransition();
  const [refusal, setRefusal] = useState<ClientActionRefusal>();
  const change = statusChange(status, name);

  const confirm = () => {
    setRefusal(undefined);
    startChange(async () => {
      const outcome = await settleClientAction(() => changeClientStatus(id, change.to, version));
      if (outcome.done) toast.success(change.done);
      else setRefusal(outcome);
    });
  };

  return (
    <div className="grid justify-items-start gap-1">
      <ConfirmDialog
        trigger={
          <ClientActionButton
            pending={pending}
            icon={change.to === "inactive" ? ArchiveIcon : ArchiveRestoreIcon}
            variant="outline"
            size="sm"
            data-testid="client-status-action"
          >
            {change.action}
          </ClientActionButton>
        }
        title={change.title}
        description={change.description}
        cancelLabel={change.cancel}
        confirmLabel={change.confirm}
        onConfirm={confirm}
      />
      {refusal === undefined ? null : (
        <ClientActionRefusalMessage refusal={refusal} testId="client-status-error" />
      )}
    </div>
  );
}

// A deleted client has no page any more, so the person goes back to the list, and the deleted client's address leaves the
// history rather than answering "not found" on Back. The refresh drops the pages the browser keeps for Back, which still name
// the client.
function DeleteAction({ id, name, status }: { id: string; name: string; status: ClientStatus | undefined }) {
  const router = useRouter();
  const [pending, startDeletion] = useTransition();
  const [refusal, setRefusal] = useState<ClientActionRefusal>();
  const question = deletion(name, status);

  const confirm = () => {
    setRefusal(undefined);
    startDeletion(async () => {
      const outcome = await settleClientAction(() => deleteClient(id));
      if (!outcome.done) {
        setRefusal(outcome);
        return;
      }
      if (outcome.alreadyDeleted) toast.info(goneFromList(name), { description: alreadyDeleted });
      else toast.success(question.done);
      router.replace(clientsNavigation.basePath);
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
            data-testid="client-delete-action"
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
        <ClientActionRefusalMessage refusal={refusal} testId="client-delete-error" />
      )}
    </div>
  );
}
