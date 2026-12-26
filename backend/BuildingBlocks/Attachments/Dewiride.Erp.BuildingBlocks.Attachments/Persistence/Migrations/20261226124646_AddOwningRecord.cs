using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.BuildingBlocks.Attachments.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261226124646_AddOwningRecord : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "RecordId",
            schema: "files",
            table: "Attachments",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RecordType",
            schema: "files",
            table: "Attachments",
            type: "varchar(64)",
            unicode: false,
            maxLength: 64,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Attachments_RecordId_CreatedAt",
            schema: "files",
            table: "Attachments",
            columns: new[] { "RecordId", "CreatedAt" },
            filter: "[RecordId] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Attachments_RecordId_CreatedAt",
            schema: "files",
            table: "Attachments");

        migrationBuilder.DropColumn(
            name: "RecordId",
            schema: "files",
            table: "Attachments");

        migrationBuilder.DropColumn(
            name: "RecordType",
            schema: "files",
            table: "Attachments");
    }
}
