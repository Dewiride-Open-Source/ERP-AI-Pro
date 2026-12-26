using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.Modules.Clients.Core.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261226093253_AddContacts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Contacts",
            schema: "clients_core",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ClientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                JobTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                ContactFor = table.Column<string>(type: "json", nullable: false),
                WorkEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                PhoneNumber = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: true),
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
                table.PrimaryKey("PK_Contacts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Contacts_Clients_ClientId",
                    column: x => x.ClientId,
                    principalSchema: "clients_core",
                    principalTable: "Clients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Contacts_ClientId_Name",
            schema: "clients_core",
            table: "Contacts",
            columns: new[] { "ClientId", "Name" });

        migrationBuilder.CreateIndex(
            name: "IX_Contacts_ClientId_WorkEmail",
            schema: "clients_core",
            table: "Contacts",
            columns: new[] { "ClientId", "WorkEmail" },
            unique: true,
            filter: "[WorkEmail] IS NOT NULL AND [IsDeleted] = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Contacts",
            schema: "clients_core");
    }
}
