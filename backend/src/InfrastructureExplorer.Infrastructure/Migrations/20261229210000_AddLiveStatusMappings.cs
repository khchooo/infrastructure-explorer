using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261229210000_AddLiveStatusMappings")]
public sealed class AddLiveStatusMappings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        CREATE TABLE monitoring_check_mappings (
            id uuid PRIMARY KEY,
            object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            source_name varchar(120) NOT NULL,
            external_check_id varchar(120) NOT NULL,
            check_display_name varchar(200) NOT NULL,
            freshness_ttl_seconds integer NOT NULL DEFAULT 300 CHECK (freshness_ttl_seconds > 0),
            is_enabled boolean NOT NULL DEFAULT true,
            created_by varchar(120) NOT NULL,
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_at_utc timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT uq_monitoring_mapping_object_check UNIQUE (object_id, source_name, external_check_id)
        );
        CREATE INDEX ix_monitoring_mappings_object ON monitoring_check_mappings (object_id);
        CREATE INDEX ix_monitoring_mappings_check ON monitoring_check_mappings (external_check_id);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE monitoring_check_mappings;
        """);
}
