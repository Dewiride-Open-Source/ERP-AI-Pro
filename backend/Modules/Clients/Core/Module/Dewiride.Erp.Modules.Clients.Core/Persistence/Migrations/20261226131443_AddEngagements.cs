using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.Modules.Clients.Core.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261226131443_AddEngagements : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Engagements",
            schema: "clients_core",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ClientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                Billing = table.Column<byte>(type: "tinyint", nullable: false),
                Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                OrderNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                OrderDate = table.Column<DateOnly>(type: "date", nullable: true),
                ResponsibleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ReminderDays = table.Column<int>(type: "int", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                Amount_Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                Amount_Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Engagements", x => x.Id);
                table.ForeignKey(
                    name: "FK_Engagements_Clients_ClientId",
                    column: x => x.ClientId,
                    principalSchema: "clients_core",
                    principalTable: "Clients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "EngagementMilestones",
            schema: "clients_core",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EngagementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ExpectedOn = table.Column<DateOnly>(type: "date", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Amount_Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                Amount_Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EngagementMilestones", x => x.Id);
                table.ForeignKey(
                    name: "FK_EngagementMilestones_Engagements_EngagementId",
                    column: x => x.EngagementId,
                    principalSchema: "clients_core",
                    principalTable: "Engagements",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "EngagementRates",
            schema: "clients_core",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EngagementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DesignationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Unit = table.Column<byte>(type: "tinyint", nullable: false),
                EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Amount_Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                Amount_Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EngagementRates", x => x.Id);
                table.ForeignKey(
                    name: "FK_EngagementRates_Engagements_EngagementId",
                    column: x => x.EngagementId,
                    principalSchema: "clients_core",
                    principalTable: "Engagements",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EngagementMilestones_EngagementId",
            schema: "clients_core",
            table: "EngagementMilestones",
            column: "EngagementId");

        migrationBuilder.CreateIndex(
            name: "IX_EngagementRates_EngagementId_DesignationId_EffectiveFrom",
            schema: "clients_core",
            table: "EngagementRates",
            columns: new[] { "EngagementId", "DesignationId", "EffectiveFrom" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Engagements_ClientId",
            schema: "clients_core",
            table: "Engagements",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_Engagements_EndsOn",
            schema: "clients_core",
            table: "Engagements",
            column: "EndsOn",
            filter: "[EndsOn] IS NOT NULL AND [ReminderDays] IS NOT NULL AND [IsDeleted] = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EngagementMilestones",
            schema: "clients_core");

        migrationBuilder.DropTable(
            name: "EngagementRates",
            schema: "clients_core");

        migrationBuilder.DropTable(
            name: "Engagements",
            schema: "clients_core");
    }
}
