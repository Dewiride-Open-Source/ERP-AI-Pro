"use client";

import type { ClientStatus } from "@dewiride/erp-api-client";
import { ConfirmDialog } from "@dewiride/erp-ui/components/feedback/confirm-dialog";
import { Button } from "@dewiride/erp-ui/components/ui/button";
import { Spinner } from "@dewiride/erp-ui/components/ui/spinner";
import { useHydrated } from "@dewiride/erp-ui/lib/use-hydrated";
import { cn } from "@dewiride/erp-ui/lib/utils";
import { ArchiveIcon, ArchiveRestoreIcon, PencilIcon, Trash2Icon, type LucideIcon } from "lucide-react";
import Link from "next/link";
import { unstable_isUnrecognizedActionError, unstable_rethrow, useRouter } from "next/navigation";
import { useState, useTransition, type ComponentProps } from "react";
import { toast } from "sonner";

import { rejectedActionState } from "@/shared/forms/client/rejected-action";

import { clientsNavigation } from "../../nav";
import { changeClientStatus, deleteClient } from "../server/actions";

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
        <Link href={`${clientsNavigation.basePath}/${id}/edit`} data-testid="client-edit">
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
      const outcome = await settle(() => changeClientStatus(id, change.to, version));
      if (outcome.done) toast.success(change.done);
      else setRefusal(outcome);
    });
  };

  return (
    <div className="grid justify-items-start gap-1">
      <ConfirmDialog
        trigger={
          <ActionButton
            pending={pending}
            icon={change.to === "inactive" ? ArchiveIcon : ArchiveRestoreIcon}
            data-testid="client-status-action"
          >
            {change.action}
          </ActionButton>
        }
        title={change.title}
        description={change.description}
        cancelLabel={change.cancel}
        confirmLabel={change.confirm}
        onConfirm={confirm}
      />
      {refusal === undefined ? null : <Refusal refusal={refusal} testId="client-status-error" />}
    </div>
  );
}

// A deleted client has no page any more, so the person goes back to the list, and the deleted client's address leaves the
// history rather than answering "not found" on Back.
function DeleteAction({ id, name, status }: { id: string; name: string; status: ClientStatus | undefined }) {
  const router = useRouter();
  const [pending, startDeletion] = useTransition();
  const [refusal, setRefusal] = useState<ClientActionRefusal>();
  const question = deletion(name, status);

  const confirm = () => {
    setRefusal(undefined);
    startDeletion(async () => {
      const outcome = await settle(() => deleteClient(id));
      if (!outcome.done) {
        setRefusal(outcome);
        return;
      }
      if (outcome.alreadyDeleted) toast.info(goneFromList(name), { description: alreadyDeleted });
      else toast.success(question.done);
      router.replace(clientsNavigation.basePath);
    });
  };

  return (
    <div className="grid justify-items-start gap-1">
      <ConfirmDialog
        trigger={
          <ActionButton pending={pending} icon={Trash2Icon} data-testid="client-delete-action">
            Delete
          </ActionButton>
        }
        title={question.title}
        description={question.description}
        cancelLabel={question.cancel}
        confirmLabel={question.confirm}
        tone="destructive"
        onConfirm={confirm}
      />
      {refusal === undefined ? null : <Refusal refusal={refusal} testId="client-delete-error" />}
    </div>
  );
}

// The button opens a dialog, so it stays disabled until the page is interactive, when the dialog can open; while the action
// it confirmed runs, it keeps focus and refuses a second one.
function ActionButton({
  pending,
  icon: Icon,
  className,
  onClick,
  children,
  ...props
}: Omit<ComponentProps<typeof Button>, "type" | "disabled" | "variant" | "size"> & {
  pending: boolean;
  icon: LucideIcon;
}) {
  const hydrated = useHydrated();

  return (
    <Button
      {...props}
      type="button"
      variant="outline"
      size="sm"
      disabled={!hydrated}
      aria-disabled={pending || undefined}
      aria-busy={pending || undefined}
      data-hydrating={hydrated ? undefined : ""}
      className={cn("aria-disabled:opacity-50", className)}
      onClick={(event) => {
        if (pending) {
          event.preventDefault();
          return;
        }
        onClick?.(event);
      }}
    >
      {pending ? (
        <Spinner data-icon="inline-start" aria-hidden="true" />
      ) : (
        <Icon data-icon="inline-start" aria-hidden />
      )}
      {children}
    </Button>
  );
}

// The confirmation has closed by the time the API answers, so a refusal is shown beside the button that asked for the action,
// and announced as it appears.
function Refusal({ refusal, testId }: { refusal: ClientActionRefusal; testId: string }) {
  return (
    <p role="alert" className="text-sm text-destructive" data-testid={testId}>
      {refusal.message}
      {refusal.reference === undefined ? null : (
        <>
          {" "}
          Reference: <span className="font-mono break-all">{refusal.reference}</span>
        </>
      )}
    </p>
  );
}

async function settle<TOutcome>(action: () => Promise<TOutcome>): Promise<TOutcome | ClientActionRefusal> {
  try {
    return await action();
  } catch (error) {
    unstable_rethrow(error);
    const failed = rejectedActionState(error, unstable_isUnrecognizedActionError);
    return { done: false, message: failed.message, reference: failed.reference };
  }
}
