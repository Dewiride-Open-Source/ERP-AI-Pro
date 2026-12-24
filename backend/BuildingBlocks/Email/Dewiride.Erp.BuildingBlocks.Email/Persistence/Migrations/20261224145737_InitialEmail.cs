using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.BuildingBlocks.Email.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224145737_InitialEmail : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "platform_email");

        migrationBuilder.CreateTable(
            name: "EmailMessages",
            schema: "platform_email",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Kind = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: false),
                Key = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Html = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Attachments = table.Column<string>(type: "json", nullable: false),
                QueuedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Recipients = table.Column<string>(type: "json", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmailMessages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmailMessages_Kind_Key",
            schema: "platform_email",
            table: "EmailMessages",
            columns: new[] { "Kind", "Key" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_EmailMessages_QueuedAt_Id",
            schema: "platform_email",
            table: "EmailMessages",
            columns: new[] { "QueuedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_EmailMessages_Unsent",
            schema: "platform_email",
            table: "EmailMessages",
            columns: new[] { "QueuedAt", "Id" },
            filter: "[SentAt] IS NULL")
            .Annotation("SqlServer:Include", new[] { "RunId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmailMessages",
            schema: "platform_email");
    }
}
