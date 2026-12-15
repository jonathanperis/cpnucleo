using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Infrastructure.Migrations;

/// <summary>
/// Additive runtime-performance indexes and sharded exact active-row counters:
/// <list type="bullet">
/// <item>Partial B-tree sort indexes <c>(col, "Id") WHERE "Active"</c> for alphabetical sorting and WebClient relation pickers (GIN trigram indexes only accelerate <c>ILIKE</c>, not <c>ORDER BY</c>).</item>
/// <item>Composite partial indexes for the Calendar/My Work (<c>Appointments(UserId, KeepDate, Id)</c>) and Board (<c>Assignments(ProjectId, EndDate, Id)</c>) hot paths.</item>
/// <item>Leading <c>SessionId</c> index on <c>IdentityPersistedGrants</c> for sign-out/replay grant revocation.</item>
/// <item>Sharded <c>ActiveRowCounts</c> table (16 shards per entity table) maintained transactionally by statement-level transition-table triggers so unfiltered full-access lists obtain exact <c>TotalCount</c> in O(1) instead of scanning 360k–490k index entries.</item>
/// </list>
/// </summary>
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261215000100_PerformanceIndexesAndRowCounts")]
public sealed class PerformanceIndexesAndRowCounts : Migration
{
    public const int ShardCount = 16;

    public static readonly string[] EntityTables =
    [
        "Organizations", "Projects", "Workflows", "AssignmentTypes", "Impediments", "Users",
        "Assignments", "Appointments", "AssignmentImpediments", "UserAssignments", "UserProjects"
    ];

    public static string InsertTriggerName(string table) => $"{table}_ActiveRowCount_Insert";
    public static string UpdateTriggerName(string table) => $"{table}_ActiveRowCount_Update";
    public static string DeleteTriggerName(string table) => $"{table}_ActiveRowCount_Delete";
    public static string TruncateTriggerName(string table) => $"{table}_ActiveRowCount_Truncate";

    private static readonly (string Name, string Table, string Columns, bool PartialActive)[] Indexes =
    [
        // Alphabetical sort / relation picker partial B-tree indexes
        ("IX_Assignments_Name_Id_Active", "Assignments", """ "Name", "Id" """, true),
        ("IX_Projects_Name_Id_Active", "Projects", """ "Name", "Id" """, true),
        ("IX_Users_Name_Id_Active", "Users", """ "Name", "Id" """, true),
        ("IX_Organizations_Name_Id_Active", "Organizations", """ "Name", "Id" """, true),
        ("IX_Workflows_Name_Id_Active", "Workflows", """ "Name", "Id" """, true),
        ("IX_Impediments_Name_Id_Active", "Impediments", """ "Name", "Id" """, true),
        ("IX_AssignmentTypes_Name_Id_Active", "AssignmentTypes", """ "Name", "Id" """, true),
        ("IX_Appointments_Description_Id_Active", "Appointments", """ "Description", "Id" """, true),
        ("IX_AssignmentImpediments_Description_Id_Active", "AssignmentImpediments", """ "Description", "Id" """, true),
        ("IX_Workflows_Order_Id_Active", "Workflows", """ "Order", "Id" """, true),

        // Composite filter + sort indexes for Calendar/My Work and Board views
        ("IX_Appointments_UserId_KeepDate_Id_Active", "Appointments", """ "UserId", "KeepDate", "Id" """, true),
        ("IX_Assignments_ProjectId_EndDate_Id_Active", "Assignments", """ "ProjectId", "EndDate", "Id" """, true),

        // Session revocation lookup on IdentityPersistedGrants
        ("IX_IdentityPersistedGrants_SessionId", "IdentityPersistedGrants", """ "SessionId" """, false)
    ];

