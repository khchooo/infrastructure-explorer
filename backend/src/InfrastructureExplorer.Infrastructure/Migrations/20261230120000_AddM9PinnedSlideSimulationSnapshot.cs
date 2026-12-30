using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261230120000_AddM9PinnedSlideSimulationSnapshot")]
public sealed class AddM9PinnedSlideSimulationSnapshot : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        ALTER TABLE presentation_slides
            ADD COLUMN IF NOT EXISTS pinned_rules_snapshot_json jsonb NULL;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        ALTER TABLE presentation_slides
            DROP COLUMN IF EXISTS pinned_rules_snapshot_json;
        """);
}
