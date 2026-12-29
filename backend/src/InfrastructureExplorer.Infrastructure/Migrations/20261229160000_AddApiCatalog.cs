using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261229160000_AddApiCatalog")]
public sealed class AddApiCatalog : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        CREATE TABLE api_contracts (
            id uuid PRIMARY KEY,
            api_key varchar(64) NOT NULL UNIQUE,
            name varchar(200) NOT NULL,
            protocol varchar(40) NOT NULL,
            contract_version varchar(32) NOT NULL,
            endpoint_pattern varchar(240) NOT NULL,
            auth_scheme varchar(80) NOT NULL,
            description text NOT NULL DEFAULT '',
            owner_team varchar(120) NOT NULL,
            workspace_id uuid NOT NULL REFERENCES workspaces ("Id"),
            provider_object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            classification varchar(32) NOT NULL DEFAULT 'Internal',
            lifecycle varchar(32) NOT NULL DEFAULT 'Active',
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_at_utc timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX ix_api_contracts_provider ON api_contracts (provider_object_id);
        CREATE INDEX ix_api_contracts_workspace ON api_contracts (workspace_id);

        CREATE TABLE api_contract_consumers (
            api_contract_id uuid NOT NULL REFERENCES api_contracts (id),
            consumer_object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            usage_purpose varchar(240) NOT NULL DEFAULT '',
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            PRIMARY KEY (api_contract_id, consumer_object_id)
        );
        CREATE INDEX ix_api_contract_consumers_object ON api_contract_consumers (consumer_object_id);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE api_contract_consumers;
        DROP TABLE api_contracts;
        """);
}
