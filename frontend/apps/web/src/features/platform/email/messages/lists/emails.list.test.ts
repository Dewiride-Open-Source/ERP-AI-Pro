import assert from "node:assert/strict";
import { test } from "node:test";

import { listApiParameters } from "@/shared/lists/list-api";
import { readListQuery } from "@/shared/lists/list-query";

import { emailsList, emailSubjectMaxLength } from "./emails.list.ts";

test("emailsList_EveryFilter_MapsOntoTheApiListFields", () => {
  const { query, canonical } = readListQuery(
    {
      search: "asha.rao@example.com",
      sent: ["true", "false"],
      createdFrom: "2026-12-01",
      createdTo: "2026-12-24",
      sort: "sentAt:asc",
      size: "20",
      page: "2",
    },
    emailsList,
  );

  assert.equal(canonical, true);
  assert.deepEqual(listApiParameters(query, emailsList), {
    page: 2,
    pageSize: 20,
    sort: "sentAt:asc",
    filter:
      "text:contains:asha.rao%40example.com;sent:in:true|false;" +
      "queuedAt:gte:2026-11-30T18%3A30%3A00.000Z;queuedAt:lt:2026-12-24T18%3A30%3A00.000Z",
  });
});

test("emailsList_NoParameters_ListsTheNewestEmailsTenAPage", () => {
  const { query, canonical } = readListQuery({}, emailsList);

  assert.equal(canonical, true);
  assert.deepEqual(listApiParameters(query, emailsList), {
    page: 1,
    pageSize: 10,
    sort: "queuedAt:desc",
    filter: undefined,
  });
});

test("emailsList_SentOrNotSentAlone_FiltersByThatChoice", () => {
  for (const sent of ["true", "false"]) {
    const { query, canonical } = readListQuery({ sent }, emailsList);

    assert.equal(canonical, true, sent);
    assert.equal(listApiParameters(query, emailsList).filter, `sent:in:${sent}`, sent);
  }
});

test("emailsList_ASentChoiceTheListDoesNotOffer_IsLeftOutOfTheAddress", () => {
  const { query, canonical } = readListQuery({ sent: ["maybe", "false"] }, emailsList);

  assert.equal(canonical, false);
  assert.deepEqual(query.filters, { sent: ["false"] });
});

test("emailsList_ASearchLongerThanAnySubject_IsLeftOutOfTheAddress", () => {
  const longest = "s".repeat(emailSubjectMaxLength);

  assert.equal(readListQuery({ search: longest }, emailsList).canonical, true);
  assert.deepEqual(readListQuery({ search: `${longest}s` }, emailsList).query.filters, {});
});

test("emailsList_ASortTheApiDoesNotOffer_FallsBackToTheNewestFirst", () => {
  const { query, canonical } = readListQuery({ sort: "subject:asc" }, emailsList);

  assert.equal(canonical, false);
  assert.deepEqual(query.sort, { field: "queuedAt", direction: "desc" });
});

test("emailsList_HiddenColumns_KeepTheSubjectTheRecipientsAndTheState", () => {
  const { query } = readListQuery({ hide: "subject,recipients,state,queuedAt,sentAt" }, emailsList);

  assert.deepEqual(query.hiddenColumns, ["queuedAt", "sentAt"]);
});
