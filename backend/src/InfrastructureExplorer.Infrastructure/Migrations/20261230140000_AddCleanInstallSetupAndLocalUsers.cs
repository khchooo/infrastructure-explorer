using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261230140000_AddCleanInstallSetupAndLocalUsers")]
public sealed class AddCleanInstallSetupAndLocalUsers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        CREATE TABLE system_settings (
            id integer PRIMARY KEY CHECK (id = 1),
            organization_name varchar(160) NOT NULL DEFAULT '',
            default_language varchar(8) NOT NULL DEFAULT 'en' CHECK (default_language IN ('en', 'hy', 'ru')),
            timezone varchar(64) NOT NULL DEFAULT 'UTC',
            default_workspace_id uuid NULL REFERENCES workspaces ("Id"),
            setup_completed boolean NOT NULL DEFAULT false,
            setup_completed_at_utc timestamptz NULL,
            setup_completed_by varchar(120) NULL,
            install_token_hash varchar(128) NULL,
            updated_at_utc timestamptz NOT NULL DEFAULT now()
        );

        CREATE TABLE local_users (
            id uuid PRIMARY KEY,
            username varchar(100) NOT NULL UNIQUE,
            display_name varchar(160) NOT NULL,
            email varchar(200) NOT NULL DEFAULT '',
            password_hash text NOT NULL,
            system_role varchar(64) NOT NULL DEFAULT 'Viewer'
                CHECK (system_role IN (
                    'SystemAdministrator',
                    'InfrastructureArchitect',
                    'InfrastructureEngineer',
                    'IntegrationAdministrator',
                    'SecurityReviewer',
                    'Viewer'
                )),
            is_emergency_admin boolean NOT NULL DEFAULT false,
            is_active boolean NOT NULL DEFAULT true,
            created_at_utc timestamptz NOT NULL DEFAULT now(),
            updated_at_utc timestamptz NOT NULL DEFAULT now(),
            last_login_at_utc timestamptz NULL
        );

        CREATE TABLE local_user_sessions (
            id uuid PRIMARY KEY,
            user_id uuid NOT NULL REFERENCES local_users (id) ON DELETE CASCADE,
            token_hash varchar(128) NOT NULL UNIQUE,
            expires_at_utc timestamptz NOT NULL,
            revoked_at_utc timestamptz NULL,
            created_at_utc timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX ix_local_user_sessions_user ON local_user_sessions (user_id);
        CREATE INDEX ix_local_user_sessions_expires ON local_user_sessions (expires_at_utc);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE IF EXISTS local_user_sessions;
        DROP TABLE IF EXISTS local_users;
        DROP TABLE IF EXISTS system_settings;
        """);
}
