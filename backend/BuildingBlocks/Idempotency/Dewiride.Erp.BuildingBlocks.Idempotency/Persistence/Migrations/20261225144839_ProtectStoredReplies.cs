using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dewiride.Erp.BuildingBlocks.Idempotency.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225144839_ProtectStoredReplies : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Every row holds what was written under the other form of the column; a reply is kept for a day at most.
        migrationBuilder.Sql("EXEC(N'DELETE FROM [platform_idempotency].[IdempotencyKeys];')");

        migrationBuilder.AlterColumn<byte[]>(
            name: "Fingerprint",
            schema: "platform_idempotency",
            table: "IdempotencyKeys",
            type: "varbinary(94)",
            maxLength: 94,
            nullable: false,
            oldClrType: typeof(byte[]),
            oldType: "binary(32)",
            oldFixedLength: true,
            oldMaxLength: 32);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Every row holds what was written under the other form of the column; a reply is kept for a day at most.
        migrationBuilder.Sql("EXEC(N'DELETE FROM [platform_idempotency].[IdempotencyKeys];')");

        migrationBuilder.AlterColumn<byte[]>(
            name: "Fingerprint",
            schema: "platform_idempotency",
            table: "IdempotencyKeys",
            type: "binary(32)",
            fixedLength: true,
            maxLength: 32,
            nullable: false,
            oldClrType: typeof(byte[]),
            oldType: "varbinary(94)",
            oldMaxLength: 94);
    }
}
