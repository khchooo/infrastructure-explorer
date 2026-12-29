using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261229190000_AddJiraIntegrations")]
public sealed class AddJiraIntegrations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        CREATE TABLE external_sync_runs (
            id uuid PRIMARY KEY,
            connector_key varchar(40) NOT NULL,
            instance_id varchar(80) NOT NULL,
            scenario_key varchar(40) NOT NULL DEFAULT 'baseline',
            is_dry_run boolean NOT NULL DEFAULT false,
            status varchar(24) NOT NULL,
            records_seen integer NOT NULL DEFAULT 0,
            records_upserted integer NOT NULL DEFAULT 0,
            records_unmapped integer NOT NULL DEFAULT 0,
            records_conflicted integer NOT NULL DEFAULT 0,
            error_summary text NOT NULL DEFAULT '',
            started_at_utc timestamptz NOT NULL,
            completed_at_utc timestamptz NOT NULL,
            triggered_by varchar(120) NOT NULL
        );
        CREATE INDEX ix_external_sync_runs_connector_completed
            ON external_sync_runs (connector_key, completed_at_utc DESC);

        CREATE TABLE jira_asset_mappings (
            id uuid PRIMARY KEY,
            jira_instance_id varchar(80) NOT NULL,
            external_asset_id varchar(80) NOT NULL,
            external_asset_key varchar(64) NOT NULL,
            asset_type varchar(80) NOT NULL,
            display_name varchar(200) NOT NULL,
            external_owner varchar(160) NOT NULL DEFAULT '',
            external_status varchar(64) NOT NULL DEFAULT '',
            external_attributes_json jsonb NOT NULL DEFAULT '{}'::jsonb,
            canonical_object_id uuid NULL REFERENCES catalog_objects ("Id"),
            workspace_id uuid NULL REFERENCES workspaces ("Id"),
            mapping_status varchar(32) NOT NULL,
            conflict_notes text NOT NULL DEFAULT '',
            classification varchar(32) NOT NULL DEFAULT 'Internal',
            source_updated_at_utc timestamptz NOT NULL,
            last_synced_at_utc timestamptz NOT NULL,
            is_stale boolean NOT NULL DEFAULT false,
            CONSTRAINT uq_jira_asset_instance_id UNIQUE (jira_instance_id, external_asset_id)
        );
        CREATE INDEX ix_jira_asset_mappings_object ON jira_asset_mappings (canonical_object_id);
        CREATE INDEX ix_jira_asset_mappings_status ON jira_asset_mappings (mapping_status);

        CREATE TABLE jira_tech_debt_items (
            id uuid PRIMARY KEY,
            jira_instance_id varchar(80) NOT NULL,
            jira_issue_id varchar(80) NOT NULL,
            jira_issue_key varchar(64) NOT NULL,
            jira_project_key varchar(32) NOT NULL,
            issue_type varchar(64) NOT NULL DEFAULT 'Technical Debt',
            summary varchar(240) NOT NULL,
            category varchar(64) NOT NULL,
            severity varchar(24) NOT NULL,
            lifecycle_status varchar(32) NOT NULL,
            business_impact varchar(320) NOT NULL DEFAULT '',
            owner_team varchar(160) NOT NULL DEFAULT '',
            classification varchar(32) NOT NULL DEFAULT 'Internal',
            workspace_id uuid NULL REFERENCES workspaces ("Id"),
            target_date_utc timestamptz NULL,
            review_date_utc timestamptz NULL,
            validation_evidence text NOT NULL DEFAULT '',
            remediation_tasks_json jsonb NOT NULL DEFAULT '[]'::jsonb,
            principal_estimate numeric(14,2) NULL,
            recurring_interest numeric(14,2) NULL,
            cost_of_delay numeric(14,2) NULL,
            cost_currency varchar(16) NOT NULL DEFAULT 'USD',
            cost_period varchar(32) NOT NULL DEFAULT 'Monthly',
            cost_assumptions varchar(320) NOT NULL DEFAULT '',
            is_unmapped boolean NOT NULL DEFAULT false,
            source_created_at_utc timestamptz NOT NULL,
            source_updated_at_utc timestamptz NOT NULL,
            last_synced_at_utc timestamptz NOT NULL,
            is_stale boolean NOT NULL DEFAULT false,
            CONSTRAINT uq_jira_debt_instance_issue UNIQUE (jira_instance_id, jira_issue_id)
        );
        CREATE INDEX ix_jira_tech_debt_status ON jira_tech_debt_items (lifecycle_status, severity);
        CREATE INDEX ix_jira_tech_debt_workspace ON jira_tech_debt_items (workspace_id);

        CREATE TABLE jira_tech_debt_object_links (
            debt_item_id uuid NOT NULL REFERENCES jira_tech_debt_items (id) ON DELETE CASCADE,
            object_id uuid NOT NULL REFERENCES catalog_objects ("Id"),
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            PRIMARY KEY (debt_item_id, object_id)
        );
        CREATE INDEX ix_jira_debt_links_object ON jira_tech_debt_object_links (object_id);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE jira_tech_debt_object_links;
        DROP TABLE jira_tech_debt_items;
        DROP TABLE jira_asset_mappings;
        DROP TABLE external_sync_runs;
        """);
}
