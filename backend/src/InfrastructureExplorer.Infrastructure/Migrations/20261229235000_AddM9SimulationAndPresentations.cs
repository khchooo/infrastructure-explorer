using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261229235000_AddM9SimulationAndPresentations")]
public sealed class AddM9SimulationAndPresentations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        CREATE TABLE dependency_rules (
            id uuid PRIMARY KEY,
            workspace_id uuid NOT NULL REFERENCES workspaces ("Id"),
            dependent_object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            group_name varchar(160) NOT NULL,
            is_optional boolean NOT NULL DEFAULT false,
            quorum_mode varchar(16) NOT NULL CHECK (quorum_mode IN ('ALL', 'ANY', 'K_OF_N')),
            quorum_k integer NOT NULL DEFAULT 1 CHECK (quorum_k >= 1),
            provider_object_ids uuid[] NOT NULL,
            description varchar(1000) NOT NULL DEFAULT '',
            owner_team varchar(160) NOT NULL DEFAULT '',
            version integer NOT NULL DEFAULT 1,
            is_active boolean NOT NULL DEFAULT true,
            created_by varchar(120) NOT NULL,
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_at_utc timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT ck_dependency_rules_non_empty_providers CHECK (cardinality(provider_object_ids) >= 1)
        );
        CREATE INDEX ix_dependency_rules_dependent ON dependency_rules (dependent_object_id);
        CREATE INDEX ix_dependency_rules_workspace ON dependency_rules (workspace_id);

        CREATE TABLE simulation_scenarios (
            id uuid PRIMARY KEY,
            workspace_id uuid NOT NULL REFERENCES workspaces ("Id"),
            name varchar(200) NOT NULL,
            description varchar(1000) NOT NULL DEFAULT '',
            diagram_id uuid NULL REFERENCES builder_diagrams (id),
            pinned_release_id uuid NULL REFERENCES builder_releases (id),
            failed_object_ids uuid[] NOT NULL DEFAULT ARRAY[]::uuid[],
            unknown_object_ids uuid[] NOT NULL DEFAULT ARRAY[]::uuid[],
            assumptions_notes varchar(2000) NOT NULL DEFAULT '',
            created_by varchar(120) NOT NULL,
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_at_utc timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX ix_simulation_scenarios_workspace ON simulation_scenarios (workspace_id);

        CREATE TABLE presentations (
            id uuid PRIMARY KEY,
            workspace_id uuid NOT NULL REFERENCES workspaces ("Id"),
            title varchar(200) NOT NULL,
            description varchar(1000) NOT NULL DEFAULT '',
            is_published boolean NOT NULL DEFAULT false,
            created_by varchar(120) NOT NULL,
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_at_utc timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX ix_presentations_workspace ON presentations (workspace_id);

        CREATE TABLE presentation_slides (
            id uuid PRIMARY KEY,
            presentation_id uuid NOT NULL REFERENCES presentations (id) ON DELETE CASCADE,
            slide_order integer NOT NULL CHECK (slide_order >= 1),
            title varchar(200) NOT NULL,
            speaker_notes varchar(2000) NOT NULL DEFAULT '',
            diagram_id uuid NOT NULL REFERENCES builder_diagrams (id),
            pinned_release_id uuid NOT NULL REFERENCES builder_releases (id),
            scenario_id uuid NULL REFERENCES simulation_scenarios (id) ON DELETE SET NULL,
            highlight_object_id uuid NULL REFERENCES catalog_objects ("Id"),
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT uq_presentation_slide_order UNIQUE (presentation_id, slide_order)
        );
        CREATE INDEX ix_presentation_slides_deck ON presentation_slides (presentation_id, slide_order);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE IF EXISTS presentation_slides;
        DROP TABLE IF EXISTS presentations;
        DROP TABLE IF EXISTS simulation_scenarios;
        DROP TABLE IF EXISTS dependency_rules;
        """);
}
