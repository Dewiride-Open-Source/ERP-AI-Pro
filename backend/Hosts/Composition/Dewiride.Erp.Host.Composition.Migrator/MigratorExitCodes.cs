namespace Dewiride.Erp.Host.Composition.Migrator;

public static class MigratorExitCodes
{
    public const int Succeeded = 0;

    public const int Failed = 1;

    public const int InvalidConfiguration = 2;

    public const int MigrationsPending = 3;

    public const int DatabaseAhead = 4;

    public const int Usage = 64;
}
