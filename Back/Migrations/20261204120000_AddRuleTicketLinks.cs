using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Back.Migrations;

public partial class AddRuleTicketLinks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "rule_links",
            schema: "ticket",
            columns: table => new
            {
                rule_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                rule_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ticket_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                created = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_rule_links", x => new { x.rule_type, x.rule_id, x.ticket_id });
                table.ForeignKey("FK_rule_links_tickets_ticket_id", x => x.ticket_id, principalSchema: "ticket",
                    principalTable: "tickets", principalColumn: "id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("IX_rule_links_ticket_id", schema: "ticket", table: "rule_links", column: "ticket_id");

        migrationBuilder.Sql("""
            -- Materialize just the network rows so the two snapshots are parsed once per ticket.
            SELECT t.id AS ticket_id, snapshot.is_final, row_data.rule_type,
                   TRY_CONVERT(uniqueidentifier, row_data.rule_id) AS rule_id, row_data.deleted, row_data.props
            INTO #rule_snapshots
            FROM ticket.tickets t
            CROSS APPLY (VALUES (0, t.original_json), (1, t.current_json)) snapshot(is_final, body)
            CROSS APPLY OPENJSON(CASE WHEN ISJSON(snapshot.body) = 1 THEN snapshot.body END)
                WITH (rule_type nvarchar(50) '$.key.type', rule_id nvarchar(50) '$.key.id',
                      deleted bit '$.isDeleted', props nvarchar(max) '$.properties' AS JSON) row_data
            WHERE t.status = 5 AND t.main_object_type = 'ItSystem'
              AND ISJSON(t.original_json) = 1 AND ISJSON(t.current_json) = 1
              AND LEFT(LTRIM(t.original_json), 1) = '[' AND LEFT(LTRIM(t.current_json), 1) = '['
              AND (row_data.rule_type IN ('RuleServerNet','RuleExternalNet','RuleUserNetAccess','RuleExternalIp')
                OR (row_data.rule_type = 'ItSystem' AND TRY_CONVERT(uniqueidentifier, row_data.rule_id) = t.main_object_key));
            CREATE INDEX IX_rule_snapshots ON #rule_snapshots(ticket_id, rule_type, rule_id, is_final);

            WITH changes AS (
                SELECT f.ticket_id, f.rule_type, f.rule_id, f.deleted,
                       CASE WHEN o.rule_id IS NULL THEN 1 ELSE 0 END AS created,
                       TRY_CONVERT(uniqueidentifier, JSON_VALUE(o.props, '$.RuleId')) AS old_parent,
                       TRY_CONVERT(uniqueidentifier, JSON_VALUE(f.props, '$.RuleId')) AS new_parent
                FROM #rule_snapshots f
                LEFT JOIN #rule_snapshots o ON o.ticket_id = f.ticket_id AND o.is_final = 0
                    AND o.rule_type = f.rule_type AND o.rule_id = f.rule_id
                WHERE f.is_final = 1 AND f.rule_type <> 'ItSystem' AND f.rule_id IS NOT NULL AND f.props IS NOT NULL
                  AND EXISTS (SELECT 1 FROM #rule_snapshots root WHERE root.ticket_id = f.ticket_id AND root.rule_type = 'ItSystem'
                      AND root.deleted = 0 AND root.props IS NOT NULL GROUP BY root.ticket_id HAVING COUNT(DISTINCT root.is_final) = 2)
                  AND ((o.rule_id IS NULL AND f.deleted = 0) OR (o.deleted = 0 AND
                       (f.deleted = 1 OR EXISTS (
                           SELECT 1 FROM OPENJSON(o.props) a JOIN OPENJSON(f.props) b ON a.[key] = b.[key]
                           WHERE CASE
                               WHEN a.type = 0 OR b.type = 0 THEN IIF(a.type = b.type, 0, 1)
                               WHEN a.[key] LIKE '%Id' AND TRY_CONVERT(uniqueidentifier, a.value) = TRY_CONVERT(uniqueidentifier, b.value) THEN 0
                               WHEN a.[key] IN ('StartPort','EndPort','Port') AND TRY_CONVERT(int, a.value) = TRY_CONVERT(int, b.value) THEN 0
                               WHEN a.[key] = 'PortType' AND
                                   CASE UPPER(a.value) WHEN 'TCP' THEN '0' WHEN 'UDP' THEN '1' WHEN 'ICMP' THEN '2' ELSE a.value END =
                                   CASE UPPER(b.value) WHEN 'TCP' THEN '0' WHEN 'UDP' THEN '1' WHEN 'ICMP' THEN '2' ELSE b.value END THEN 0
                               WHEN a.type = b.type AND DATALENGTH(a.value) = DATALENGTH(b.value)
                                   AND CONVERT(varbinary(max), a.value) = CONVERT(varbinary(max), b.value) THEN 0
                               ELSE 1 END = 1
                       ))))
            ), affected AS (
                SELECT ticket_id, rule_type, rule_id, created FROM changes
                WHERE rule_type <> 'RuleExternalIp' AND deleted = 0
                UNION ALL
                SELECT c.ticket_id, p.rule_type, p.rule_id, 0
                FROM changes c
                CROSS APPLY (VALUES (c.old_parent), (CASE WHEN c.deleted = 0 THEN c.new_parent END)) parent(id)
                JOIN #rule_snapshots p ON p.ticket_id = c.ticket_id AND p.rule_type = 'RuleExternalNet'
                    AND p.rule_id = parent.id AND p.is_final = 1 AND p.deleted = 0
                WHERE c.rule_type = 'RuleExternalIp'
            )
            INSERT INTO ticket.rule_links(rule_type, rule_id, ticket_id, created)
            SELECT rule_type, rule_id, ticket_id, MAX(created)
            FROM affected a WHERE NOT EXISTS (SELECT 1 FROM ticket.rule_links l
                WHERE l.rule_type = a.rule_type AND l.rule_id = a.rule_id AND l.ticket_id = a.ticket_id)
            GROUP BY rule_type, rule_id, ticket_id;
            DROP TABLE #rule_snapshots;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "rule_links", schema: "ticket");
}
