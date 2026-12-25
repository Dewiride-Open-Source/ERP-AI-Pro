using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.Modules.Clients.Core.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225071321_InitialClients : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "clients_core");

        migrationBuilder.CreateTable(
            name: "Clients",
            schema: "clients_core",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Kind = table.Column<byte>(type: "tinyint", nullable: false),
                Gstin = table.Column<string>(type: "char(15)", unicode: false, fixedLength: true, maxLength: 15, nullable: true),
                LegalName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                TradeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                AddressLine1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                AddressLine2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                StateCode = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: true),
                PostalCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: true),
                CountryCode = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                InvoiceEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                PhoneNumber = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: true),
                Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                PaymentDays = table.Column<int>(type: "int", nullable: false),
                Tan = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: true),
                Status = table.Column<byte>(type: "tinyint", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clients", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_Gstin",
            schema: "clients_core",
            table: "Clients",
            column: "Gstin",
            unique: true,
            filter: "[Gstin] IS NOT NULL AND [IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Clients_LegalName",
            schema: "clients_core",
            table: "Clients",
            column: "LegalName");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Clients",
            schema: "clients_core");
    }
}
