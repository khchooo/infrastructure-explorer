using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfrastructureExplorer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContainmentCycleTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE OR REPLACE FUNCTION fn_prevent_catalog_object_cycle()
                RETURNS TRIGGER AS $$
                DECLARE
                    cycle_found BOOLEAN;
                BEGIN
                    IF NEW."ParentObjectId" IS NULL THEN
                        RETURN NEW;
                    END IF;

                    IF NEW."ParentObjectId" = NEW."Id" THEN
                        RAISE EXCEPTION 'Containment cycle detected: object cannot be its own parent'
                            USING ERRCODE = '23514';
                    END IF;

                    WITH RECURSIVE ancestors AS (
                        SELECT "Id", "ParentObjectId"
                        FROM catalog_objects
                        WHERE "Id" = NEW."ParentObjectId"
                        UNION ALL
                        SELECT c."Id", c."ParentObjectId"
                        FROM catalog_objects c
                        INNER JOIN ancestors a ON c."Id" = a."ParentObjectId"
                    )
                    SELECT EXISTS (
                        SELECT 1 FROM ancestors WHERE "Id" = NEW."Id"
                    ) INTO cycle_found;

                    IF cycle_found THEN
                        RAISE EXCEPTION 'Containment cycle detected in catalog_objects hierarchy'
                            USING ERRCODE = '23514';
                    END IF;

                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;

                DROP TRIGGER IF EXISTS trg_prevent_catalog_object_cycle ON catalog_objects;

                CREATE TRIGGER trg_prevent_catalog_object_cycle
                BEFORE INSERT OR UPDATE OF "ParentObjectId" ON catalog_objects
                FOR EACH ROW
                EXECUTE FUNCTION fn_prevent_catalog_object_cycle();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER IF EXISTS trg_prevent_catalog_object_cycle ON catalog_objects;
                DROP FUNCTION IF EXISTS fn_prevent_catalog_object_cycle();
                """);
        }
    }
}
