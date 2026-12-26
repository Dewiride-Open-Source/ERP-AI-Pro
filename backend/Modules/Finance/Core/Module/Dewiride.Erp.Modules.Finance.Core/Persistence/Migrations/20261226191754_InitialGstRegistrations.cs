using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.Modules.Finance.Core.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261226191754_InitialGstRegistrations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "finance_core");

        migrationBuilder.CreateTable(
            name: "GstRegistrations",
            schema: "finance_core",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Gstin = table.Column<string>(type: "char(15)", unicode: false, fixedLength: true, maxLength: 15, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GstRegistrations", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LettersOfUndertaking",
            schema: "finance_core",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FinancialYear = table.Column<string>(type: "char(7)", unicode: false, fixedLength: true, maxLength: 7, nullable: false),
                Number = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LettersOfUndertaking", x => x.Id);
                table.ForeignKey(
                    name: "FK_LettersOfUndertaking_GstRegistrations_RegistrationId",
                    column: x => x.RegistrationId,
                    principalSchema: "finance_core",
                    principalTable: "GstRegistrations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LettersOfUndertaking_RegistrationId_FinancialYear",
            schema: "finance_core",
            table: "LettersOfUndertaking",
            columns: new[] { "RegistrationId", "FinancialYear" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LettersOfUndertaking",
            schema: "finance_core");

        migrationBuilder.DropTable(
            name: "GstRegistrations",
            schema: "finance_core");
    }
}
