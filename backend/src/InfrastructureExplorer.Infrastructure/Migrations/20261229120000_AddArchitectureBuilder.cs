using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261229120000_AddArchitectureBuilder")]
public sealed class AddArchitectureBuilder : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        CREATE TABLE builder_diagrams (
            id uuid PRIMARY KEY,
            workspace_id uuid NOT NULL REFERENCES workspaces ("Id"),
            title varchar(200) NOT NULL,
            four_eyes boolean NOT NULL,
            version integer NOT NULL,
            draft jsonb NOT NULL,
            last_editor varchar(120) NOT NULL,
            submitted_by varchar(120),
            approved_by varchar(120),
            approved_snapshot jsonb,
            active_release uuid
        );
        CREATE TABLE builder_releases (
            id uuid PRIMARY KEY,
            diagram_id uuid NOT NULL REFERENCES builder_diagrams (id),
            version integer NOT NULL,
            request_key uuid NOT NULL,
            publisher varchar(120) NOT NULL,
            published_at timestamptz NOT NULL DEFAULT now(),
            snapshot jsonb NOT NULL,
            UNIQUE (diagram_id, version),
            UNIQUE (diagram_id, request_key)
        );
        ALTER TABLE builder_diagrams ADD FOREIGN KEY (active_release) REFERENCES builder_releases (id);
        CREATE FUNCTION prevent_builder_release_changes() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            RAISE EXCEPTION 'Published architecture releases are immutable' USING ERRCODE = '23514';
        END;
        $$;
        CREATE TRIGGER builder_release_immutable BEFORE UPDATE OR DELETE ON builder_releases
        FOR EACH ROW EXECUTE FUNCTION prevent_builder_release_changes();
        CREATE FUNCTION prevent_retiring_placed_object() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            IF EXISTS (
                SELECT 1 FROM builder_diagrams d
                LEFT JOIN builder_releases r ON r.id = d.active_release
                WHERE d.draft->'placements' @> jsonb_build_array(jsonb_build_object('objectId', NEW."Id"))
                    OR r.snapshot->'nodes' @> jsonb_build_array(jsonb_build_object('objectId', NEW."Id"))
            ) THEN
                RAISE EXCEPTION 'Catalog object is in use by a diagram' USING ERRCODE = '23514',
                    CONSTRAINT = 'ck_builder_object_in_use';
            END IF;
            RETURN NEW;
        END;
        $$;
        CREATE TRIGGER builder_object_retirement BEFORE UPDATE OF "Lifecycle" ON catalog_objects
        FOR EACH ROW WHEN (NEW."Lifecycle" = 'Retired' AND OLD."Lifecycle" IS DISTINCT FROM NEW."Lifecycle")
        EXECUTE FUNCTION prevent_retiring_placed_object();
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TRIGGER builder_object_retirement ON catalog_objects;
        DROP FUNCTION prevent_retiring_placed_object();
        ALTER TABLE builder_diagrams DROP COLUMN active_release;
        DROP TABLE builder_releases;
        DROP TABLE builder_diagrams;
        DROP FUNCTION prevent_builder_release_changes();
        """);
}
