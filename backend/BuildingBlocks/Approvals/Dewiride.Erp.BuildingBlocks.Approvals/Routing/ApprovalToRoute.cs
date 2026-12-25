using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Routing;

// A request about to be submitted: SubjectId is the id of the record its kind approves, RequestedFor and SubmittedBy the Microsoft
// Entra object ids of the person it is for and of the person who submits it, or the system's id when a job does, WorkingDaysToDecide
// the working days the kind's setting gives each step, and SubmittedOn today in India.
public sealed record ApprovalToRoute(ApprovalKind Kind, Guid SubjectId, Guid RequestedFor, Guid SubmittedBy, int WorkingDaysToDecide, DateOnly SubmittedOn);
