import type { APIRequestContext } from "@playwright/test";

import {
  askForApproval,
  requestApi,
  untouchedApprovalKind,
  withdrawApproval,
} from "../../fixtures/records/approval-records";
import { retiredJob, runKeyPrefix, seedJobRun } from "../../fixtures/records/job-runs";
import { ownPersonRecordId } from "../../fixtures/records/person-records";
import { signIn, type SignedInPerson } from "../../fixtures/sign-in";
import { expect, test } from "../../fixtures/test";
import { centralTaxRatesKey } from "../../pages/compliance/statutory-parameters/parameter-set.page";
import { parameterSetPath } from "../../pages/compliance/statutory-parameters/parameter-sets.page";
import { personPath } from "../../pages/identity/users/person.page";
import { approvalRequestPath } from "../../pages/platform/approvals/approvals.page";
import { jobRunPath } from "../../pages/platform/jobs/runs.page";

const chunkPath = /\/_next\/static\/chunks\/[^"'\s<>\\]+\.js/g;

type WebRoute = {
  readonly path: string;
  readonly address?: (request: APIRequestContext, administrator: SignedInPerson) => Promise<string>;
  readonly ownMarkers: readonly string[];
  readonly foreignMarkers: readonly string[];
};

const departmentsMarker = "departments-add";

const designationsMarker = "designations-add";

const orgChartMarker = "org-chart-expand-all";

const organisationMarkers = [departmentsMarker, designationsMarker, orgChartMarker];

const jobRunsMarker = "No runs match these filters.";

const runActionsMarker = "job-run-rerun";

const emailsMarker = "No emails match these filters.";

const testEmailMarker = "email-send-test";

const referenceListsTabsMarker = "reference-lists-tabs";

const financialYearChooserMarker = "financial-year-chooser";

const exchangeRatesMarker = "No exchange rates match these filters.";

const exchangeRateImportMarker = "exchange-rates-template.csv";

const referencePickersMarker = "reference-pickers-form";

const referenceDataMarkers = [
  referenceListsTabsMarker,
  financialYearChooserMarker,
  exchangeRatesMarker,
  exchangeRateImportMarker,
  referencePickersMarker,
];

const parameterSetVersionsMarker = "parameter-set-versions";

const numberingMarker = "numbering-preview";

const gstRegistrationMarker = "gst-number-save";

const clientsImportMarker = "clients-sample.csv";

const approvalPagesMarker = "approval-page-link";

const approvalRequestsMarker = "No requests match these filters.";

const approvalKindsMarker = "approval-kind-save";

const approvalActionsMarker = "approval-decision-submit";

const approvalsMarkers = [
  approvalPagesMarker,
  approvalRequestsMarker,
  approvalKindsMarker,
  approvalActionsMarker,
];

const otherModuleMarkers = [
  "supplier-example-form",
  "motion-demo-preference",
  "upload-progress",
  "system-info-refresh",
  "audit-export",
  "No people match these filters.",
  ...organisationMarkers,
  jobRunsMarker,
  emailsMarker,
  parameterSetVersionsMarker,
  numberingMarker,
  gstRegistrationMarker,
  clientsImportMarker,
  ...approvalsMarkers,
];

const outsideApprovalsMarkers = otherModuleMarkers.filter((marker) => !approvalsMarkers.includes(marker));

function otherReferenceDataMarkers(...own: readonly string[]): string[] {
  return referenceDataMarkers.filter((marker) => !own.includes(marker));
}

const routes: readonly WebRoute[] = [
  {
    path: "/design/form-kit",
    ownMarkers: ["supplier-example-form"],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "motion-demo-preference",
      "overlay-hover-card",
      "upload-progress",
      "system-info-refresh",
      "No bills match these filters.",
      "animated-list-item",
      "audit-export",
      "No people match these filters.",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/design/data-table",
    ownMarkers: ["No bills match these filters."],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "supplier-example-form",
      "motion-demo-preference",
      "upload-progress",
      "system-info-refresh",
      "animated-list-item",
      "audit-export",
      "No people match these filters.",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/design/feedback",
    ownMarkers: ["animated-list-item", "Enter a reminder.", "Restore the requests"],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "supplier-example-form",
      "motion-demo-preference",
      "upload-progress",
      "system-info-refresh",
      "No bills match these filters.",
      "audit-export",
      "No people match these filters.",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/design/kitchen-sink",
    ownMarkers: ["motion-demo-preference"],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "supplier-example-form",
      "upload-progress",
      "system-info-refresh",
      "No bills match these filters.",
      "animated-list-item",
      "audit-export",
      "No people match these filters.",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/platform/system-info",
    ownMarkers: ["system-info-refresh"],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "upload-progress",
      "Delete this attachment?",
      "supplier-example-form",
      "animated-list-item",
      "audit-export",
      "No people match these filters.",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/platform/attachments",
    ownMarkers: ["upload-progress", "No files match these filters."],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "No bills match these filters.",
      "animated-list-item",
      "audit-export",
      "No people match these filters.",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/platform/audit",
    ownMarkers: ["audit-export"],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "upload-progress",
      "Delete this attachment?",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "No bills match these filters.",
      "animated-list-item",
      "No people match these filters.",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/platform/jobs",
    ownMarkers: [jobRunsMarker, runActionsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "upload-progress",
      "Delete this attachment?",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "No bills match these filters.",
      "animated-list-item",
      "audit-export",
      "No people match these filters.",
      ...organisationMarkers,
    ],
  },
  {
    path: "/platform/jobs/runs/[runId]",
    address: async (request) =>
      jobRunPath(
        await seedJobRun(request, {
          jobName: retiredJob,
          idempotencyKey: `${runKeyPrefix("bundles")}-failed`,
          status: "failed",
        }),
      ),
    ownMarkers: [runActionsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      jobRunsMarker,
      "audit-export",
      "No people match these filters.",
      "upload-progress",
      "Delete this attachment?",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "No bills match these filters.",
      "animated-list-item",
      ...organisationMarkers,
    ],
  },
  {
    path: "/platform/email",
    ownMarkers: [emailsMarker, testEmailMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...otherModuleMarkers.filter((marker) => marker !== emailsMarker),
    ],
  },
  {
    path: "/identity/users",
    ownMarkers: ["No people match these filters."],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "upload-progress",
      "Delete this attachment?",
      "No files match these filters.",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "No bills match these filters.",
      "animated-list-item",
      "audit-export",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/identity/users/[userId]",
    address: async (request, administrator) => personPath(await ownPersonRecordId(request, administrator)),
    ownMarkers: ["record-move", "assign-roles"],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      "audit-export",
      "No people match these filters.",
      "upload-progress",
      "Delete this attachment?",
      "No files match these filters.",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "No bills match these filters.",
      "animated-list-item",
      ...organisationMarkers,
      jobRunsMarker,
    ],
  },
  {
    path: "/identity/users/departments",
    ownMarkers: [departmentsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      designationsMarker,
      orgChartMarker,
      "record-move",
      "audit-export",
      "No people match these filters.",
      "upload-progress",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "animated-list-item",
      jobRunsMarker,
    ],
  },
  {
    path: "/identity/users/designations",
    ownMarkers: [designationsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      departmentsMarker,
      orgChartMarker,
      "record-move",
      "audit-export",
      "No people match these filters.",
      "upload-progress",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "animated-list-item",
      jobRunsMarker,
    ],
  },
  {
    path: "/identity/users/org-chart",
    ownMarkers: [orgChartMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      parameterSetVersionsMarker,
      emailsMarker,
      numberingMarker,
      ...approvalsMarkers,
      departmentsMarker,
      designationsMarker,
      "record-move",
      "audit-export",
      "No people match these filters.",
      "upload-progress",
      "system-info-refresh",
      "supplier-example-form",
      "motion-demo-preference",
      "animated-list-item",
      jobRunsMarker,
    ],
  },
  {
    path: "/platform/reference-data",
    ownMarkers: [referenceListsTabsMarker],
    foreignMarkers: [...otherReferenceDataMarkers(referenceListsTabsMarker), ...otherModuleMarkers],
  },
  {
    path: "/platform/reference-data/financial-years",
    ownMarkers: [financialYearChooserMarker, referenceListsTabsMarker],
    foreignMarkers: [
      ...otherReferenceDataMarkers(financialYearChooserMarker, referenceListsTabsMarker),
      ...otherModuleMarkers,
    ],
  },
  {
    path: "/platform/reference-data/exchange-rates",
    ownMarkers: [exchangeRatesMarker],
    foreignMarkers: [...otherReferenceDataMarkers(exchangeRatesMarker), ...otherModuleMarkers],
  },
  {
    path: "/platform/reference-data/exchange-rates/import",
    ownMarkers: [exchangeRateImportMarker],
    foreignMarkers: [...otherReferenceDataMarkers(exchangeRateImportMarker), ...otherModuleMarkers],
  },
  {
    path: "/design/reference-pickers",
    ownMarkers: [referencePickersMarker],
    foreignMarkers: [...otherReferenceDataMarkers(referencePickersMarker), ...otherModuleMarkers],
  },
  {
    path: "/platform/numbering",
    ownMarkers: [numberingMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...otherModuleMarkers.filter((marker) => marker !== numberingMarker),
    ],
  },
  {
    path: "/finance/core/gst-registration",
    ownMarkers: [gstRegistrationMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...otherModuleMarkers.filter((marker) => marker !== gstRegistrationMarker),
    ],
  },
  {
    path: "/clients/core/clients/import",
    ownMarkers: [clientsImportMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...otherModuleMarkers.filter((marker) => marker !== clientsImportMarker),
    ],
  },
  {
    path: "/platform/approvals",
    ownMarkers: [approvalPagesMarker, approvalRequestsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...outsideApprovalsMarkers,
      approvalKindsMarker,
      approvalActionsMarker,
    ],
  },
  {
    path: "/platform/approvals/kinds",
    ownMarkers: [approvalPagesMarker, approvalKindsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...outsideApprovalsMarkers,
      approvalRequestsMarker,
      approvalActionsMarker,
    ],
  },
  {
    path: "/platform/approvals/requests/[requestId]",
    address: async (request) => {
      const id = await askForApproval(request, untouchedApprovalKind);
      await withdrawApproval(requestApi(request), id);
      return approvalRequestPath(id);
    },
    ownMarkers: [approvalActionsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...outsideApprovalsMarkers,
      approvalPagesMarker,
      approvalRequestsMarker,
      approvalKindsMarker,
    ],
  },
  // The list of sets ships no client code of its own, only the shared searched list's, so only what it must leave out is
  // looked for.
  {
    path: "/compliance/statutory-parameters/parameter-sets",
    ownMarkers: [],
    foreignMarkers: [...referenceDataMarkers, ...otherModuleMarkers],
  },
  {
    path: "/compliance/statutory-parameters/parameter-sets/[setKey]",
    address: () => Promise.resolve(parameterSetPath(centralTaxRatesKey)),
    ownMarkers: [parameterSetVersionsMarker],
    foreignMarkers: [
      ...referenceDataMarkers,
      ...otherModuleMarkers.filter((marker) => marker !== parameterSetVersionsMarker),
    ],
  },
];

