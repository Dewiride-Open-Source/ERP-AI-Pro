namespace Dewiride.Erp.Modules.Identity.Users.Contracts;

// The change keys another module names when one of its records points at a person or a designation, so its history shows their name.
public static class UsersRecordTypes
{
    public const string People = "identity.users.people";

    public const string Designations = "identity.users.designations";
}
