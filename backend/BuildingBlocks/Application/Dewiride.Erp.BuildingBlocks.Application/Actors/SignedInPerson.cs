namespace Dewiride.Erp.BuildingBlocks.Application.Actors;

public sealed record SignedInPerson(Guid ObjectId, string Name, string UserName, bool IsAdministrator);