// The scripts are read from the page's own HTML, never from the responses a browser loads, because a browser also prefetches
// the chunks of pages its links lead to.
async function scriptsOf(request: APIRequestContext, path: string): Promise<string> {
  const page = await request.get(path);
  expect(page.status(), `${path} status`).toBe(200);
  const chunks = [...new Set((await page.text()).match(chunkPath) ?? [])];
  expect(chunks.length, `scripts referenced by ${path}`).toBeGreaterThan(0);
  const bodies = await Promise.all(
    chunks.map(async (chunk) => {
      const script = await request.get(chunk);
      expect(script.status(), `${chunk} status`).toBe(200);
      return script.text();
    }),
  );
  return bodies.join("\n");
}

test.describe("web bundles", () => {
  for (const { path, address, ownMarkers, foreignMarkers } of routes) {
    test(`${path} ships its own client components and no other module's`, async ({ request }) => {
      const { person } = await signIn(request, "administrator");
      const scripts = await scriptsOf(request, address === undefined ? path : await address(request, person));

      for (const marker of ownMarkers) expect(scripts, `${path} carries ${marker}`).toContain(`"${marker}"`);
      for (const marker of foreignMarkers) {
        expect(scripts, `${path} leaves out ${marker}`).not.toContain(`"${marker}"`);
      }
    });
  }
});