    public static string SyncActiveRowCountsSql()
    {
        var updates = string.Join('\n', EntityTables.Select(table => $"""
            UPDATE "ActiveRowCounts"
            SET "ActiveCount" = (SELECT count(*) FROM "{table}" WHERE "Active")
            WHERE "TableName" = '{table}' AND "ShardId" = 0;
            """));

        return $"""
            UPDATE "ActiveRowCounts" SET "ActiveCount" = 0;
            {updates}
            """;
    }

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var (name, table, columns, partialActive) in Indexes)
        {
            var filter = partialActive ? """ WHERE "Active" """ : string.Empty;
            migrationBuilder.Sql($"""CREATE INDEX "{name}" ON "{table}" ({columns.Trim()}){filter};""");
        }

        // Sharded active-row counter table (individual shards may go negative across backends; SUM across all 16 shards is always exact).
        var tableArray = string.Join(", ", EntityTables.Select(t => $"'{t}'"));
        migrationBuilder.Sql($"""
            CREATE TABLE "ActiveRowCounts" (
                "TableName" text NOT NULL,
                "ShardId" smallint NOT NULL,
                "ActiveCount" bigint NOT NULL DEFAULT 0,
                CONSTRAINT "PK_ActiveRowCounts" PRIMARY KEY ("TableName", "ShardId")
            );

            INSERT INTO "ActiveRowCounts" ("TableName", "ShardId", "ActiveCount")
            SELECT t.name, s.shard::smallint, 0
            FROM unnest(ARRAY[{tableArray}]) AS t(name)
            CROSS JOIN generate_series(0, {ShardCount - 1}) AS s(shard);

            CREATE FUNCTION cpnucleo_active_count_insert() RETURNS trigger LANGUAGE plpgsql AS $body$
            DECLARE
                delta bigint;
            BEGIN
                SELECT count(*) INTO delta FROM new_rows WHERE "Active";
                IF delta <> 0 THEN
                    UPDATE "ActiveRowCounts"
                    SET "ActiveCount" = "ActiveCount" + delta
                    WHERE "TableName" = TG_TABLE_NAME AND "ShardId" = (pg_backend_pid() & {ShardCount - 1})::smallint;
                END IF;
                RETURN NULL;
            END;
            $body$;

            CREATE FUNCTION cpnucleo_active_count_update() RETURNS trigger LANGUAGE plpgsql AS $body$
            DECLARE
                delta bigint;
            BEGIN
                SELECT (SELECT count(*) FROM new_rows WHERE "Active")
                     - (SELECT count(*) FROM old_rows WHERE "Active")
                INTO delta;
                IF delta <> 0 THEN
                    UPDATE "ActiveRowCounts"
                    SET "ActiveCount" = "ActiveCount" + delta
                    WHERE "TableName" = TG_TABLE_NAME AND "ShardId" = (pg_backend_pid() & {ShardCount - 1})::smallint;
                END IF;
                RETURN NULL;
            END;
            $body$;

            CREATE FUNCTION cpnucleo_active_count_delete() RETURNS trigger LANGUAGE plpgsql AS $body$
            DECLARE
                delta bigint;
            BEGIN
                SELECT count(*) INTO delta FROM old_rows WHERE "Active";
                IF delta <> 0 THEN
                    UPDATE "ActiveRowCounts"
                    SET "ActiveCount" = "ActiveCount" - delta
                    WHERE "TableName" = TG_TABLE_NAME AND "ShardId" = (pg_backend_pid() & {ShardCount - 1})::smallint;
                END IF;
                RETURN NULL;
            END;
            $body$;

            CREATE FUNCTION cpnucleo_active_count_truncate() RETURNS trigger LANGUAGE plpgsql AS $body$
            BEGIN
                UPDATE "ActiveRowCounts"
                SET "ActiveCount" = 0
                WHERE "TableName" = TG_TABLE_NAME;
                RETURN NULL;
            END;
            $body$;
            """);

        foreach (var table in EntityTables)
        {
            migrationBuilder.Sql($"""
                CREATE TRIGGER "{InsertTriggerName(table)}" AFTER INSERT ON "{table}"
                    REFERENCING NEW TABLE AS new_rows
                    FOR EACH STATEMENT EXECUTE FUNCTION cpnucleo_active_count_insert();

                CREATE TRIGGER "{UpdateTriggerName(table)}" AFTER UPDATE ON "{table}"
                    REFERENCING OLD TABLE AS old_rows NEW TABLE AS new_rows
                    FOR EACH STATEMENT EXECUTE FUNCTION cpnucleo_active_count_update();

                CREATE TRIGGER "{DeleteTriggerName(table)}" AFTER DELETE ON "{table}"
                    REFERENCING OLD TABLE AS old_rows
                    FOR EACH STATEMENT EXECUTE FUNCTION cpnucleo_active_count_delete();

                CREATE TRIGGER "{TruncateTriggerName(table)}" AFTER TRUNCATE ON "{table}"
                    FOR EACH STATEMENT EXECUTE FUNCTION cpnucleo_active_count_truncate();
                """);
        }

        // Seed shard 0 with exact counts after triggers are attached (inside the migration transaction).
        migrationBuilder.Sql(SyncActiveRowCountsSql());
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in EntityTables)
        {
            migrationBuilder.Sql($"""
                DROP TRIGGER "{TruncateTriggerName(table)}" ON "{table}";
                DROP TRIGGER "{DeleteTriggerName(table)}" ON "{table}";
                DROP TRIGGER "{UpdateTriggerName(table)}" ON "{table}";
                DROP TRIGGER "{InsertTriggerName(table)}" ON "{table}";
                """);
        }

        migrationBuilder.Sql("""
            DROP FUNCTION cpnucleo_active_count_truncate();
            DROP FUNCTION cpnucleo_active_count_delete();
            DROP FUNCTION cpnucleo_active_count_update();
            DROP FUNCTION cpnucleo_active_count_insert();
            DROP TABLE "ActiveRowCounts";
            """);

        foreach (var (name, _, _, _) in Indexes.Reverse())
        {
            migrationBuilder.Sql($"""DROP INDEX "{name}";""");
        }
    }
}
