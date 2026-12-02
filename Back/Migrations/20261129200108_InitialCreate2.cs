using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Back.Migrations;

/// <inheritdoc />
public partial class _20261129200108_InitialCreate2 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "description",
            schema: "system",
            table: "field_settings",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "nvarchar(4000)",
            oldMaxLength: 4000);

        migrationBuilder.AddColumn<int>(
            name: "order",
            schema: "system",
            table: "field_settings",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "title",
            schema: "system",
            table: "field_settings",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "visible",
            schema: "system",
            table: "field_settings",
            type: "bit",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "width",
            schema: "system",
            table: "field_settings",
            type: "int",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "order",
            schema: "system",
            table: "field_settings");

        migrationBuilder.DropColumn(
            name: "title",
            schema: "system",
            table: "field_settings");

        migrationBuilder.DropColumn(
            name: "visible",
            schema: "system",
            table: "field_settings");

        migrationBuilder.DropColumn(
            name: "width",
            schema: "system",
            table: "field_settings");

        migrationBuilder.AlterColumn<string>(
            name: "description",
            schema: "system",
            table: "field_settings",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "nvarchar(4000)",
            oldMaxLength: 4000,
            oldNullable: true);
    }
}
