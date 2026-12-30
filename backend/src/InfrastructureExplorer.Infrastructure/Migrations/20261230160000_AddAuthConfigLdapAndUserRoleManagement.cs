using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261230160000_AddAuthConfigLdapAndUserRoleManagement")]
public sealed class AddAuthConfigLdapAndUserRoleManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        ALTER TABLE local_users
            ADD COLUMN IF NOT EXISTS auth_source varchar(24) NOT NULL DEFAULT 'Local'
                CHECK (auth_source IN ('Local', 'LDAP')),
            ADD COLUMN IF NOT EXISTS external_dn varchar(512) NULL,
            ADD COLUMN IF NOT EXISTS ldap_groups_json jsonb NOT NULL DEFAULT '[]'::jsonb,
            ADD COLUMN IF NOT EXISTS workspace_overrides_json jsonb NOT NULL DEFAULT '[]'::jsonb;

        CREATE TABLE auth_method_settings (
            id integer PRIMARY KEY CHECK (id = 1),
            local_accounts_enabled boolean NOT NULL DEFAULT true,
            ldap_enabled boolean NOT NULL DEFAULT false,
            oidc_enabled boolean NOT NULL DEFAULT false,
            oidc_authority varchar(300) NOT NULL DEFAULT '',
            oidc_audience varchar(200) NOT NULL DEFAULT '',
            oidc_require_https boolean NOT NULL DEFAULT true,
            session_ttl_hours integer NOT NULL DEFAULT 12 CHECK (session_ttl_hours BETWEEN 1 AND 72),
            updated_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_by varchar(120) NULL
        );

        CREATE TABLE ldap_configurations (
            id integer PRIMARY KEY CHECK (id = 1),
            enabled boolean NOT NULL DEFAULT false,
            host varchar(255) NOT NULL DEFAULT '',
            port integer NOT NULL DEFAULT 636 CHECK (port BETWEEN 1 AND 65535),
            security_mode varchar(16) NOT NULL DEFAULT 'LDAPS'
                CHECK (security_mode IN ('LDAPS', 'StartTLS', 'None')),
            trusted_ca_pem text NULL,
            base_dn varchar(300) NOT NULL DEFAULT '',
            user_search_base varchar(300) NOT NULL DEFAULT '',
            group_search_base varchar(300) NOT NULL DEFAULT '',
            bind_dn varchar(300) NOT NULL DEFAULT '',
            bind_secret_protected text NULL,
            user_search_filter varchar(300) NOT NULL DEFAULT '(&(objectClass=user)(sAMAccountName={username}))',
            group_search_filter varchar(300) NOT NULL DEFAULT '(objectClass=group)',
            username_attribute varchar(80) NOT NULL DEFAULT 'sAMAccountName',
            display_name_attribute varchar(80) NOT NULL DEFAULT 'displayName',
            email_attribute varchar(80) NOT NULL DEFAULT 'mail',
            group_membership_attribute varchar(80) NOT NULL DEFAULT 'memberOf',
            allowed_groups_json jsonb NOT NULL DEFAULT '[]'::jsonb,
            connect_timeout_seconds integer NOT NULL DEFAULT 5 CHECK (connect_timeout_seconds BETWEEN 1 AND 60),
            search_timeout_seconds integer NOT NULL DEFAULT 10 CHECK (search_timeout_seconds BETWEEN 1 AND 120),
            sync_interval_minutes integer NOT NULL DEFAULT 60 CHECK (sync_interval_minutes BETWEEN 0 AND 1440),
            last_sync_at_utc timestamptz NULL,
            last_sync_status varchar(32) NULL,
            updated_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_by varchar(120) NULL
        );

        CREATE TABLE ldap_group_role_mappings (
            id uuid PRIMARY KEY,
            group_identifier varchar(300) NOT NULL,
            system_role varchar(64) NOT NULL DEFAULT 'Viewer'
                CHECK (system_role IN (
                    'SystemAdministrator',
                    'InfrastructureArchitect',
                    'InfrastructureEngineer',
                    'IntegrationAdministrator',
                    'SecurityReviewer',
                    'Viewer'
                )),
            workspace_key varchar(64) NOT NULL DEFAULT '*',
            workspace_role varchar(32) NOT NULL DEFAULT 'Viewer'
                CHECK (workspace_role IN ('Viewer', 'Editor', 'Admin')),
            clearance varchar(32) NOT NULL DEFAULT 'Internal'
                CHECK (clearance IN ('Internal', 'Restricted', 'HighlyRestricted')),
            can_reveal_sensitive boolean NOT NULL DEFAULT false,
            can_read_audit boolean NOT NULL DEFAULT false,
            can_export_sensitive boolean NOT NULL DEFAULT false,
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            created_by varchar(120) NOT NULL DEFAULT 'system'
        );
        CREATE UNIQUE INDEX ix_ldap_group_role_mappings_unique
            ON ldap_group_role_mappings (lower(group_identifier), lower(workspace_key));

        CREATE TABLE ldap_sync_runs (
            id uuid PRIMARY KEY,
            trigger_mode varchar(24) NOT NULL CHECK (trigger_mode IN ('Manual', 'Scheduled')),
            triggered_by varchar(120) NOT NULL,
            status varchar(24) NOT NULL CHECK (status IN ('Running', 'Succeeded', 'Failed')),
            users_scanned integer NOT NULL DEFAULT 0,
            users_created integer NOT NULL DEFAULT 0,
            users_updated integer NOT NULL DEFAULT 0,
            users_disabled integer NOT NULL DEFAULT 0,
            error_summary varchar(1000) NULL,
            started_at_utc timestamptz NOT NULL DEFAULT now(),
            completed_at_utc timestamptz NULL
        );
        CREATE INDEX ix_ldap_sync_runs_started ON ldap_sync_runs (started_at_utc DESC);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE IF EXISTS ldap_sync_runs;
        DROP TABLE IF EXISTS ldap_group_role_mappings;
        DROP TABLE IF EXISTS ldap_configurations;
        DROP TABLE IF EXISTS auth_method_settings;

        ALTER TABLE local_users
            DROP COLUMN IF EXISTS workspace_overrides_json,
            DROP COLUMN IF EXISTS ldap_groups_json,
            DROP COLUMN IF EXISTS external_dn,
            DROP COLUMN IF EXISTS auth_source;
        """);
}
