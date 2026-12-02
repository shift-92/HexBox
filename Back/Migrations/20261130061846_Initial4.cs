using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Back.Migrations;

/// <inheritdoc />
public partial class _20261130061846_Initial4 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "catalog_creations",
            schema: "system");

        migrationBuilder.CreateTable(
            name: "catalog_commands",
            schema: "system",
            columns: table => new
            {
                action_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                row_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                object_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                operation = table.Column<byte>(type: "tinyint", nullable: false),
                request_hash = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_catalog_commands", x => x.action_id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "catalog_commands",
            schema: "system");

        migrationBuilder.CreateTable(
            name: "catalog_creations",
            schema: "system",
            columns: table => new
            {
                action_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                object_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                request_hash = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                row_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_catalog_creations", x => x.action_id);
            });
    }
}
