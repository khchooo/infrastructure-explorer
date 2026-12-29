using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InfrastructureExplorer.Infrastructure.Migrations;

[DbContext(typeof(ExplorerDbContext))]
[Migration("20261229230000_AddM8SecurityAuditHardening")]
public sealed class AddM8SecurityAuditHardening : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        ALTER TABLE audit_events
            ADD COLUMN IF NOT EXISTS "CorrelationId" varchar(64) NOT NULL DEFAULT '',
            ADD COLUMN IF NOT EXISTS "AuthScheme" varchar(32) NOT NULL DEFAULT 'SyntheticDevAuth';

        CREATE INDEX IF NOT EXISTS ix_audit_events_action_occurred
            ON audit_events ("Action", "OccurredAtUtc" DESC);
        CREATE INDEX IF NOT EXISTS ix_audit_events_workspace_occurred
            ON audit_events ("WorkspaceId", "OccurredAtUtc" DESC);

        CREATE OR REPLACE FUNCTION fn_prevent_audit_event_mutation()
        RETURNS TRIGGER AS $$
        BEGIN
            RAISE EXCEPTION 'AUDIT_IMMUTABLE: audit_events rows cannot be updated or deleted'
                USING ERRCODE = '23514';
        END;
        $$ LANGUAGE plpgsql;

        DROP TRIGGER IF EXISTS trg_audit_events_immutable ON audit_events;
        CREATE TRIGGER trg_audit_events_immutable
        BEFORE UPDATE OR DELETE ON audit_events
        FOR EACH ROW
        EXECUTE FUNCTION fn_prevent_audit_event_mutation();

        CREATE TABLE sensitive_reveal_sessions (
            id uuid PRIMARY KEY,
            actor_id varchar(120) NOT NULL,
            granted_at_utc timestamptz NOT NULL DEFAULT now(),
            expires_at_utc timestamptz NOT NULL,
            revoked_at_utc timestamptz NULL,
            reason varchar(500) NOT NULL,
            step_up_verified boolean NOT NULL DEFAULT false,
            correlation_id varchar(64) NOT NULL DEFAULT '',
            CONSTRAINT ck_sensitive_reveal_expiry CHECK (expires_at_utc > granted_at_utc)
        );
        CREATE INDEX ix_sensitive_reveal_sessions_actor_exp
            ON sensitive_reveal_sessions (actor_id, expires_at_utc DESC);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DROP TABLE IF EXISTS sensitive_reveal_sessions;
        DROP TRIGGER IF EXISTS trg_audit_events_immutable ON audit_events;
        DROP FUNCTION IF EXISTS fn_prevent_audit_event_mutation();
        DROP INDEX IF EXISTS ix_audit_events_workspace_occurred;
        DROP INDEX IF EXISTS ix_audit_events_action_occurred;
        ALTER TABLE audit_events
            DROP COLUMN IF EXISTS "AuthScheme",
            DROP COLUMN IF EXISTS "CorrelationId";
        """);
}
