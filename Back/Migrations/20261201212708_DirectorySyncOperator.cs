using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Back.Migrations;

/// <inheritdoc />
public partial class _20261201212708_DirectorySyncOperator : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            schema: "role",
            table: "roles",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000009"), "Обновление пользователей и групп из Active Directory", "DirectorySyncOperator", null, new Guid("00000000-0000-0000-0000-000000000000") });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "role",
            table: "roles",
            keyColumn: "id",
            keyValue: new Guid("00000000-0000-4000-8000-000000000009"));
    }
}
