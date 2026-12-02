using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Back.Migrations;

/// <inheritdoc />
public partial class _20261129101015_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "role");

        migrationBuilder.EnsureSchema(
            name: "ticket");

        migrationBuilder.EnsureSchema(
            name: "it_system");

        migrationBuilder.EnsureSchema(
            name: "vm");

        migrationBuilder.EnsureSchema(
            name: "agreement");

        migrationBuilder.EnsureSchema(
            name: "system");

        migrationBuilder.EnsureSchema(
            name: "hardware");

        migrationBuilder.EnsureSchema(
            name: "team");

        migrationBuilder.EnsureSchema(
            name: "handbook");

        migrationBuilder.EnsureSchema(
            name: "shd");

        migrationBuilder.EnsureSchema(
            name: "rule");

        migrationBuilder.EnsureSchema(
            name: "group");

        migrationBuilder.EnsureSchema(
            name: "history");

        migrationBuilder.EnsureSchema(
            name: "ip");

        migrationBuilder.EnsureSchema(
            name: "backup");

        migrationBuilder.EnsureSchema(
            name: "service");

        migrationBuilder.EnsureSchema(
            name: "user");

        migrationBuilder.CreateTable(
            name: "api_log",
            schema: "system",
            columns: table => new
            {
                id = table.Column<string>(type: "nvarchar(22)", maxLength: 22, nullable: false),
                datetime_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                method = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                path = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                query = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ip_service = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                service = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                ip = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                request = table.Column<string>(type: "nvarchar(max)", nullable: true),
                response = table.Column<string>(type: "nvarchar(max)", nullable: true),
                status = table.Column<int>(type: "int", nullable: false),
                duration = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                exception = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_api_log", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "cluster_methods",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                notes = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_cluster_methods", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_cluster_methods")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "contragents",
            schema: "agreement",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_contragents", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_contragents")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "cpu_types",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                frequency = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                cores = table.Column<int>(type: "int", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_cpu_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_cpu_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "defaults",
            schema: "system",
            columns: table => new
            {
                key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                value = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_defaults", x => x.key);
            });

        migrationBuilder.CreateTable(
            name: "disk_types",
            schema: "shd",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_disk_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_disk_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "field_settings",
            schema: "system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                field = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_field_settings", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_field_settings")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "functions",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_functions", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_functions")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "groups",
            schema: "group",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                when_changed = table.Column<DateTime>(type: "datetime", nullable: false),
                name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                distinguished_name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                deleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_groups", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            });

        migrationBuilder.CreateTable(
            name: "groups",
            schema: "team",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                updated_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_groups", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            });

        migrationBuilder.CreateTable(
            name: "it_systems",
            schema: "it_system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                key = table.Column<long>(type: "bigint", nullable: false),
                name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                deleted = table.Column<bool>(type: "bit", nullable: false),
                passport = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                smoke_test = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                license = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                rbp = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                target_status = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                life_cycle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                team = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                development_direction = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                resource_pool = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                target_application = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                criticality_class = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                technological_windows = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                bos = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                cod = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                marlin_url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                stack = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                certificate = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                end_users = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                monitoring = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                type_service = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                short_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                schema = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_it_systems", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_it_systems")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "net_objects",
            schema: "rule",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_net_objects", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_net_objects")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "os",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                support = table.Column<bool>(type: "bit", nullable: false),
                type = table.Column<byte>(type: "tinyint", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_os", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_os")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "policies",
            schema: "backup",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                type = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_policies", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_policies")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "backup")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "raid_types",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_raid_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_raid_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "ram_types",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ram_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_ram_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "role",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_roles", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_roles")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "services",
            schema: "service",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                disabled = table.Column<bool>(type: "bit", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_services", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_services")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "service")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "site_types",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_site_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_site_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "support_types",
            schema: "agreement",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_support_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_support_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "teams",
            schema: "team",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                group_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_teams", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_teams")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "team")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "tiers",
            schema: "shd",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tiers", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_tiers")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "types",
            schema: "agreement",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "types",
            schema: "backup",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "backup")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "types",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "types",
            schema: "ip",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "types",
            schema: "ticket",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                type = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ticket")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "types",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "usage_types",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_usage_types", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_usage_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "usages",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_usages", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_usages")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "users",
            schema: "user",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                when_changed = table.Column<DateTime>(type: "datetime", nullable: false),
                login = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                mail = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                last_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                first_name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                middle_name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                department_name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                department_full_name = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                manager = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                telephone = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                mobile = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                photo = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                distinguished_name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                disable = table.Column<bool>(type: "bit", nullable: false),
                deleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            });

        migrationBuilder.CreateTable(
            name: "vendors",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_vendors", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_vendors")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "virtualization_clusters",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_virtualization_clusters", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_virtualization_clusters")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "vrfs",
            schema: "ip",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                key = table.Column<long>(type: "bigint", nullable: false),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_vrfs", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_vrfs")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "worker_state",
            schema: "system",
            columns: table => new
            {
                name = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                datetime_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                state = table.Column<int>(type: "int", nullable: false),
                display_name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                setting = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_worker_state", x => x.name);
            });

        migrationBuilder.CreateTable(
            name: "child_groups",
            schema: "team",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                key = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                group_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                updated_utc = table.Column<DateTime>(type: "datetime", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_child_groups", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_child_groups_groups",
                    column: x => x.group_id,
                    principalSchema: "team",
                    principalTable: "groups",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "clusters",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                method_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_clusters", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_clusters_cluster_methods",
                    column: x => x.method_id,
                    principalSchema: "handbook",
                    principalTable: "cluster_methods",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_clusters_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_clusters")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "user_nets",
            schema: "rule",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                group_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_nets", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_user_nets_groups",
                    column: x => x.group_id,
                    principalSchema: "group",
                    principalTable: "groups",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_user_nets_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_user_nets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "accesses",
            schema: "role",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                access = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                level = table.Column<int>(type: "int", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_accesses", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_role_accesses_roles",
                    column: x => x.role_id,
                    principalSchema: "role",
                    principalTable: "roles",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_accesses")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "services",
            schema: "role",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_services", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_services_roles",
                    column: x => x.role_id,
                    principalSchema: "role",
                    principalTable: "roles",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_services_services",
                    column: x => x.service_id,
                    principalSchema: "service",
                    principalTable: "services",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_services")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "sites",
            schema: "handbook",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                address = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sites", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_sites_sites_types",
                    column: x => x.type_id,
                    principalSchema: "handbook",
                    principalTable: "site_types",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_sites")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "teams",
            schema: "it_system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                team_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_teams", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_teams_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_teams_teams",
                    column: x => x.team_id,
                    principalSchema: "team",
                    principalTable: "teams",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_teams")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "teams",
            schema: "role",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                team_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_teams", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_teams_roles",
                    column: x => x.role_id,
                    principalSchema: "role",
                    principalTable: "roles",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_teams_teams",
                    column: x => x.team_id,
                    principalSchema: "team",
                    principalTable: "teams",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_teams")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "agreements",
            schema: "agreement",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                active = table.Column<bool>(type: "bit", nullable: false),
                type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                team_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                contragent_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_agreements", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_agreements_contragents",
                    column: x => x.contragent_id,
                    principalSchema: "agreement",
                    principalTable: "contragents",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_agreements_teams",
                    column: x => x.team_id,
                    principalSchema: "team",
                    principalTable: "teams",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_agreements_types",
                    column: x => x.type_id,
                    principalSchema: "agreement",
                    principalTable: "types",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_agreements")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "approvals",
            schema: "ticket",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                order = table.Column<int>(type: "int", nullable: false),
                always = table.Column<bool>(type: "bit", nullable: false),
                role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                group_key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_approvals", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_approvals_roles",
                    column: x => x.role_id,
                    principalSchema: "role",
                    principalTable: "roles",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_approvals_types",
                    column: x => x.type_id,
                    principalSchema: "ticket",
                    principalTable: "types",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_approvals")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ticket")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "administrators",
            schema: "it_system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                table.PrimaryKey("PK_administrators", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_administrators_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_administrators_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_administrators")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "architects",
            schema: "it_system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                table.PrimaryKey("PK_architects", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_architects_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_architects_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_architects")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "exploitation_persons",
            schema: "it_system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                table.PrimaryKey("PK_exploitation_persons", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_exploitation_persons_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_exploitation_persons_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_exploitation_persons")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "feedbacks",
            schema: "system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                datetime_utc = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETUTCDATE()"),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                url = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                message = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_feedbacks", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_feedbacks_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "histories",
            schema: "history",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                datetime_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                main_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                main_key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                action = table.Column<byte>(type: "tinyint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_histories", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_histories_services",
                    column: x => x.service_id,
                    principalSchema: "service",
                    principalTable: "services",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_histories_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "owners",
            schema: "it_system",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    name: "FK_owners_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_owners_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_owners")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "tickets",
            schema: "ticket",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                main_object_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                main_object_key = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                outer_key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                status = table.Column<byte>(type: "tinyint", nullable: false),
                last_sequence = table.Column<int>(type: "int", nullable: false),
                original_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                current_json = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tickets", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_tickets_types",
                    column: x => x.type_id,
                    principalSchema: "ticket",
                    principalTable: "types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_tickets_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "user_settings",
            schema: "user",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                value = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_settings", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_user_settings_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "users",
            schema: "role",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                table.PrimaryKey("PK_users", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_users_roles",
                    column: x => x.role_id,
                    principalSchema: "role",
                    principalTable: "roles",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_users_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_users")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "users",
            schema: "team",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                team_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                groups = table.Column<string>(type: "nvarchar(max)", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_users_teams",
                    column: x => x.team_id,
                    principalSchema: "team",
                    principalTable: "teams",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_users_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_users")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "team")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "models",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                vendor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_models", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_models_types",
                    column: x => x.type_id,
                    principalSchema: "hardware",
                    principalTable: "types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_models_vendors",
                    column: x => x.vendor_id,
                    principalSchema: "hardware",
                    principalTable: "vendors",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_models")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "subnets",
            schema: "ip",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                key = table.Column<long>(type: "bigint", nullable: false),
                mask = table.Column<string>(type: "nvarchar(18)", maxLength: 18, nullable: false),
                start = table.Column<long>(type: "bigint", nullable: false),
                end = table.Column<long>(type: "bigint", nullable: false),
                vrf_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                status = table.Column<byte>(type: "tinyint", nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_subnets", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_subnets_vrfs",
                    column: x => x.vrf_id,
                    principalSchema: "ip",
                    principalTable: "vrfs",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_subnets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "dns_names",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                cluster_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_dns_names", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_dns_names_clusters",
                    column: x => x.cluster_id,
                    principalSchema: "vm",
                    principalTable: "clusters",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_dns_names")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "history_values",
            schema: "history",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                history_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                field = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                value = table.Column<string>(type: "nvarchar(max)", nullable: true),
                comment = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_history_values", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_history_values_histories",
                    column: x => x.history_id,
                    principalSchema: "history",
                    principalTable: "histories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "actions",
            schema: "ticket",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ticket_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                sequence = table.Column<int>(type: "int", nullable: false),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                date_time_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                request_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                action_json = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_actions", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_actions_tickets",
                    column: x => x.ticket_id,
                    principalSchema: "ticket",
                    principalTable: "tickets",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_actions_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "statuses",
            schema: "ticket",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ticket_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                datetime_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                status = table.Column<byte>(type: "tinyint", nullable: false),
                role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_statuses", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_statuses_roles",
                    column: x => x.role_id,
                    principalSchema: "role",
                    principalTable: "roles",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_statuses_tickets",
                    column: x => x.ticket_id,
                    principalSchema: "ticket",
                    principalTable: "tickets",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_statuses_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "hardware",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                usage_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                site_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                rack = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                rack_unit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                rack_detail = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                model_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                serial_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                inventory_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                start_usage_date = table.Column<DateOnly>(type: "date", nullable: true),
                purchase_agreement_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                support_agreement_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                support_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                end_support_date = table.Column<DateOnly>(type: "date", nullable: true),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                team_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_hardware", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_hardware_models",
                    column: x => x.model_id,
                    principalSchema: "hardware",
                    principalTable: "models",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_hardware_purchase_agreements",
                    column: x => x.purchase_agreement_id,
                    principalSchema: "agreement",
                    principalTable: "agreements",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_hardware_sites",
                    column: x => x.site_id,
                    principalSchema: "handbook",
                    principalTable: "sites",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_hardware_support_agreements",
                    column: x => x.support_agreement_id,
                    principalSchema: "agreement",
                    principalTable: "agreements",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_hardware_support_types",
                    column: x => x.support_type_id,
                    principalSchema: "agreement",
                    principalTable: "support_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_hardware_teams",
                    column: x => x.team_id,
                    principalSchema: "team",
                    principalTable: "teams",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_hardware_usage_types",
                    column: x => x.usage_id,
                    principalSchema: "hardware",
                    principalTable: "usage_types",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_hardware")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "net_object_subnets",
            schema: "rule",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                subnet_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                object_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_net_object_subnets", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_net_object_subnets_net_objects",
                    column: x => x.object_id,
                    principalSchema: "rule",
                    principalTable: "net_objects",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_net_object_subnets_subnets",
                    column: x => x.subnet_id,
                    principalSchema: "ip",
                    principalTable: "subnets",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_net_object_subnets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "backups",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                os_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                cores = table.Column<int>(type: "int", nullable: false),
                ram = table.Column<int>(type: "int", nullable: false),
                system_disk = table.Column<decimal>(type: "decimal(11,3)", precision: 11, scale: 3, nullable: false),
                data_disk = table.Column<decimal>(type: "decimal(11,3)", precision: 11, scale: 3, nullable: false),
                cpu_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ram_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                disk_count = table.Column<int>(type: "int", nullable: false),
                disk_capacity = table.Column<int>(type: "int", nullable: false),
                raid_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_backups", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_backups_cpu_types",
                    column: x => x.cpu_type_id,
                    principalSchema: "handbook",
                    principalTable: "cpu_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_backups_hardware_id",
                    column: x => x.id,
                    principalSchema: "hardware",
                    principalTable: "hardware",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_backups_os",
                    column: x => x.os_id,
                    principalSchema: "handbook",
                    principalTable: "os",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_backups_raid_types",
                    column: x => x.raid_id,
                    principalSchema: "handbook",
                    principalTable: "raid_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_backups_ram_types",
                    column: x => x.ram_type_id,
                    principalSchema: "handbook",
                    principalTable: "ram_types",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_backups")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "others",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                os_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                cores = table.Column<int>(type: "int", nullable: true),
                ram = table.Column<int>(type: "int", nullable: true),
                disk = table.Column<decimal>(type: "decimal(11,3)", precision: 11, scale: 3, nullable: true),
                cpu_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ram_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_others", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_others_cpu_types",
                    column: x => x.cpu_type_id,
                    principalSchema: "handbook",
                    principalTable: "cpu_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_others_hardware_id",
                    column: x => x.id,
                    principalSchema: "hardware",
                    principalTable: "hardware",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_others_os",
                    column: x => x.os_id,
                    principalSchema: "handbook",
                    principalTable: "os",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_others_ram_types",
                    column: x => x.ram_type_id,
                    principalSchema: "handbook",
                    principalTable: "ram_types",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_others")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "sans",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                total_ports = table.Column<int>(type: "int", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_sans", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_sans_hardware_id",
                    column: x => x.id,
                    principalSchema: "hardware",
                    principalTable: "hardware",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_sans")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "servers",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                cores = table.Column<int>(type: "int", nullable: false),
                ram = table.Column<int>(type: "int", nullable: false),
                system_disk = table.Column<decimal>(type: "decimal(11,3)", precision: 11, scale: 3, nullable: false),
                data_disk = table.Column<decimal>(type: "decimal(11,3)", precision: 11, scale: 3, nullable: false),
                os_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                cluster_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                cpu_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ram_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_servers", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_servers_cpu_types",
                    column: x => x.cpu_type_id,
                    principalSchema: "handbook",
                    principalTable: "cpu_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_servers_hardware_id",
                    column: x => x.id,
                    principalSchema: "hardware",
                    principalTable: "hardware",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_servers_os",
                    column: x => x.os_id,
                    principalSchema: "handbook",
                    principalTable: "os",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_servers_ram_types",
                    column: x => x.ram_type_id,
                    principalSchema: "handbook",
                    principalTable: "ram_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_servers_virtualization_clusters",
                    column: x => x.cluster_id,
                    principalSchema: "vm",
                    principalTable: "virtualization_clusters",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_servers")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "shds",
            schema: "hardware",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                manager_link = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                raid_capacity = table.Column<int>(type: "int", nullable: false),
                allow_capacity = table.Column<int>(type: "int", nullable: false),
                disk_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                disk_count = table.Column<int>(type: "int", nullable: false),
                raid_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                disk_size = table.Column<decimal>(type: "decimal(11,3)", precision: 11, scale: 3, nullable: false),
                tier_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shds", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_shds_disk_types",
                    column: x => x.disk_type_id,
                    principalSchema: "shd",
                    principalTable: "disk_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_shds_hardware_id",
                    column: x => x.id,
                    principalSchema: "hardware",
                    principalTable: "hardware",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_shds_raid_types",
                    column: x => x.raid_id,
                    principalSchema: "handbook",
                    principalTable: "raid_types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_shds_tiers",
                    column: x => x.tier_id,
                    principalSchema: "shd",
                    principalTable: "tiers",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_shds")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "vms",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                dns_name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                on = table.Column<bool>(type: "bit", nullable: false),
                usage_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                virtualization_cluster_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                server_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                it_system_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                os_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                cpu = table.Column<int>(type: "int", nullable: false),
                ram = table.Column<int>(type: "int", nullable: false),
                create_utc = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETUTCDATE()"),
                update_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                reservation = table.Column<bool>(type: "bit", nullable: false),
                description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                function_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                backup_type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                backup_policy_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                cluster_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_vms", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_vms_backup_policies",
                    column: x => x.backup_policy_id,
                    principalSchema: "backup",
                    principalTable: "policies",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_backup_types",
                    column: x => x.backup_type_id,
                    principalSchema: "backup",
                    principalTable: "types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_clusters",
                    column: x => x.cluster_id,
                    principalSchema: "vm",
                    principalTable: "clusters",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_functions",
                    column: x => x.function_id,
                    principalSchema: "vm",
                    principalTable: "functions",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_it_systems",
                    column: x => x.it_system_id,
                    principalSchema: "it_system",
                    principalTable: "it_systems",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_os",
                    column: x => x.os_id,
                    principalSchema: "handbook",
                    principalTable: "os",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_servers",
                    column: x => x.server_id,
                    principalSchema: "hardware",
                    principalTable: "servers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_vms_types",
                    column: x => x.type_id,
                    principalSchema: "vm",
                    principalTable: "types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_usages",
                    column: x => x.usage_id,
                    principalSchema: "handbook",
                    principalTable: "usages",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_vms_virtualization_clusters",
                    column: x => x.virtualization_cluster_id,
                    principalSchema: "vm",
                    principalTable: "virtualization_clusters",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_vms")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "luns",
            schema: "shd",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                shd_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                capacity = table.Column<int>(type: "int", nullable: false),
                sdrs = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                policy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_luns", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_luns_shds",
                    column: x => x.shd_id,
                    principalSchema: "hardware",
                    principalTable: "shds",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_luns")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "admins",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                vm_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                logins = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_admins", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_admins_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_admins_vms",
                    column: x => x.vm_id,
                    principalSchema: "vm",
                    principalTable: "vms",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_admins")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "aliases",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                vm_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                cluster_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_aliases", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_aliases_clusters",
                    column: x => x.cluster_id,
                    principalSchema: "vm",
                    principalTable: "clusters",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_aliases_vms",
                    column: x => x.vm_id,
                    principalSchema: "vm",
                    principalTable: "vms",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_aliases")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "ips",
            schema: "ip",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ip = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                value = table.Column<long>(type: "bigint", nullable: false),
                type_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ticket_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                server_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                backup_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                shd_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                san_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                vm_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                cluster_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                other_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ips", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_ips_backups",
                    column: x => x.backup_id,
                    principalSchema: "hardware",
                    principalTable: "backups",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_clusters",
                    column: x => x.cluster_id,
                    principalSchema: "vm",
                    principalTable: "clusters",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_others",
                    column: x => x.other_id,
                    principalSchema: "hardware",
                    principalTable: "others",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_sans",
                    column: x => x.san_id,
                    principalSchema: "hardware",
                    principalTable: "sans",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_servers",
                    column: x => x.server_id,
                    principalSchema: "hardware",
                    principalTable: "servers",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_shds",
                    column: x => x.shd_id,
                    principalSchema: "hardware",
                    principalTable: "shds",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_tickets_ticket_id",
                    column: x => x.ticket_id,
                    principalSchema: "ticket",
                    principalTable: "tickets",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_types",
                    column: x => x.type_id,
                    principalSchema: "ip",
                    principalTable: "types",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_ips_vms",
                    column: x => x.vm_id,
                    principalSchema: "vm",
                    principalTable: "vms",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_ips")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "owners",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                vm_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    name: "FK_owners_users",
                    column: x => x.user_id,
                    principalSchema: "user",
                    principalTable: "users",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_owners_vms",
                    column: x => x.vm_id,
                    principalSchema: "vm",
                    principalTable: "vms",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_owners")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "software",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                vm_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_software", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_software_vms",
                    column: x => x.vm_id,
                    principalSchema: "vm",
                    principalTable: "vms",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_software")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "disks",
            schema: "vm",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                vm_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                lun_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                number = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                capacity = table.Column<int>(type: "int", nullable: false),
                mount = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                limit = table.Column<int>(type: "int", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_disks", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_disks_luns",
                    column: x => x.lun_id,
                    principalSchema: "shd",
                    principalTable: "luns",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_disks_vms",
                    column: x => x.vm_id,
                    principalSchema: "vm",
                    principalTable: "vms",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_disks")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "lun_clusters",
            schema: "shd",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                lun_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                cluster_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_lun_clusters", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_lun_clusters_luns",
                    column: x => x.lun_id,
                    principalSchema: "shd",
                    principalTable: "luns",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_lun_clusters_virtualization_clusters",
                    column: x => x.cluster_id,
                    principalSchema: "vm",
                    principalTable: "virtualization_clusters",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_lun_clusters")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "external_nets",
            schema: "rule",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                port_type = table.Column<byte>(type: "tinyint", nullable: false),
                start_port = table.Column<int>(type: "int", nullable: true),
                end_port = table.Column<int>(type: "int", nullable: true),
                ip_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                port = table.Column<int>(type: "int", nullable: false),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_external_nets", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_external_nets_ips",
                    column: x => x.ip_id,
                    principalSchema: "ip",
                    principalTable: "ips",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_external_nets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "server_nets",
            schema: "rule",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                source_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                target_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                object_source_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                object_target_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                port_type = table.Column<byte>(type: "tinyint", nullable: false),
                start_port = table.Column<int>(type: "int", nullable: true),
                end_port = table.Column<int>(type: "int", nullable: true),
                description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                access_permission = table.Column<DateOnly>(type: "date", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_server_nets", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_object_source_id_server_nets_objects",
                    column: x => x.object_source_id,
                    principalSchema: "rule",
                    principalTable: "net_objects",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_object_target_server_nets_objects",
                    column: x => x.object_target_id,
                    principalSchema: "rule",
                    principalTable: "net_objects",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_source_server_nets_ips",
                    column: x => x.source_id,
                    principalSchema: "ip",
                    principalTable: "ips",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_target_server_nets_ips",
                    column: x => x.target_id,
                    principalSchema: "ip",
                    principalTable: "ips",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_server_nets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "user_net_accesses",
            schema: "rule",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                user_net_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ip_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                port_type = table.Column<byte>(type: "tinyint", nullable: false),
                start_port = table.Column<int>(type: "int", nullable: true),
                end_port = table.Column<int>(type: "int", nullable: true),
                description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                access_permission = table.Column<DateOnly>(type: "date", nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_net_accesses", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_user_net_accesses_user_nets",
                    column: x => x.user_net_id,
                    principalSchema: "rule",
                    principalTable: "user_nets",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_user_net_accesses_vms",
                    column: x => x.ip_id,
                    principalSchema: "ip",
                    principalTable: "ips",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_user_net_accesses")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.CreateTable(
            name: "external_ips",
            schema: "rule",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                sequence_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                rule_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ip = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                end_ip = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                period_start = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                period_end = table.Column<DateTime>(type: "datetime2", nullable: false)
                    .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                user_by = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                service_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_external_ips", x => x.id)
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_external_ips_external_nets",
                    column: x => x.rule_id,
                    principalSchema: "rule",
                    principalTable: "external_nets",
                    principalColumn: "id");
            })
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_external_ips")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "cluster_methods",
            columns: new[] { "id", "description", "name", "notes", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "cpu_types",
            columns: new[] { "id", "cores", "frequency", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), 0, "", "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "system",
            table: "defaults",
            columns: new[] { "key", "value" },
            values: new object[,]
            {
                { "GROUP_DN", $"[\"DC={CommonEnv.DOMAIN},DC=RU\"]" },
                { "GROUP_DN_EXCEPTIONS", "[]" },
                { "GROUP_WHEN_CHANGED", "2000-01-01" },
                { "LOG_STORAGE", "30" },
                { "NETBOX_SUBNET_UPDATED", "2000-01-01" },
                { "NETBOX_VRF_UPDATED", "2000-01-01" },
                { "USER_DN", $"[\"DC={CommonEnv.DOMAIN},DC=RU\"]" },
                { "USER_DN_EXCEPTIONS", "[]" },
                { "USER_WHEN_CHANGED", "2000-01-01" }
            });

        migrationBuilder.InsertData(
            schema: "shd",
            table: "disk_types",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "vm",
            table: "functions",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "os",
            columns: new[] { "id", "description", "name", "service_by", "support", "type", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, false, (byte)0, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "raid_types",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "ram_types",
            columns: new[] { "id", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "role",
            table: "roles",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[,]
            {
                { new Guid("00000000-0000-4000-8000-000000000001"), "Администратор", "Администратор", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000002"), "Все пользователи", "Все пользователи", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000003"), "Владелец ИТ-системы", "Владелец ИТ-системы", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000004"), "Согласант - Архитектор", "Согласант - Архитектор", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000005"), "Согласант - Информационная безопасность", "Согласант - Информационная безопасность", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000006"), "Согласант - Сетевая инфраструктура", "Согласант - Сетевая инфраструктура", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000007"), "Согласант - Серверная инфраструктура", "Согласант - Серверная инфраструктура", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000008"), "Ответственный ИТ-системы", "Ответственный ИТ-системы", null, new Guid("00000000-0000-0000-0000-000000000000") }
            });

        migrationBuilder.InsertData(
            schema: "service",
            table: "services",
            columns: new[] { "id", "description", "disabled", "name", "service_by", "user_by" },
            values: new object[] { new Guid("22405daf-510c-451c-b253-5010532e1df2"), null, false, "test-keycloakdefaultcmdb_service-1", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "site_types",
            columns: new[] { "id", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "shd",
            table: "tiers",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "hardware",
            table: "types",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[,]
            {
                { new Guid("00000000-0000-4000-8000-000000000001"), "Стоечный сервер", "rack", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000002"), "Blade сервер", "blade", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000003"), "Система хранения данных", "array", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000004"), "Сервер с дисками для хранения данных", "backup", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000005"), "Коммутатор Storage Area Network", "san", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000006"), "Шасси для блейд серверов", "chassis", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000007"), "Криптографическое оборудование", "crypt", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000008"), "Ленточная библиотека", "tape_library", null, new Guid("00000000-0000-0000-0000-000000000000") }
            });

        migrationBuilder.InsertData(
            schema: "vm",
            table: "types",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[,]
            {
                { new Guid("00000000-0000-4000-8000-000000000001"), "Физический", "Physical", null, new Guid("00000000-0000-0000-0000-000000000000") },
                { new Guid("00000000-0000-4000-8000-000000000002"), "Виртуальный", "Virtual", null, new Guid("00000000-0000-0000-0000-000000000000") }
            });

        migrationBuilder.InsertData(
            schema: "hardware",
            table: "usage_types",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "usages",
            columns: new[] { "id", "description", "name", "service_by", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), null, "Н/Д", null, new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "user",
            table: "users",
            columns: new[] { "id", "deleted", "department_full_name", "department_name", "disable", "distinguished_name", "first_name", "last_name", "login", "mail", "manager", "middle_name", "mobile", "photo", "telephone", "title", "when_changed" },
            values: new object[,]
            {
                { new Guid("6d0b54e0-37b7-4745-8d92-078fd7e3aaa0"), false, "", "", false, "", "", "", "CMDB", "", "", "", "", new byte[0], "", "", new DateTime(2000, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                { new Guid("d88f4faa-ac15-40f3-b09e-82fe39620243"), false, "", "", false, "", "", "", "OBYKOV", "", "", "", "", new byte[0], "", "", new DateTime(2000, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) }
            });

        migrationBuilder.InsertData(
            schema: "role",
            table: "services",
            columns: new[] { "id", "role_id", "service_by", "service_id", "user_by" },
            values: new object[] { new Guid("22405daf-510c-451c-b253-5010532e1df2"), new Guid("00000000-0000-4000-8000-000000000001"), null, new Guid("22405daf-510c-451c-b253-5010532e1df2"), new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "handbook",
            table: "sites",
            columns: new[] { "id", "address", "description", "name", "service_by", "type_id", "user_by" },
            values: new object[] { new Guid("00000000-0000-4000-8000-000000000000"), "", null, "Н/Д", null, new Guid("00000000-0000-4000-8000-000000000000"), new Guid("00000000-0000-0000-0000-000000000000") });

        migrationBuilder.InsertData(
            schema: "role",
            table: "users",
            columns: new[] { "id", "role_id", "service_by", "user_by", "user_id" },
            values: new object[,]
            {
                { new Guid("6d0b54e0-37b7-4745-8d92-078fd7e3aaa0"), new Guid("00000000-0000-4000-8000-000000000001"), null, new Guid("00000000-0000-0000-0000-000000000000"), new Guid("6d0b54e0-37b7-4745-8d92-078fd7e3aaa0") },
                { new Guid("d88f4faa-ac15-40f3-b09e-82fe39620243"), new Guid("00000000-0000-4000-8000-000000000001"), null, new Guid("00000000-0000-0000-0000-000000000000"), new Guid("d88f4faa-ac15-40f3-b09e-82fe39620243") }
            });

        migrationBuilder.CreateIndex(
            name: "accesses_role_id_access",
            schema: "role",
            table: "accesses",
            columns: new[] { "role_id", "access" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "accesses_sequence_id",
            schema: "role",
            table: "accesses",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "actions_",
            schema: "ticket",
            table: "actions",
            columns: new[] { "ticket_id", "id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "actions_sequence_id",
            schema: "ticket",
            table: "actions",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_actions_user_id",
            schema: "ticket",
            table: "actions",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "administrators_it_system_id_user_id",
            schema: "it_system",
            table: "administrators",
            columns: new[] { "it_system_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "administrators_sequence_id",
            schema: "it_system",
            table: "administrators",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_administrators_user_id",
            schema: "it_system",
            table: "administrators",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "admins_logins",
            schema: "vm",
            table: "admins",
            column: "logins");

        migrationBuilder.CreateIndex(
            name: "admins_sequence_id",
            schema: "vm",
            table: "admins",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "admins_user_id",
            schema: "vm",
            table: "admins",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "admins_vm_id_user_id",
            schema: "vm",
            table: "admins",
            columns: new[] { "vm_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "agreements_active",
            schema: "agreement",
            table: "agreements",
            column: "active");

        migrationBuilder.CreateIndex(
            name: "agreements_name",
            schema: "agreement",
            table: "agreements",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "agreements_sequence_id",
            schema: "agreement",
            table: "agreements",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_agreements_contragent_id",
            schema: "agreement",
            table: "agreements",
            column: "contragent_id");

        migrationBuilder.CreateIndex(
            name: "IX_agreements_team_id",
            schema: "agreement",
            table: "agreements",
            column: "team_id");

        migrationBuilder.CreateIndex(
            name: "IX_agreements_type_id",
            schema: "agreement",
            table: "agreements",
            column: "type_id");

        migrationBuilder.CreateIndex(
            name: "aliases_name",
            schema: "vm",
            table: "aliases",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "aliases_sequence_id",
            schema: "vm",
            table: "aliases",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_aliases_cluster_id",
            schema: "vm",
            table: "aliases",
            column: "cluster_id");

        migrationBuilder.CreateIndex(
            name: "IX_aliases_vm_id",
            schema: "vm",
            table: "aliases",
            column: "vm_id");

        migrationBuilder.CreateIndex(
            name: "api_log_datetime_utc",
            schema: "system",
            table: "api_log",
            column: "datetime_utc");

        migrationBuilder.CreateIndex(
            name: "api_log_ip",
            schema: "system",
            table: "api_log",
            column: "ip");

        migrationBuilder.CreateIndex(
            name: "api_log_ip_service",
            schema: "system",
            table: "api_log",
            column: "ip_service");

        migrationBuilder.CreateIndex(
            name: "api_log_method",
            schema: "system",
            table: "api_log",
            column: "method");

        migrationBuilder.CreateIndex(
            name: "api_log_path",
            schema: "system",
            table: "api_log",
            column: "path");

        migrationBuilder.CreateIndex(
            name: "api_log_service",
            schema: "system",
            table: "api_log",
            column: "service");

        migrationBuilder.CreateIndex(
            name: "api_log_status",
            schema: "system",
            table: "api_log",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "api_log_user",
            schema: "system",
            table: "api_log",
            column: "user");

        migrationBuilder.CreateIndex(
            name: "approvals_sequence_id",
            schema: "ticket",
            table: "approvals",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_approvals_role_id",
            schema: "ticket",
            table: "approvals",
            column: "role_id");

        migrationBuilder.CreateIndex(
            name: "IX_approvals_type_id",
            schema: "ticket",
            table: "approvals",
            column: "type_id");

        migrationBuilder.CreateIndex(
            name: "architects_it_system_id_user_id",
            schema: "it_system",
            table: "architects",
            columns: new[] { "it_system_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "architects_sequence_id",
            schema: "it_system",
            table: "architects",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_architects_user_id",
            schema: "it_system",
            table: "architects",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "backups_cores",
            schema: "hardware",
            table: "backups",
            column: "cores");

        migrationBuilder.CreateIndex(
            name: "backups_data_disk",
            schema: "hardware",
            table: "backups",
            column: "data_disk");

        migrationBuilder.CreateIndex(
            name: "backups_disk_capacity",
            schema: "hardware",
            table: "backups",
            column: "disk_capacity");

        migrationBuilder.CreateIndex(
            name: "backups_disk_count",
            schema: "hardware",
            table: "backups",
            column: "disk_count");

        migrationBuilder.CreateIndex(
            name: "backups_ram",
            schema: "hardware",
            table: "backups",
            column: "ram");

        migrationBuilder.CreateIndex(
            name: "backups_sequence_id",
            schema: "hardware",
            table: "backups",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "backups_system_disk",
            schema: "hardware",
            table: "backups",
            column: "system_disk");

        migrationBuilder.CreateIndex(
            name: "IX_backups_cpu_type_id",
            schema: "hardware",
            table: "backups",
            column: "cpu_type_id");

        migrationBuilder.CreateIndex(
            name: "IX_backups_os_id",
            schema: "hardware",
            table: "backups",
            column: "os_id");

        migrationBuilder.CreateIndex(
            name: "IX_backups_raid_id",
            schema: "hardware",
            table: "backups",
            column: "raid_id");

        migrationBuilder.CreateIndex(
            name: "IX_backups_ram_type_id",
            schema: "hardware",
            table: "backups",
            column: "ram_type_id");

        migrationBuilder.CreateIndex(
            name: "child_groups_sequence_id",
            schema: "team",
            table: "child_groups",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_child_groups_group_id",
            schema: "team",
            table: "child_groups",
            column: "group_id");

        migrationBuilder.CreateIndex(
            name: "cluster_methods_name",
            schema: "handbook",
            table: "cluster_methods",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "cluster_methods_sequence_id",
            schema: "handbook",
            table: "cluster_methods",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "clusters_name",
            schema: "vm",
            table: "clusters",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "clusters_sequence_id",
            schema: "vm",
            table: "clusters",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_clusters_it_system_id",
            schema: "vm",
            table: "clusters",
            column: "it_system_id");

        migrationBuilder.CreateIndex(
            name: "IX_clusters_method_id",
            schema: "vm",
            table: "clusters",
            column: "method_id");

        migrationBuilder.CreateIndex(
            name: "contragents_name",
            schema: "agreement",
            table: "contragents",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "contragents_sequence_id",
            schema: "agreement",
            table: "contragents",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "cpu_types_cores",
            schema: "handbook",
            table: "cpu_types",
            column: "cores");

        migrationBuilder.CreateIndex(
            name: "cpu_types_frequency",
            schema: "handbook",
            table: "cpu_types",
            column: "frequency");

        migrationBuilder.CreateIndex(
            name: "cpu_types_name",
            schema: "handbook",
            table: "cpu_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "cpu_types_sequence_id",
            schema: "handbook",
            table: "cpu_types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "disk_types_name",
            schema: "shd",
            table: "disk_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "disk_types_sequence_id",
            schema: "shd",
            table: "disk_types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "disks_capacity",
            schema: "vm",
            table: "disks",
            column: "capacity");

        migrationBuilder.CreateIndex(
            name: "disks_limit",
            schema: "vm",
            table: "disks",
            column: "limit");

        migrationBuilder.CreateIndex(
            name: "disks_mount",
            schema: "vm",
            table: "disks",
            column: "mount");

        migrationBuilder.CreateIndex(
            name: "disks_number",
            schema: "vm",
            table: "disks",
            column: "number");

        migrationBuilder.CreateIndex(
            name: "disks_sequence_id",
            schema: "vm",
            table: "disks",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "disks_vm_id_lun_id_number",
            schema: "vm",
            table: "disks",
            columns: new[] { "vm_id", "lun_id", "number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_disks_lun_id",
            schema: "vm",
            table: "disks",
            column: "lun_id");

        migrationBuilder.CreateIndex(
            name: "dns_names_name",
            schema: "vm",
            table: "dns_names",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "dns_names_sequence_id",
            schema: "vm",
            table: "dns_names",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_dns_names_cluster_id",
            schema: "vm",
            table: "dns_names",
            column: "cluster_id");

        migrationBuilder.CreateIndex(
            name: "exploitation_persons_it_system_id_user_id",
            schema: "it_system",
            table: "exploitation_persons",
            columns: new[] { "it_system_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "exploitation_persons_sequence_id",
            schema: "it_system",
            table: "exploitation_persons",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_exploitation_persons_user_id",
            schema: "it_system",
            table: "exploitation_persons",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "external_ips_ip",
            schema: "rule",
            table: "external_ips",
            column: "ip");

        migrationBuilder.CreateIndex(
            name: "external_ips_rule_id_ip",
            schema: "rule",
            table: "external_ips",
            columns: new[] { "rule_id", "ip" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "external_ips_sequence_id",
            schema: "rule",
            table: "external_ips",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "external_nets_ip_id_port_name_port_type_start_port_end_port",
            schema: "rule",
            table: "external_nets",
            columns: new[] { "ip_id", "port", "name", "port_type", "start_port", "end_port" },
            unique: true,
            filter: "[start_port] IS NOT NULL AND [end_port] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "external_nets_sequence_id",
            schema: "rule",
            table: "external_nets",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "feedbacks_datetime_utc",
            schema: "system",
            table: "feedbacks",
            column: "datetime_utc");

        migrationBuilder.CreateIndex(
            name: "feedbacks_sequence_id",
            schema: "system",
            table: "feedbacks",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "feedbacks_user_id",
            schema: "system",
            table: "feedbacks",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "field_settings_field",
            schema: "system",
            table: "field_settings",
            column: "field");

        migrationBuilder.CreateIndex(
            name: "field_settings_sequence_id",
            schema: "system",
            table: "field_settings",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "field_settings_type",
            schema: "system",
            table: "field_settings",
            column: "type");

        migrationBuilder.CreateIndex(
            name: "functions_name",
            schema: "vm",
            table: "functions",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "functions_sequence_id",
            schema: "vm",
            table: "functions",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "groups_deleted",
            schema: "group",
            table: "groups",
            column: "deleted");

        migrationBuilder.CreateIndex(
            name: "groups_distinguished_name",
            schema: "group",
            table: "groups",
            column: "distinguished_name");

        migrationBuilder.CreateIndex(
            name: "groups_name",
            schema: "group",
            table: "groups",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "groups_sequence_id",
            schema: "group",
            table: "groups",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "groups_when_changed",
            schema: "group",
            table: "groups",
            column: "when_changed");

        migrationBuilder.CreateIndex(
            name: "groups_sequence_id",
            schema: "team",
            table: "groups",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "hardware_end_support_date",
            schema: "hardware",
            table: "hardware",
            column: "end_support_date");

        migrationBuilder.CreateIndex(
            name: "hardware_inventory_number",
            schema: "hardware",
            table: "hardware",
            column: "inventory_number");

        migrationBuilder.CreateIndex(
            name: "hardware_name",
            schema: "hardware",
            table: "hardware",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "hardware_rack",
            schema: "hardware",
            table: "hardware",
            column: "rack");

        migrationBuilder.CreateIndex(
            name: "hardware_rack_detail",
            schema: "hardware",
            table: "hardware",
            column: "rack_detail");

        migrationBuilder.CreateIndex(
            name: "hardware_rack_unit",
            schema: "hardware",
            table: "hardware",
            column: "rack_unit");

        migrationBuilder.CreateIndex(
            name: "hardware_sequence_id",
            schema: "hardware",
            table: "hardware",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "hardware_serial_number",
            schema: "hardware",
            table: "hardware",
            column: "serial_number");

        migrationBuilder.CreateIndex(
            name: "hardware_start_usage_date",
            schema: "hardware",
            table: "hardware",
            column: "start_usage_date");

        migrationBuilder.CreateIndex(
            name: "IX_hardware_model_id",
            schema: "hardware",
            table: "hardware",
            column: "model_id");

        migrationBuilder.CreateIndex(
            name: "IX_hardware_purchase_agreement_id",
            schema: "hardware",
            table: "hardware",
            column: "purchase_agreement_id");

        migrationBuilder.CreateIndex(
            name: "IX_hardware_site_id",
            schema: "hardware",
            table: "hardware",
            column: "site_id");

        migrationBuilder.CreateIndex(
            name: "IX_hardware_support_agreement_id",
            schema: "hardware",
            table: "hardware",
            column: "support_agreement_id");

        migrationBuilder.CreateIndex(
            name: "IX_hardware_support_type_id",
            schema: "hardware",
            table: "hardware",
            column: "support_type_id");

        migrationBuilder.CreateIndex(
            name: "IX_hardware_team_id",
            schema: "hardware",
            table: "hardware",
            column: "team_id");

        migrationBuilder.CreateIndex(
            name: "IX_hardware_usage_id",
            schema: "hardware",
            table: "hardware",
            column: "usage_id");

        migrationBuilder.CreateIndex(
            name: "histories_datetime_utc",
            schema: "history",
            table: "histories",
            column: "datetime_utc");

        migrationBuilder.CreateIndex(
            name: "histories_sequence_id",
            schema: "history",
            table: "histories",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "histories_type_key",
            schema: "history",
            table: "histories",
            columns: new[] { "type", "key" });

        migrationBuilder.CreateIndex(
            name: "IX_histories_service_id",
            schema: "history",
            table: "histories",
            column: "service_id");

        migrationBuilder.CreateIndex(
            name: "IX_histories_user_id",
            schema: "history",
            table: "histories",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "history_values_field",
            schema: "history",
            table: "history_values",
            column: "field");

        migrationBuilder.CreateIndex(
            name: "history_values_sequence_id",
            schema: "history",
            table: "history_values",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_history_values_history_id",
            schema: "history",
            table: "history_values",
            column: "history_id");

        migrationBuilder.CreateIndex(
            name: "ips_ip",
            schema: "ip",
            table: "ips",
            column: "ip",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ips_sequence_id",
            schema: "ip",
            table: "ips",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "ips_value",
            schema: "ip",
            table: "ips",
            column: "value",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ips_backup_id",
            schema: "ip",
            table: "ips",
            column: "backup_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_cluster_id",
            schema: "ip",
            table: "ips",
            column: "cluster_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_other_id",
            schema: "ip",
            table: "ips",
            column: "other_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_san_id",
            schema: "ip",
            table: "ips",
            column: "san_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_server_id",
            schema: "ip",
            table: "ips",
            column: "server_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_shd_id",
            schema: "ip",
            table: "ips",
            column: "shd_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_ticket_id",
            schema: "ip",
            table: "ips",
            column: "ticket_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_type_id",
            schema: "ip",
            table: "ips",
            column: "type_id");

        migrationBuilder.CreateIndex(
            name: "IX_ips_vm_id",
            schema: "ip",
            table: "ips",
            column: "vm_id");

        migrationBuilder.CreateIndex(
            name: "it_systems_key",
            schema: "it_system",
            table: "it_systems",
            column: "key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "it_systems_name",
            schema: "it_system",
            table: "it_systems",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "it_systems_sequence_id",
            schema: "it_system",
            table: "it_systems",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_lun_clusters_cluster_id",
            schema: "shd",
            table: "lun_clusters",
            column: "cluster_id");

        migrationBuilder.CreateIndex(
            name: "lun_clusters_lun_id_cluster_id",
            schema: "shd",
            table: "lun_clusters",
            columns: new[] { "lun_id", "cluster_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "lun_clusters_sequence_id",
            schema: "shd",
            table: "lun_clusters",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_luns_shd_id",
            schema: "shd",
            table: "luns",
            column: "shd_id");

        migrationBuilder.CreateIndex(
            name: "luns_capacity",
            schema: "shd",
            table: "luns",
            column: "capacity");

        migrationBuilder.CreateIndex(
            name: "luns_name",
            schema: "shd",
            table: "luns",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "luns_sequence_id",
            schema: "shd",
            table: "luns",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_models_type_id",
            schema: "hardware",
            table: "models",
            column: "type_id");

        migrationBuilder.CreateIndex(
            name: "IX_models_vendor_id",
            schema: "hardware",
            table: "models",
            column: "vendor_id");

        migrationBuilder.CreateIndex(
            name: "models_name",
            schema: "hardware",
            table: "models",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "models_sequence_id",
            schema: "hardware",
            table: "models",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_net_object_subnets_object_id",
            schema: "rule",
            table: "net_object_subnets",
            column: "object_id");

        migrationBuilder.CreateIndex(
            name: "IX_net_object_subnets_subnet_id",
            schema: "rule",
            table: "net_object_subnets",
            column: "subnet_id");

        migrationBuilder.CreateIndex(
            name: "net_object_subnets_sequence_id",
            schema: "rule",
            table: "net_object_subnets",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "net_objects_name",
            schema: "rule",
            table: "net_objects",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "net_objects_sequence_id",
            schema: "rule",
            table: "net_objects",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "os_name",
            schema: "handbook",
            table: "os",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "os_sequence_id",
            schema: "handbook",
            table: "os",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "os_support",
            schema: "handbook",
            table: "os",
            column: "support");

        migrationBuilder.CreateIndex(
            name: "os_type",
            schema: "handbook",
            table: "os",
            column: "type");

        migrationBuilder.CreateIndex(
            name: "IX_others_cpu_type_id",
            schema: "hardware",
            table: "others",
            column: "cpu_type_id");

        migrationBuilder.CreateIndex(
            name: "IX_others_os_id",
            schema: "hardware",
            table: "others",
            column: "os_id");

        migrationBuilder.CreateIndex(
            name: "IX_others_ram_type_id",
            schema: "hardware",
            table: "others",
            column: "ram_type_id");

        migrationBuilder.CreateIndex(
            name: "others_cores",
            schema: "hardware",
            table: "others",
            column: "cores");

        migrationBuilder.CreateIndex(
            name: "others_disk",
            schema: "hardware",
            table: "others",
            column: "disk");

        migrationBuilder.CreateIndex(
            name: "others_ram",
            schema: "hardware",
            table: "others",
            column: "ram");

        migrationBuilder.CreateIndex(
            name: "others_sequence_id",
            schema: "hardware",
            table: "others",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_owners_user_id",
            schema: "it_system",
            table: "owners",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "owners_it_system_id_user_id",
            schema: "it_system",
            table: "owners",
            columns: new[] { "it_system_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "owners_sequence_id",
            schema: "it_system",
            table: "owners",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_owners_user_id",
            schema: "vm",
            table: "owners",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "owners_sequence_id",
            schema: "vm",
            table: "owners",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "owners_vm_id_user_id",
            schema: "vm",
            table: "owners",
            columns: new[] { "vm_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "policies_name",
            schema: "backup",
            table: "policies",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "policies_sequence_id",
            schema: "backup",
            table: "policies",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "raid_types_name",
            schema: "handbook",
            table: "raid_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "raid_types_sequence_id",
            schema: "handbook",
            table: "raid_types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "ram_types_name",
            schema: "handbook",
            table: "ram_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ram_types_sequence_id",
            schema: "handbook",
            table: "ram_types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "roles_name",
            schema: "role",
            table: "roles",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "roles_sequence_id",
            schema: "role",
            table: "roles",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "sans_sequence_id",
            schema: "hardware",
            table: "sans",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_server_nets_object_target_id",
            schema: "rule",
            table: "server_nets",
            column: "object_target_id");

        migrationBuilder.CreateIndex(
            name: "IX_server_nets_source_id",
            schema: "rule",
            table: "server_nets",
            column: "source_id");

        migrationBuilder.CreateIndex(
            name: "IX_server_nets_target_id",
            schema: "rule",
            table: "server_nets",
            column: "target_id");

        migrationBuilder.CreateIndex(
            name: "server_nets_sequence_id",
            schema: "rule",
            table: "server_nets",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "server_nets_source_id_target_id_port_type_start_port_end_port",
            schema: "rule",
            table: "server_nets",
            columns: new[] { "object_source_id", "object_target_id", "source_id", "target_id", "port_type", "start_port", "end_port" },
            unique: true,
            filter: "[object_source_id] IS NOT NULL AND [object_target_id] IS NOT NULL AND [source_id] IS NOT NULL AND [target_id] IS NOT NULL AND [start_port] IS NOT NULL AND [end_port] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_servers_cluster_id",
            schema: "hardware",
            table: "servers",
            column: "cluster_id");

        migrationBuilder.CreateIndex(
            name: "IX_servers_cpu_type_id",
            schema: "hardware",
            table: "servers",
            column: "cpu_type_id");

        migrationBuilder.CreateIndex(
            name: "IX_servers_os_id",
            schema: "hardware",
            table: "servers",
            column: "os_id");

        migrationBuilder.CreateIndex(
            name: "IX_servers_ram_type_id",
            schema: "hardware",
            table: "servers",
            column: "ram_type_id");

        migrationBuilder.CreateIndex(
            name: "servers_cores",
            schema: "hardware",
            table: "servers",
            column: "cores");

        migrationBuilder.CreateIndex(
            name: "servers_ram",
            schema: "hardware",
            table: "servers",
            column: "ram");

        migrationBuilder.CreateIndex(
            name: "servers_sequence_id",
            schema: "hardware",
            table: "servers",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_services_service_id",
            schema: "role",
            table: "services",
            column: "service_id");

        migrationBuilder.CreateIndex(
            name: "services_role_id_service_id",
            schema: "role",
            table: "services",
            columns: new[] { "role_id", "service_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "services_sequence_id",
            schema: "role",
            table: "services",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "services_sequence_id",
            schema: "service",
            table: "services",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_shds_disk_type_id",
            schema: "hardware",
            table: "shds",
            column: "disk_type_id");

        migrationBuilder.CreateIndex(
            name: "IX_shds_raid_id",
            schema: "hardware",
            table: "shds",
            column: "raid_id");

        migrationBuilder.CreateIndex(
            name: "IX_shds_tier_id",
            schema: "hardware",
            table: "shds",
            column: "tier_id");

        migrationBuilder.CreateIndex(
            name: "shds_allow_capacity",
            schema: "hardware",
            table: "shds",
            column: "allow_capacity");

        migrationBuilder.CreateIndex(
            name: "shds_disk_count",
            schema: "hardware",
            table: "shds",
            column: "disk_count");

        migrationBuilder.CreateIndex(
            name: "shds_disk_size",
            schema: "hardware",
            table: "shds",
            column: "disk_size");

        migrationBuilder.CreateIndex(
            name: "shds_manager_link",
            schema: "hardware",
            table: "shds",
            column: "manager_link");

        migrationBuilder.CreateIndex(
            name: "shds_raid_capacity",
            schema: "hardware",
            table: "shds",
            column: "raid_capacity");

        migrationBuilder.CreateIndex(
            name: "shds_sequence_id",
            schema: "hardware",
            table: "shds",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "site_types_name",
            schema: "handbook",
            table: "site_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "site_types_sequence_id",
            schema: "handbook",
            table: "site_types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_sites_type_id",
            schema: "handbook",
            table: "sites",
            column: "type_id");

        migrationBuilder.CreateIndex(
            name: "sites_name",
            schema: "handbook",
            table: "sites",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "sites_sequence_id",
            schema: "handbook",
            table: "sites",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "software_name",
            schema: "vm",
            table: "software",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "software_sequence_id",
            schema: "vm",
            table: "software",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "software_vm_id_name",
            schema: "vm",
            table: "software",
            columns: new[] { "vm_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_statuses_role_id",
            schema: "ticket",
            table: "statuses",
            column: "role_id");

        migrationBuilder.CreateIndex(
            name: "IX_statuses_ticket_id",
            schema: "ticket",
            table: "statuses",
            column: "ticket_id");

        migrationBuilder.CreateIndex(
            name: "IX_statuses_user_id",
            schema: "ticket",
            table: "statuses",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "statuses_sequence_id",
            schema: "ticket",
            table: "statuses",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_subnets_vrf_id",
            schema: "ip",
            table: "subnets",
            column: "vrf_id");

        migrationBuilder.CreateIndex(
            name: "subnets_key",
            schema: "ip",
            table: "subnets",
            column: "key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "subnets_mask",
            schema: "ip",
            table: "subnets",
            column: "mask",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "subnets_sequence_id",
            schema: "ip",
            table: "subnets",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "subnets_start_end",
            schema: "ip",
            table: "subnets",
            columns: new[] { "start", "end" });

        migrationBuilder.CreateIndex(
            name: "subnets_status",
            schema: "ip",
            table: "subnets",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "support_types_name",
            schema: "agreement",
            table: "support_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "support_types_sequence_id",
            schema: "agreement",
            table: "support_types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_teams_team_id",
            schema: "it_system",
            table: "teams",
            column: "team_id");

        migrationBuilder.CreateIndex(
            name: "teams_it_system_id_team_id",
            schema: "it_system",
            table: "teams",
            columns: new[] { "it_system_id", "team_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "teams_sequence_id",
            schema: "it_system",
            table: "teams",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_teams_team_id",
            schema: "role",
            table: "teams",
            column: "team_id");

        migrationBuilder.CreateIndex(
            name: "teams_role_id_team_id",
            schema: "role",
            table: "teams",
            columns: new[] { "role_id", "team_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "teams_sequence_id",
            schema: "role",
            table: "teams",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "teams_name",
            schema: "team",
            table: "teams",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "teams_sequence_id",
            schema: "team",
            table: "teams",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_tickets_type_id",
            schema: "ticket",
            table: "tickets",
            column: "type_id");

        migrationBuilder.CreateIndex(
            name: "tickets_main_object_key",
            schema: "ticket",
            table: "tickets",
            column: "main_object_key");

        migrationBuilder.CreateIndex(
            name: "tickets_outer_key",
            schema: "ticket",
            table: "tickets",
            column: "outer_key");

        migrationBuilder.CreateIndex(
            name: "tickets_sequence_id",
            schema: "ticket",
            table: "tickets",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "tickets_status",
            schema: "ticket",
            table: "tickets",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "tickets_user_id",
            schema: "ticket",
            table: "tickets",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "tiers_name",
            schema: "shd",
            table: "tiers",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "tiers_sequence_id",
            schema: "shd",
            table: "tiers",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "types_name",
            schema: "agreement",
            table: "types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "types_sequence_id",
            schema: "agreement",
            table: "types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "types_name",
            schema: "backup",
            table: "types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "types_sequence_id",
            schema: "backup",
            table: "types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "types_name",
            schema: "hardware",
            table: "types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "types_sequence_id",
            schema: "hardware",
            table: "types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "types_name",
            schema: "ip",
            table: "types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "types_sequence_id",
            schema: "ip",
            table: "types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "types_name",
            schema: "ticket",
            table: "types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "types_sequence_id",
            schema: "ticket",
            table: "types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "types_type",
            schema: "ticket",
            table: "types",
            column: "type",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "types_name",
            schema: "vm",
            table: "types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "types_sequence_id",
            schema: "vm",
            table: "types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "usage_types_name",
            schema: "hardware",
            table: "usage_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "usage_types_sequence_id",
            schema: "hardware",
            table: "usage_types",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "usages_name",
            schema: "handbook",
            table: "usages",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "usages_sequence_id",
            schema: "handbook",
            table: "usages",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_user_net_accesses_ip_id",
            schema: "rule",
            table: "user_net_accesses",
            column: "ip_id");

        migrationBuilder.CreateIndex(
            name: "user_net_accesses_sequence_id",
            schema: "rule",
            table: "user_net_accesses",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "user_net_accesses_user_net_id_ip_id_port_type_start_port_end_port",
            schema: "rule",
            table: "user_net_accesses",
            columns: new[] { "user_net_id", "ip_id", "port_type", "start_port", "end_port" },
            unique: true,
            filter: "[start_port] IS NOT NULL AND [end_port] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_user_nets_group_id",
            schema: "rule",
            table: "user_nets",
            column: "group_id");

        migrationBuilder.CreateIndex(
            name: "user_nets_it_system_id_group_id",
            schema: "rule",
            table: "user_nets",
            columns: new[] { "it_system_id", "group_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "user_nets_sequence_id",
            schema: "rule",
            table: "user_nets",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_user_settings_user_id",
            schema: "user",
            table: "user_settings",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "user_settings_sequence_id",
            schema: "user",
            table: "user_settings",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_users_user_id",
            schema: "role",
            table: "users",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "users_role_id_user_id",
            schema: "role",
            table: "users",
            columns: new[] { "role_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "users_sequence_id",
            schema: "role",
            table: "users",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_users_user_id",
            schema: "team",
            table: "users",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "users_sequence_id",
            schema: "team",
            table: "users",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "users_team_id_user_id",
            schema: "team",
            table: "users",
            columns: new[] { "team_id", "user_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "users_deleted",
            schema: "user",
            table: "users",
            column: "deleted");

        migrationBuilder.CreateIndex(
            name: "users_disable",
            schema: "user",
            table: "users",
            column: "disable");

        migrationBuilder.CreateIndex(
            name: "users_distinguished_name",
            schema: "user",
            table: "users",
            column: "distinguished_name");

        migrationBuilder.CreateIndex(
            name: "users_login",
            schema: "user",
            table: "users",
            column: "login");

        migrationBuilder.CreateIndex(
            name: "users_sequence_id",
            schema: "user",
            table: "users",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "users_when_changed",
            schema: "user",
            table: "users",
            column: "when_changed");

        migrationBuilder.CreateIndex(
            name: "vendors_name",
            schema: "hardware",
            table: "vendors",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "vendors_sequence_id",
            schema: "hardware",
            table: "vendors",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "virtualization_clusters_name",
            schema: "vm",
            table: "virtualization_clusters",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "virtualization_clusters_sequence_id",
            schema: "vm",
            table: "virtualization_clusters",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "IX_vms_backup_policy_id",
            schema: "vm",
            table: "vms",
            column: "backup_policy_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_backup_type_id",
            schema: "vm",
            table: "vms",
            column: "backup_type_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_cluster_id",
            schema: "vm",
            table: "vms",
            column: "cluster_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_function_id",
            schema: "vm",
            table: "vms",
            column: "function_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_it_system_id",
            schema: "vm",
            table: "vms",
            column: "it_system_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_os_id",
            schema: "vm",
            table: "vms",
            column: "os_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_server_id",
            schema: "vm",
            table: "vms",
            column: "server_id",
            unique: true,
            filter: "[server_id] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_vms_type_id",
            schema: "vm",
            table: "vms",
            column: "type_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_usage_id",
            schema: "vm",
            table: "vms",
            column: "usage_id");

        migrationBuilder.CreateIndex(
            name: "IX_vms_virtualization_cluster_id",
            schema: "vm",
            table: "vms",
            column: "virtualization_cluster_id");

        migrationBuilder.CreateIndex(
            name: "vms_cpu",
            schema: "vm",
            table: "vms",
            column: "cpu");

        migrationBuilder.CreateIndex(
            name: "vms_create_utc",
            schema: "vm",
            table: "vms",
            column: "create_utc");

        migrationBuilder.CreateIndex(
            name: "vms_name",
            schema: "vm",
            table: "vms",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "vms_on",
            schema: "vm",
            table: "vms",
            column: "on");

        migrationBuilder.CreateIndex(
            name: "vms_ram",
            schema: "vm",
            table: "vms",
            column: "ram");

        migrationBuilder.CreateIndex(
            name: "vms_reservation",
            schema: "vm",
            table: "vms",
            column: "reservation");

        migrationBuilder.CreateIndex(
            name: "vms_sequence_id",
            schema: "vm",
            table: "vms",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);

        migrationBuilder.CreateIndex(
            name: "vms_update_utc",
            schema: "vm",
            table: "vms",
            column: "update_utc");

        migrationBuilder.CreateIndex(
            name: "vrfs_key",
            schema: "ip",
            table: "vrfs",
            column: "key");

        migrationBuilder.CreateIndex(
            name: "vrfs_name",
            schema: "ip",
            table: "vrfs",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "vrfs_sequence_id",
            schema: "ip",
            table: "vrfs",
            column: "sequence_id",
            unique: true)
            .Annotation("SqlServer:Clustered", true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "accesses",
            schema: "role")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_accesses")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "actions",
            schema: "ticket");

        migrationBuilder.DropTable(
            name: "administrators",
            schema: "it_system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_administrators")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "admins",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_admins")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "aliases",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_aliases")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "api_log",
            schema: "system");

        migrationBuilder.DropTable(
            name: "approvals",
            schema: "ticket")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_approvals")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ticket")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "architects",
            schema: "it_system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_architects")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "child_groups",
            schema: "team");

        migrationBuilder.DropTable(
            name: "defaults",
            schema: "system");

        migrationBuilder.DropTable(
            name: "disks",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_disks")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "dns_names",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_dns_names")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "exploitation_persons",
            schema: "it_system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_exploitation_persons")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "external_ips",
            schema: "rule")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_external_ips")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "feedbacks",
            schema: "system");

        migrationBuilder.DropTable(
            name: "field_settings",
            schema: "system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_field_settings")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "history_values",
            schema: "history");

        migrationBuilder.DropTable(
            name: "lun_clusters",
            schema: "shd")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_lun_clusters")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "net_object_subnets",
            schema: "rule")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_net_object_subnets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "owners",
            schema: "it_system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_owners")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "owners",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_owners")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "server_nets",
            schema: "rule")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_server_nets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "services",
            schema: "role")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_services")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "software",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_software")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "statuses",
            schema: "ticket");

        migrationBuilder.DropTable(
            name: "teams",
            schema: "it_system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_teams")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "teams",
            schema: "role")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_teams")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "user_net_accesses",
            schema: "rule")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_user_net_accesses")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "user_settings",
            schema: "user");

        migrationBuilder.DropTable(
            name: "users",
            schema: "role")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_users")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "users",
            schema: "team")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_users")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "team")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "worker_state",
            schema: "system");

        migrationBuilder.DropTable(
            name: "groups",
            schema: "team");

        migrationBuilder.DropTable(
            name: "external_nets",
            schema: "rule")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_external_nets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "histories",
            schema: "history");

        migrationBuilder.DropTable(
            name: "luns",
            schema: "shd")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_luns")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "subnets",
            schema: "ip")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_subnets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "net_objects",
            schema: "rule")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_net_objects")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "user_nets",
            schema: "rule")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_user_nets")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "rule")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "role")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_roles")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "role")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "ips",
            schema: "ip")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_ips")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "services",
            schema: "service")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_services")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "service")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "vrfs",
            schema: "ip")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_vrfs")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "groups",
            schema: "group");

        migrationBuilder.DropTable(
            name: "backups",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_backups")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "others",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_others")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "sans",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_sans")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "shds",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_shds")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "tickets",
            schema: "ticket");

        migrationBuilder.DropTable(
            name: "types",
            schema: "ip")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ip")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "vms",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_vms")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "disk_types",
            schema: "shd")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_disk_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "raid_types",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_raid_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "tiers",
            schema: "shd")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_tiers")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "shd")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "types",
            schema: "ticket")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "ticket")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "users",
            schema: "user");

        migrationBuilder.DropTable(
            name: "policies",
            schema: "backup")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_policies")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "backup")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "types",
            schema: "backup")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "backup")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "clusters",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_clusters")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "functions",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_functions")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "servers",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_servers")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "types",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "usages",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_usages")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "cluster_methods",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_cluster_methods")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "it_systems",
            schema: "it_system")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_it_systems")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "it_system")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "cpu_types",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_cpu_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "hardware",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_hardware")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "os",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_os")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "ram_types",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_ram_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "virtualization_clusters",
            schema: "vm")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_virtualization_clusters")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "vm")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "models",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_models")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "agreements",
            schema: "agreement")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_agreements")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "sites",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_sites")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "support_types",
            schema: "agreement")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_support_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "usage_types",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_usage_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "types",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "vendors",
            schema: "hardware")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_vendors")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "hardware")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "contragents",
            schema: "agreement")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_contragents")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "teams",
            schema: "team")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_teams")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "team")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "types",
            schema: "agreement")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "agreement")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");

        migrationBuilder.DropTable(
            name: "site_types",
            schema: "handbook")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "history_site_types")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "handbook")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "period_end")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "period_start");
    }
}
