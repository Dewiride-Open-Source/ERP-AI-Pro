import { NotebookPenIcon } from "lucide-react";

export const notesNavigation = {
  id: "samples-notebook-notes",
  title: "Notes",
  description: "Read the notes of everyone.",
  basePath: "/samples/notebook/notes",
  featureFlag: "Erp.Modules.Samples.Notebook",
  permission: "samples.notebook.notes.read",
  area: { id: "samples", title: "Samples" },
  icon: NotebookPenIcon,
} as const;
