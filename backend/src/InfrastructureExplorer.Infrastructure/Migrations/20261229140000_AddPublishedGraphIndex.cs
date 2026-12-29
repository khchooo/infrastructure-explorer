using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261229140000_AddPublishedGraphIndex")]
public sealed class AddPublishedGraphIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        CREATE TABLE published_diagram_nodes (
            diagram_id uuid NOT NULL REFERENCES builder_diagrams (id),
            release_id uuid NOT NULL REFERENCES builder_releases (id),
            release_version integer NOT NULL,
            workspace_id uuid NOT NULL REFERENCES workspaces ("Id"),
            object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            snapshot_classification integer NOT NULL,
            PRIMARY KEY (diagram_id, object_id)
        );
        CREATE INDEX ix_published_diagram_nodes_object ON published_diagram_nodes (object_id);
        CREATE INDEX ix_published_diagram_nodes_workspace ON published_diagram_nodes (workspace_id);

        CREATE TABLE published_diagram_edges (
            diagram_id uuid NOT NULL REFERENCES builder_diagrams (id),
            release_id uuid NOT NULL REFERENCES builder_releases (id),
            release_version integer NOT NULL,
            published_at timestamptz NOT NULL,
            workspace_id uuid NOT NULL REFERENCES workspaces ("Id"),
            relationship_id uuid NOT NULL REFERENCES catalog_relationships ("Id"),
            source_object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            target_object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            flow_style varchar(16) NOT NULL,
            snapshot_classification integer NOT NULL,
            PRIMARY KEY (diagram_id, relationship_id)
        );
        CREATE INDEX ix_published_diagram_edges_source ON published_diagram_edges (source_object_id);
        CREATE INDEX ix_published_diagram_edges_target ON published_diagram_edges (target_object_id);
        CREATE INDEX ix_published_diagram_edges_relationship ON published_diagram_edges (relationship_id);
        CREATE INDEX ix_published_diagram_edges_workspace ON published_diagram_edges (workspace_id);

        INSERT INTO published_diagram_nodes (
            diagram_id, release_id, release_version, workspace_id, object_id, snapshot_classification)
        SELECT d.id, r.id, r.version, d.workspace_id,
            (node->>'objectId')::uuid,
            (node->>'classification')::integer
        FROM builder_diagrams d
        INNER JOIN builder_releases r ON r.id = d.active_release
        CROSS JOIN LATERAL jsonb_array_elements(r.snapshot->'nodes') AS node
        ON CONFLICT (diagram_id, object_id) DO NOTHING;

        INSERT INTO published_diagram_edges (
            diagram_id, release_id, release_version, published_at, workspace_id,
            relationship_id, source_object_id, target_object_id, flow_style, snapshot_classification)
        SELECT d.id, r.id, r.version, r.published_at, d.workspace_id,
            (edge->>'relationshipId')::uuid,
            (edge->>'sourceId')::uuid,
            (edge->>'targetId')::uuid,
            edge->>'style',
            (edge->>'classification')::integer
        FROM builder_diagrams d
        INNER JOIN builder_releases r ON r.id = d.active_release
        CROSS JOIN LATERAL jsonb_array_elements(r.snapshot->'edges') AS edge
        ON CONFLICT (diagram_id, relationship_id) DO NOTHING;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE published_diagram_edges;
        DROP TABLE published_diagram_nodes;
        """);
}
