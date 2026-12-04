using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Back.Migrations;

/// <inheritdoc />
public partial class _20261203152651_UpdLogs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "dependencies",
            schema: "it_system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                parent_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                child_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_dependencies", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.CheckConstraint("CK_dependencies_different_systems", "[parent_id] <> [child_id]");
                table.ForeignKey(
                    name: "FK_dependencies_child",
                    column: x => x.child_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_dependencies_parent",
                    column: x => x.parent_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_dependencies")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.UpdateData(
            schema: "system",
            table: "defaults",
            keyColumn: "key",
            keyValue: "GROUP_DN",
            column: "value",
            value: "[\"\"]");

        migrationBuilder.UpdateData(
            schema: "system",
            table: "defaults",
            keyColumn: "key",
            keyValue: "USER_DN",
            column: "value",
            value: "[\"\"]");

        migrationBuilder.CreateIndex(
            name: "dependencies_parent_id_child_id",
            schema: "it_system",
            table: "dependencies",
            columns: new[] { "parent_id", "child_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "dependencies_sequence_id",
            schema: "it_system",
            table: "dependencies",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_dependencies_child_id",
            schema: "it_system",
            table: "dependencies",
            column: "child_id");

        migrationBuilder.Sql("""
            EXEC(N'CREATE TRIGGER [it_system].[TR_dependencies_prevent_cycles] ON [it_system].[dependencies]
            AFTER INSERT, UPDATE AS
            BEGIN
                SET NOCOUNT ON;
                IF NOT (UPDATE(parent_id) OR UPDATE(child_id)) RETURN;

                DECLARE @reachable TABLE (
                    origin uniqueidentifier NOT NULL,
                    node uniqueidentifier NOT NULL,
                    depth int NOT NULL,
                    PRIMARY KEY (origin, node)
                );
                DECLARE @depth int = 0;
                INSERT INTO @reachable SELECT parent_id, child_id, 0 FROM inserted;
                WHILE @@ROWCOUNT > 0
                BEGIN
                    IF EXISTS (SELECT 1 FROM @reachable WHERE origin = node)
                        THROW 51001, N''Эта зависимость создаёт цикл.'', 1;

                    SET @depth += 1;
                    -- Блокируем и пустые диапазоны: встречная запись должна дождаться конца транзакции.
                    INSERT INTO @reachable (origin, node, depth)
                    SELECT DISTINCT r.origin, d.child_id, @depth
                    FROM @reachable AS r
                    JOIN [it_system].[dependencies] AS d WITH (UPDLOCK, HOLDLOCK) ON d.parent_id = r.node
                    WHERE r.depth = @depth - 1
                      AND NOT EXISTS (SELECT 1 FROM @reachable AS seen WHERE seen.origin = r.origin AND seen.node = d.child_id);
                END
            END');
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "dependencies",
            schema: "it_system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_dependencies")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.UpdateData(
            schema: "system",
            table: "defaults",
            keyColumn: "key",
            keyValue: "GROUP_DN",
            column: "value",
            value: "[\"DC=DOMAIN,DC=RU\"]");

        migrationBuilder.UpdateData(
            schema: "system",
            table: "defaults",
            keyColumn: "key",
            keyValue: "USER_DN",
            column: "value",
            value: "[\"DC=DOMAIN,DC=RU\"]");
    }
}
