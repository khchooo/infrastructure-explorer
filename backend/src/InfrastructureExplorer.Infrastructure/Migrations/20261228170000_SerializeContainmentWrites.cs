using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261228170000_SerializeContainmentWrites")]
public sealed class SerializeContainmentWrites : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(
            """
            CREATE TABLE catalog_hierarchy_write_lock (
                singleton boolean PRIMARY KEY CHECK (singleton),
                version bigint NOT NULL
            );
            INSERT INTO catalog_hierarchy_write_lock VALUES (true, 0);

            CREATE FUNCTION fn_lock_catalog_hierarchy_write() RETURNS trigger AS $$
            BEGIN
                -- Write the guard row so a transaction with a stale snapshot cannot
                -- validate against a version of the hierarchy that no longer exists.
                UPDATE catalog_hierarchy_write_lock SET version = version + 1 WHERE singleton;
                RETURN NEW;
            END;
            $$ LANGUAGE plpgsql;

            -- PostgreSQL runs same-kind triggers in name order, so guard before cycle validation.
            CREATE TRIGGER trg_lock_catalog_hierarchy_write
            BEFORE INSERT OR UPDATE OF "ParentObjectId" ON catalog_objects
            FOR EACH ROW WHEN (NEW."ParentObjectId" IS NOT NULL)
            EXECUTE FUNCTION fn_lock_catalog_hierarchy_write();
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(
            """
            DROP TRIGGER trg_lock_catalog_hierarchy_write ON catalog_objects;
            DROP FUNCTION fn_lock_catalog_hierarchy_write();
            DROP TABLE catalog_hierarchy_write_lock;
            """);
}
