using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.Modules.Clients.Core.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261226191707_AddClientTaxDeduction : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte>(
            name: "TaxDeduction",
            schema: "clients_core",
            table: "Clients",
            type: "tinyint",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TaxDeduction",
            schema: "clients_core",
            table: "Clients");
    }
}
