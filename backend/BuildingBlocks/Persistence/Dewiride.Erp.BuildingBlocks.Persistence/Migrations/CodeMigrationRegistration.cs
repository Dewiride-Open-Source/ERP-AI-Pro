using System.Text.RegularExpressions;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Migrations;

public sealed partial record CodeMigrationRegistration
{
    // The size of MigrationId in EF Core's history table.
    public const int IdMaxLength = 150;

    public CodeMigrationRegistration(Type migrationType, string id, string schema)
    {
        ArgumentNullException.ThrowIfNull(migrationType);
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        if (id.Length > IdMaxLength || !IdPattern().IsMatch(id))
        {
            throw new ArgumentException($"The code migration id '{id}' must be a UTC timestamp and a name, as in 20261226093000_TidyNames, of at most {IdMaxLength} characters.", nameof(id));
        }

        MigrationType = migrationType;
        Id = id;
        Schema = schema;
    }

    public Type MigrationType { get; }

    public string Id { get; }

    public string Schema { get; }

    [GeneratedRegex(@"^[0-9]{14}_[A-Za-z][A-Za-z0-9]*\z")]
    private static partial Regex IdPattern();
}
