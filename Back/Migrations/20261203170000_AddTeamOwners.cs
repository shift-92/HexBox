using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Back.Migrations;

/// <inheritdoc />
public partial class AddTeamOwners : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "owners",
            schema: "team",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                team_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_owners", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_team_owners_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_team_owners_teams",
                    column: x => x.team_id,
                    principalSchema: "team",
                    principalTable: "teams",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_owners")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "team")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateIndex(
            name: "owners_team_id_user_id",
            schema: "team",
            table: "owners",
            columns: new[] { "team_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "owners_sequence_id",
            schema: "team",
            table: "owners",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_owners_user_id",
            schema: "team",
            table: "owners",
            column: "user_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "owners",
            schema: "team")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_owners")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "team")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");
    }
}
