"use client";

import { useFieldArray, useFormContext } from "react-hook-form";

import {
  emptyMilestone,
  maxAmountRows,
  type AmountStyle,
  type EngagementValues,
} from "../forms/engagement.schema";

import { AmountRow, AmountRows } from "./amount-rows";
import { AmountBox, DateBox, TextBox, type FieldIdOf } from "./engagement-boxes";

const addButtonId = "engagement-milestone-add";

export function MilestoneRows({ style, fieldId }: { style: AmountStyle; fieldId: FieldIdOf }) {
  const { control } = useFormContext<EngagementValues>();
  const { fields, append, remove } = useFieldArray({ control, name: "milestones" });

  return (
    <AmountRows
      add="Add a milestone"
      full={`A contract has at most ${maxAmountRows} milestones.`}
      addButtonId={addButtonId}
      count={fields.length}
      onAdd={() => append(emptyMilestone(), { focusName: `milestones.${fields.length}.name` })}
      testId="engagement-milestones"
    >
      {fields.map((row, index) => (
        <AmountRow
          key={row.id}
          title={`Milestone ${index + 1}`}
          removable={fields.length > 1}
          onRemove={() => remove(index)}
          addButtonId={addButtonId}
          testId="engagement-milestone"
        >
          <div className="grid min-w-0 gap-4 sm:grid-cols-2 xl:grid-cols-[minmax(0,2fr)_repeat(2,minmax(0,1fr))]">
            <div className="min-w-0 sm:col-span-2 xl:col-span-1">
              <TextBox name={`milestones.${index}.name`} label="Milestone" required fieldId={fieldId} />
            </div>
            <AmountBox name={`milestones.${index}.amount`} label="Amount" style={style} fieldId={fieldId} />
            <DateBox name={`milestones.${index}.expectedOn`} label="Expected on" required fieldId={fieldId} />
          </div>
        </AmountRow>
      ))}
    </AmountRows>
  );
}
