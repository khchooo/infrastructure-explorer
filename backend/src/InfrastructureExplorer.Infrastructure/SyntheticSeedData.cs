using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Infrastructure;

/// <summary>
/// Deterministic 100% synthetic seed data for Bambuchabank and E2E-M1-01.
/// Stable UUIDs guarantee idempotent repeatable seeding without changing canonical IDs.
/// </summary>
public static class SyntheticSeedData
{
    // Workspaces
    public static readonly Guid WsCoreId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid WsPaymentsId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    public static readonly Guid WsSecurityId = Guid.Parse("11111111-1111-1111-1111-111111111103");

    // Object Types
    public static readonly Guid TypeSystemId = Guid.Parse("12000000-0000-0000-0000-000000000001");
    public static readonly Guid TypeApplicationId = Guid.Parse("12000000-0000-0000-0000-000000000002");
    public static readonly Guid TypeServiceId = Guid.Parse("12000000-0000-0000-0000-000000000003");
    public static readonly Guid TypeDatabaseId = Guid.Parse("12000000-0000-0000-0000-000000000004");
    public static readonly Guid TypeGatewayId = Guid.Parse("12000000-0000-0000-0000-000000000005");
    public static readonly Guid TypeQueueId = Guid.Parse("12000000-0000-0000-0000-000000000006");

    // Relationship Types
    public static readonly Guid RelTypeDependsOnId = Guid.Parse("13000000-0000-0000-0000-000000000001");
    public static readonly Guid RelTypeCallsApiId = Guid.Parse("13000000-0000-0000-0000-000000000002");
    public static readonly Guid RelTypeReadsWritesId = Guid.Parse("13000000-0000-0000-0000-000000000003");
    public static readonly Guid RelTypePublishesToId = Guid.Parse("13000000-0000-0000-0000-000000000004");
    public static readonly Guid RelTypeAuthenticatesViaId = Guid.Parse("13000000-0000-0000-0000-000000000005");

    // Canonical Objects (E2E-M1-01 + reuse/denial fixtures)
    public static readonly Guid ObjSysIdentityId = Guid.Parse("22222222-2222-2222-2222-222222222201");
    public static readonly Guid ObjSvcAuthTokenId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    public static readonly Guid ObjAppDigitalBankingId = Guid.Parse("22222222-2222-2222-2222-222222222203");
    public static readonly Guid ObjAppAiAgentId = Guid.Parse("22222222-2222-2222-2222-222222222204");
    public static readonly Guid ObjSvcAiOrchestratorId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    public static readonly Guid ObjDbLedgerCoreId = Guid.Parse("22222222-2222-2222-2222-222222222206");
    public static readonly Guid ObjAppPaymentSwitchId = Guid.Parse("22222222-2222-2222-2222-222222222207");
    public static readonly Guid ObjSvcVaultHsmId = Guid.Parse("22222222-2222-2222-2222-222222222208");

    // Explicit Reuse Grants
    public static readonly Guid GrantAuthTokenToPaymentsId = Guid.Parse("33333333-3333-3333-3333-333333333301");

    // Relationships
    public static readonly Guid RelDigitalBankingAuthId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    public static readonly Guid RelAiAgentAuthId = Guid.Parse("44444444-4444-4444-4444-444444444402");
    public static readonly Guid RelPaymentSwitchAuthId = Guid.Parse("44444444-4444-4444-4444-444444444403");
    public static readonly Guid RelDigitalBankingLedgerId = Guid.Parse("44444444-4444-4444-4444-444444444404");

    // Published Walkthrough Diagrams & Releases (M4 E2E-M1-01 + Cross-Workspace Reuse + Classification Boundary)
    public static readonly Guid DiagChannelsId = Guid.Parse("55555555-5555-5555-5555-555555555501");
    public static readonly Guid DiagAiAgentId = Guid.Parse("55555555-5555-5555-5555-555555555502");
    public static readonly Guid DiagPaymentsId = Guid.Parse("55555555-5555-5555-5555-555555555503");
    public static readonly Guid DiagCoreLedgerId = Guid.Parse("55555555-5555-5555-5555-555555555504");

    public static readonly Guid RelChannelsV1Id = Guid.Parse("66666666-6666-6666-6666-666666666601");
    public static readonly Guid RelAiAgentV1Id = Guid.Parse("66666666-6666-6666-6666-666666666602");
    public static readonly Guid RelPaymentsV1Id = Guid.Parse("66666666-6666-6666-6666-666666666603");
    public static readonly Guid RelCoreLedgerV1Id = Guid.Parse("66666666-6666-6666-6666-666666666604");

    // Enterprise AI Agent Reference Product Objects (M5)
    public static readonly Guid ObjGwAiApiId = Guid.Parse("22222222-2222-2222-2222-222222222211");
    public static readonly Guid ObjSvcAiGuardrailId = Guid.Parse("22222222-2222-2222-2222-222222222212");
    public static readonly Guid ObjDbAiVectorIndexId = Guid.Parse("22222222-2222-2222-2222-222222222213");
    public static readonly Guid ObjSvcAiModelGwId = Guid.Parse("22222222-2222-2222-2222-222222222214");
    public static readonly Guid ObjDbAiAuditStoreId = Guid.Parse("22222222-2222-2222-2222-222222222215");
    public static readonly Guid ObjSvcAiToolRouterId = Guid.Parse("22222222-2222-2222-2222-222222222216");
    public static readonly Guid ObjSvcAiPromptBuilderId = Guid.Parse("22222222-2222-2222-2222-222222222217");

    // Enterprise AI Agent Internal & External Relationships (M5)
    public static readonly Guid RelAiGwOrchId = Guid.Parse("44444444-4444-4444-4444-444444444411");
    public static readonly Guid RelAiOrchGuardId = Guid.Parse("44444444-4444-4444-4444-444444444412");
    public static readonly Guid RelAiOrchVectorId = Guid.Parse("44444444-4444-4444-4444-444444444413");
    public static readonly Guid RelAiOrchModelId = Guid.Parse("44444444-4444-4444-4444-444444444414");
    public static readonly Guid RelAiGuardAuditId = Guid.Parse("44444444-4444-4444-4444-444444444415");
    public static readonly Guid RelAiToolPromptId = Guid.Parse("44444444-4444-4444-4444-444444444416");
    public static readonly Guid RelBankingAiChatId = Guid.Parse("44444444-4444-4444-4444-444444444417");

    // API Catalog Contracts (M5)
    public static readonly Guid ApiAiAssistantId = Guid.Parse("77777777-7777-7777-7777-777777777701");
    public static readonly Guid ApiAiOrchestrateId = Guid.Parse("77777777-7777-7777-7777-777777777702");
    public static readonly Guid ApiAiGuardrailCheckId = Guid.Parse("77777777-7777-7777-7777-777777777703");
    public static readonly Guid ApiAiModelInferId = Guid.Parse("77777777-7777-7777-7777-777777777704");
    public static readonly Guid ApiAiAuditIngestId = Guid.Parse("77777777-7777-7777-7777-777777777705");
    public static readonly Guid ApiOidcTokenId = Guid.Parse("77777777-7777-7777-7777-777777777706");

    // 7-Domain Synthetic Portfolio Expansion (M5B)
    public static readonly Guid DiagIdentityId = Guid.Parse("55555555-5555-5555-5555-555555555505");
    public static readonly Guid DiagDcDrId = Guid.Parse("55555555-5555-5555-5555-555555555506");
    public static readonly Guid DiagJiraDcId = Guid.Parse("55555555-5555-5555-5555-555555555507");
    public static readonly Guid RelIdentityV1Id = Guid.Parse("66666666-6666-6666-6666-666666666605");
    public static readonly Guid RelDcDrV1Id = Guid.Parse("66666666-6666-6666-6666-666666666606");
    public static readonly Guid RelJiraDcV1Id = Guid.Parse("66666666-6666-6666-6666-666666666607");

    public static readonly Guid ObjGwSsoEdgeId = Guid.Parse("22222222-2222-2222-2222-222222222221");
    public static readonly Guid ObjDbIdentityDirId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid ObjGwDrFailoverId = Guid.Parse("22222222-2222-2222-2222-222222222223");
    public static readonly Guid ObjSysDcPrimaryId = Guid.Parse("22222222-2222-2222-2222-222222222224");
    public static readonly Guid ObjSysDcStandbyId = Guid.Parse("22222222-2222-2222-2222-222222222225");
    public static readonly Guid ObjDbBackupVaultId = Guid.Parse("22222222-2222-2222-2222-222222222226");
    public static readonly Guid ObjGwEngProxyId = Guid.Parse("22222222-2222-2222-2222-222222222227");
    public static readonly Guid ObjAppJiraNode1Id = Guid.Parse("22222222-2222-2222-2222-222222222228");
    public static readonly Guid ObjAppJiraNode2Id = Guid.Parse("22222222-2222-2222-2222-222222222229");
    public static readonly Guid ObjDbJiraSharedId = Guid.Parse("22222222-2222-2222-2222-22222222222a");

    public static readonly Guid RelSsoAuthId = Guid.Parse("44444444-4444-4444-4444-444444444421");
    public static readonly Guid RelAuthDirId = Guid.Parse("44444444-4444-4444-4444-444444444422");
    public static readonly Guid RelDrPrimaryId = Guid.Parse("44444444-4444-4444-4444-444444444423");
    public static readonly Guid RelDrStandbyId = Guid.Parse("44444444-4444-4444-4444-444444444424");
    public static readonly Guid RelPrimaryBackupId = Guid.Parse("44444444-4444-4444-4444-444444444425");
    public static readonly Guid RelProxyJira1Id = Guid.Parse("44444444-4444-4444-4444-444444444426");
    public static readonly Guid RelProxyJira2Id = Guid.Parse("44444444-4444-4444-4444-444444444427");
    public static readonly Guid RelJira1DbId = Guid.Parse("44444444-4444-4444-4444-444444444428");
    public static readonly Guid RelJira2DbId = Guid.Parse("44444444-4444-4444-4444-444444444429");
    public static readonly Guid RelJira1AuthId = Guid.Parse("44444444-4444-4444-4444-44444444442a");

    private static readonly DateTime SeedTimestamp = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    public static async Task SeedAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        await UpsertWorkspacesAsync(db, ct);
        await UpsertObjectTypesAsync(db, ct);
        await UpsertRelationshipTypesAsync(db, ct);
        await db.SaveChangesAsync(ct);

        await UpsertCatalogObjectsAsync(db, ct);
        await db.SaveChangesAsync(ct);

        await UpsertReuseGrantsAsync(db, ct);
        await UpsertRelationshipsAsync(db, ct);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Initializes mandatory reference metadata (object types and relationship types) for a clean
    /// empty database without inserting any synthetic workspaces, objects, diagrams, or demo data.
    /// </summary>
    public static async Task EnsureMandatoryTypesAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        await UpsertObjectTypesAsync(db, ct);
        await UpsertRelationshipTypesAsync(db, ct);
        await db.SaveChangesAsync(ct);
        await M5cExpandedPortfolioSeed.UpsertAdditionalTypesAsync(db, ct);
    }

    public static async Task SeedEnterpriseAiAgentReferenceAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        var aiObjects = new[]
        {
            new CatalogObject
            {
                Id = ObjGwAiApiId,
                ObjectKey = "GW-AI-API",
                ObjectTypeId = TypeGatewayId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjAppAiAgentId,
                Title = "AI Agent API Gateway",
                Description = "Synthetic TLS/OIDC ingress gateway handling internal employee assistant requests.",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"layer\":\"Ingress\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAiGuardrailId,
                ObjectKey = "SVC-AI-GUARDRAIL",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjAppAiAgentId,
                Title = "Policy & PII Guardrail Service",
                Description = "Synthetic policy enforcement service validating prompt safety, classification rules, and redaction.",
                OwnerTeam = "AI Governance & Security",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"layer\":\"Policy\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjDbAiVectorIndexId,
                ObjectKey = "DB-AI-VECTOR-INDEX",
                ObjectTypeId = TypeDatabaseId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjAppAiAgentId,
                Title = "Enterprise Knowledge Vector Index",
                Description = "Synthetic pgvector knowledge index storing approved internal policy and architecture embeddings.",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"engine\":\"PostgreSQL pgvector\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAiModelGwId,
                ObjectKey = "SVC-AI-MODEL-GW",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjAppAiAgentId,
                Title = "Synthetic Model Gateway",
                Description = "Synthetic inference router enforcing model allowlists, quotas, and zero external data retention.",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"layer\":\"Inference\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjDbAiAuditStoreId,
                ObjectKey = "DB-AI-AUDIT-STORE",
                ObjectTypeId = TypeDatabaseId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjAppAiAgentId,
                Title = "AI Interaction Audit Store",
                Description = "Synthetic restricted append-only audit store recording redacted prompt, guardrail, and tool outcomes.",
                OwnerTeam = "AI Governance & Security",
                Environment = "Synthetic",
                Classification = DataClassification.Restricted,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "ai-audit-db.internal.bambuchabank.example:5432",
                SensitiveNotes = "Synthetic restricted note: immutable audit partition AI-AUD-01.",
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"retention\":\"7y-synthetic\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAiToolRouterId,
                ObjectKey = "SVC-AI-TOOL-ROUTER",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjSvcAiOrchestratorId,
                Title = "Tool Execution Router",
                Description = "Direct internal sub-service of AI Agent Orchestrator dispatching authorized read-only tool calls.",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"nestedLevel\":2,\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAiPromptBuilderId,
                ObjectKey = "SVC-AI-PROMPT-BUILDER",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjSvcAiOrchestratorId,
                Title = "Prompt Context Assembler",
                Description = "Direct internal sub-service of AI Agent Orchestrator assembling authorized context windows.",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"nestedLevel\":2,\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existingObjIds = await db.CatalogObjects.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in aiObjects)
        {
            if (!existingObjIds.Contains(item.Id))
            {
                db.CatalogObjects.Add(item);
            }
        }
        await db.SaveChangesAsync(ct);

        var aiRels = new[]
        {
            new CatalogRelationship
            {
                Id = RelAiGwOrchId,
                RelationshipKey = "REL-AI-001",
                SourceObjectId = ObjGwAiApiId,
                TargetObjectId = ObjSvcAiOrchestratorId,
                RelationshipTypeId = RelTypeCallsApiId,
                WorkspaceId = WsCoreId,
                Protocol = "gRPC",
                ChannelOrPort = "9090",
                Purpose = "Forward authenticated assistant requests to orchestrator.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAiOrchGuardId,
                RelationshipKey = "REL-AI-002",
                SourceObjectId = ObjSvcAiOrchestratorId,
                TargetObjectId = ObjSvcAiGuardrailId,
                RelationshipTypeId = RelTypeCallsApiId,
                WorkspaceId = WsCoreId,
                Protocol = "REST-HTTPS",
                ChannelOrPort = "8443",
                Purpose = "Evaluate prompt and response against synthetic banking guardrails.",
                Criticality = "Critical",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAiOrchVectorId,
                RelationshipKey = "REL-AI-003",
                SourceObjectId = ObjSvcAiOrchestratorId,
                TargetObjectId = ObjDbAiVectorIndexId,
                RelationshipTypeId = RelTypeReadsWritesId,
                WorkspaceId = WsCoreId,
                Protocol = "PostgreSQL-TLS",
                ChannelOrPort = "5432",
                Purpose = "Retrieve authorized internal knowledge embeddings.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAiOrchModelId,
                RelationshipKey = "REL-AI-004",
                SourceObjectId = ObjSvcAiOrchestratorId,
                TargetObjectId = ObjSvcAiModelGwId,
                RelationshipTypeId = RelTypeCallsApiId,
                WorkspaceId = WsCoreId,
                Protocol = "REST-HTTPS",
                ChannelOrPort = "8443",
                Purpose = "Invoke synthetic model inference gateway.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAiGuardAuditId,
                RelationshipKey = "REL-AI-005",
                SourceObjectId = ObjSvcAiGuardrailId,
                TargetObjectId = ObjDbAiAuditStoreId,
                RelationshipTypeId = RelTypeReadsWritesId,
                WorkspaceId = WsCoreId,
                Protocol = "PostgreSQL-TLS",
                ChannelOrPort = "5432",
                Purpose = "Persist restricted guardrail decision audit trail.",
                Criticality = "Critical",
                Classification = DataClassification.Restricted,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAiToolPromptId,
                RelationshipKey = "REL-AI-006",
                SourceObjectId = ObjSvcAiToolRouterId,
                TargetObjectId = ObjSvcAiPromptBuilderId,
                RelationshipTypeId = RelTypeCallsApiId,
                WorkspaceId = WsCoreId,
                Protocol = "gRPC",
                ChannelOrPort = "9091",
                Purpose = "Supply tool output snippets into prompt context assembler.",
                Criticality = "Standard",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelBankingAiChatId,
                RelationshipKey = "REL-AI-007",
                SourceObjectId = ObjAppDigitalBankingId,
                TargetObjectId = ObjAppAiAgentId,
                RelationshipTypeId = RelTypeCallsApiId,
                WorkspaceId = WsCoreId,
                Protocol = "REST-HTTPS",
                ChannelOrPort = "443",
                Purpose = "External cross-system assistant integration from Digital Banking.",
                Criticality = "Standard",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existingRelIds = await db.CatalogRelationships.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var rel in aiRels)
        {
            if (!existingRelIds.Contains(rel.Id))
            {
                db.CatalogRelationships.Add(rel);
            }
        }
        await db.SaveChangesAsync(ct);

        var apis = new (Guid Id, string Key, string Name, string Protocol, string Version, string Endpoint, string Auth, string Desc, string Owner, Guid WorkspaceId, Guid ProviderId, string Classification)[]
        {
            (ApiAiAssistantId, "API-AI-ASSISTANT", "Enterprise AI Assistant API", "REST-HTTPS", "v1.2", "/api/v1/ai-assistant/chat", "OAuth2-OIDC", "Interactive assistant chat and knowledge lookup contract exposed by Enterprise AI Agent Gateway.", "AI Platform Team", WsCoreId, ObjAppAiAgentId, "Internal"),
            (ApiAiOrchestrateId, "API-AI-ORCHESTRATE", "AI Orchestrator Execution API", "gRPC", "v1.0", "/bambucha.ai.v1.Orchestrator/Execute", "mTLS", "Internal gRPC contract coordinating tool calls, vector retrieval, and guardrail checks.", "AI Platform Team", WsCoreId, ObjSvcAiOrchestratorId, "Internal"),
            (ApiAiGuardrailCheckId, "API-AI-GUARDRAIL-CHECK", "Policy & PII Guardrail Evaluation API", "REST-HTTPS", "v1.0", "/v1/policy/evaluate", "mTLS", "Evaluates prompt/output payloads against synthetic banking policy and redaction rules.", "AI Governance & Security", WsCoreId, ObjSvcAiGuardrailId, "Internal"),
            (ApiAiModelInferId, "API-AI-MODEL-INFER", "Synthetic Model Inference API", "REST-HTTPS", "v2.0", "/v2/models/synthetic-infer", "Service-JWT", "Stateless synthetic model inference contract with allowlisted model IDs.", "AI Platform Team", WsCoreId, ObjSvcAiModelGwId, "Internal"),
            (ApiAiAuditIngestId, "API-AI-AUDIT-INGEST", "AI Audit Trail Ingest Contract", "PostgreSQL-TLS", "v1.0", "/internal/audit/ai-events", "mTLS", "Restricted append-only contract for guardrail and prompt audit events.", "AI Governance & Security", WsCoreId, ObjDbAiAuditStoreId, "Restricted"),
            (ApiOidcTokenId, "API-OIDC-TOKEN", "OIDC Token Introspection & Issuance API", "OIDC-HTTPS", "v1.0", "/oauth2/introspect", "mTLS", "Shared Bambuchabank identity token issuance and validation contract.", "Identity Platform Team", WsCoreId, ObjSvcAuthTokenId, "Internal"),
        };

        foreach (var api in apis)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO api_contracts (
                    id, api_key, name, protocol, contract_version, endpoint_pattern, auth_scheme,
                    description, owner_team, workspace_id, provider_object_id, classification, lifecycle,
                    created_at_utc, updated_at_utc)
                VALUES (
                    {api.Id}, {api.Key}, {api.Name}, {api.Protocol}, {api.Version}, {api.Endpoint}, {api.Auth},
                    {api.Desc}, {api.Owner}, {api.WorkspaceId}, {api.ProviderId}, {api.Classification}, 'Active',
                    {SeedTimestamp}, {SeedTimestamp})
                ON CONFLICT (id) DO NOTHING
                """, ct);
        }

        var consumers = new (Guid ApiId, Guid ConsumerId, string Purpose)[]
        {
            (ApiAiAssistantId, ObjAppDigitalBankingId, "Customer-service advisor assistance inside Digital Banking"),
            (ApiAiOrchestrateId, ObjGwAiApiId, "Ingress request dispatch to orchestrator"),
            (ApiAiGuardrailCheckId, ObjSvcAiOrchestratorId, "Pre- and post-inference policy validation"),
            (ApiAiModelInferId, ObjSvcAiOrchestratorId, "Synthetic LLM completion invocation"),
            (ApiAiAuditIngestId, ObjSvcAiGuardrailId, "Append redacted guardrail decision records"),
            (ApiOidcTokenId, ObjAppAiAgentId, "Validate caller OIDC tokens at AI Agent Gateway"),
            (ApiOidcTokenId, ObjAppDigitalBankingId, "Session and channel token introspection"),
            (ApiOidcTokenId, ObjAppPaymentSwitchId, "Cross-workspace token validation via GRANT-001"),
        };

        foreach (var c in consumers)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO api_contract_consumers (api_contract_id, consumer_object_id, usage_purpose, created_at_utc)
                VALUES ({c.ApiId}, {c.ConsumerId}, {c.Purpose}, {SeedTimestamp})
                ON CONFLICT (api_contract_id, consumer_object_id) DO NOTHING
                """, ct);
        }
    }

    public static async Task SeedPublishedWalkthroughDiagramsAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        var specs = new (Guid DiagramId, Guid ReleaseId, Guid WorkspaceId, string Title, string Editor, BuilderDraft Draft, BuilderGraph Snapshot)[]
        {
            (
                DiagChannelsId,
                RelChannelsV1Id,
                WsCoreId,
                "Digital Channels Architecture (DIA-CHANNELS-01)",
                "editor-core",
                new BuilderDraft(
                    [new(ObjAppDigitalBankingId, 80, 120), new(ObjSvcAuthTokenId, 420, 120)],
                    [new(RelDigitalBankingAuthId, "animated")],
                    [
                        new("zone-ch-channels", "CUSTOMER CHANNELS", 40, 60, 290, 190, "#0A64C8"),
                        new("zone-ch-identity", "SERVICE LAYER", 380, 60, 290, 190, "#6145A3"),
                    ]),
                new BuilderGraph(
                    [
                        new(ObjAppDigitalBankingId, 80, 120, "APP-DIGITAL-BANKING", "Bambucha Digital Banking", "api", 1, (int)DataClassification.Internal),
                        new(ObjSvcAuthTokenId, 420, 120, "SVC-AUTH-TOKEN", "Identity Token Service", "auth", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new(RelDigitalBankingAuthId, ObjAppDigitalBankingId, ObjSvcAuthTokenId, "Depends On", "api", "animated", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new("zone-ch-channels", "CUSTOMER CHANNELS", 40, 60, 290, 190, "#0A64C8"),
                        new("zone-ch-identity", "SERVICE LAYER", 380, 60, 290, 190, "#6145A3"),
                    ])
            ),
            (
                DiagAiAgentId,
                RelAiAgentV1Id,
                WsCoreId,
                "Enterprise AI Agent Architecture (DIA-AI-AGENT-01)",
                "editor-core",
                new BuilderDraft(
                    [new(ObjAppAiAgentId, 80, 120), new(ObjSvcAuthTokenId, 420, 120)],
                    [new(RelAiAgentAuthId, "animated")],
                    [
                        new("zone-ai-gateway", "AI PLATFORM", 40, 60, 290, 190, "#124184"),
                        new("zone-ai-identity", "IDENTITY & ACCESS", 380, 60, 290, 190, "#6145A3"),
                    ]),
                new BuilderGraph(
                    [
                        new(ObjAppAiAgentId, 80, 120, "APP-AI-AGENT", "Enterprise AI Agent Gateway", "api", 1, (int)DataClassification.Internal),
                        new(ObjSvcAuthTokenId, 420, 120, "SVC-AUTH-TOKEN", "Identity Token Service", "auth", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new(RelAiAgentAuthId, ObjAppAiAgentId, ObjSvcAuthTokenId, "Depends On", "api", "animated", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new("zone-ai-gateway", "AI PLATFORM", 40, 60, 290, 190, "#124184"),
                        new("zone-ai-identity", "IDENTITY & ACCESS", 380, 60, 290, 190, "#6145A3"),
                    ])
            ),
            (
                DiagPaymentsId,
                RelPaymentsV1Id,
                WsPaymentsId,
                "Payments Switching Architecture (DIA-PAYMENTS-01)",
                "editor-payments",
                new BuilderDraft(
                    [new(ObjAppPaymentSwitchId, 80, 120), new(ObjSvcAuthTokenId, 420, 120)],
                    [new(RelPaymentSwitchAuthId, "animated")],
                    [
                        new("zone-pay-core", "PAYMENT SWITCHING", 40, 60, 290, 190, "#087B83"),
                        new("zone-pay-auth", "SHARED IDENTITY", 380, 60, 290, 190, "#6145A3"),
                    ]),
                new BuilderGraph(
                    [
                        new(ObjAppPaymentSwitchId, 80, 120, "APP-PAYMENT-SWITCH", "Bambucha Payment Switch", "api", 1, (int)DataClassification.Internal),
                        new(ObjSvcAuthTokenId, 420, 120, "SVC-AUTH-TOKEN", "Identity Token Service", "auth", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new(RelPaymentSwitchAuthId, ObjAppPaymentSwitchId, ObjSvcAuthTokenId, "Authenticates Via", "auth", "animated", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new("zone-pay-core", "PAYMENT SWITCHING", 40, 60, 290, 190, "#087B83"),
                        new("zone-pay-auth", "SHARED IDENTITY", 380, 60, 290, 190, "#6145A3"),
                    ])
            ),
            (
                DiagCoreLedgerId,
                RelCoreLedgerV1Id,
                WsCoreId,
                "Core Ledger Data Architecture (DIA-CORE-LEDGER-01)",
                "editor-core",
                new BuilderDraft(
                    [new(ObjAppDigitalBankingId, 80, 120), new(ObjDbLedgerCoreId, 420, 120)],
                    [new(RelDigitalBankingLedgerId, "solid")],
                    [
                        new("zone-ledger-app", "CHANNELS", 40, 60, 290, 190, "#0A64C8"),
                        new("zone-ledger-db", "BACKEND SYSTEMS", 380, 60, 290, 190, "#A15C0B"),
                    ]),
                new BuilderGraph(
                    [
                        new(ObjAppDigitalBankingId, 80, 120, "APP-DIGITAL-BANKING", "Bambucha Digital Banking", "api", 1, (int)DataClassification.Internal),
                        new(ObjDbLedgerCoreId, 420, 120, "DB-LEDGER-CORE", "Core Ledger PostgreSQL Cluster", "data", 1, (int)DataClassification.Restricted),
                    ],
                    [
                        new(RelDigitalBankingLedgerId, ObjAppDigitalBankingId, ObjDbLedgerCoreId, "Reads / Writes", "data", "solid", 1, (int)DataClassification.Restricted),
                    ],
                    [
                        new("zone-ledger-app", "CHANNELS", 40, 60, 290, 190, "#0A64C8"),
                        new("zone-ledger-db", "BACKEND SYSTEMS", 380, 60, 290, 190, "#A15C0B"),
                    ])
            ),
        };

        await UpsertPublishedDiagramsAsync(db, specs, ct);
    }

    /// <summary>
    /// Idempotently seeds the 3 additional synthetic portfolio domains (Identity &amp; Access,
    /// Data Center &amp; DR, and Jira Data Center) to complete the 7-domain portfolio walkthrough.
    /// </summary>
    public static async Task SeedPortfolioDomainsAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        var objects = new[]
        {
            new CatalogObject
            {
                Id = ObjGwSsoEdgeId,
                ObjectKey = "GW-SSO-EDGE",
                ObjectTypeId = TypeGatewayId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjSysIdentityId,
                Title = "Enterprise SSO Edge Gateway",
                Description = "Synthetic OIDC/SAML ingress reverse proxy terminating workforce and channel authentication.",
                OwnerTeam = "Identity Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"identity\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjDbIdentityDirId,
                ObjectKey = "DB-IDENTITY-DIR",
                ObjectTypeId = TypeDatabaseId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjSysIdentityId,
                Title = "Enterprise Directory Store",
                Description = "Synthetic read-replicated directory and realm store backing identity token issuance.",
                OwnerTeam = "Identity Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"identity\",\"protocol\":\"LDAPS\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjGwDrFailoverId,
                ObjectKey = "GW-DR-FAILOVER",
                ObjectTypeId = TypeGatewayId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Global Traffic Failover Gateway",
                Description = "Synthetic active/standby routing gateway coordinating planned DC-to-DR traffic switches.",
                OwnerTeam = "Infrastructure & DR Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"dc-dr\",\"rto\":\"30m\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSysDcPrimaryId,
                ObjectKey = "SYS-DC-PRIMARY",
                ObjectTypeId = TypeSystemId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Primary Data Center Cluster (DC-1)",
                Description = "Synthetic primary hosting cluster running active core and channel workloads.",
                OwnerTeam = "Infrastructure & DR Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"dc-dr\",\"site\":\"DC-1-SYNTH\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSysDcStandbyId,
                ObjectKey = "SYS-DC-STANDBY",
                ObjectTypeId = TypeSystemId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Disaster Recovery Cluster (DR-2)",
                Description = "Synthetic warm-standby recovery cluster with periodic synchronous replication checks.",
                OwnerTeam = "Infrastructure & DR Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"dc-dr\",\"site\":\"DR-2-SYNTH\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjDbBackupVaultId,
                ObjectKey = "DB-BACKUP-VAULT",
                ObjectTypeId = TypeDatabaseId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Immutable Backup & Archive Vault",
                Description = "Synthetic immutable backup repository storing encrypted point-in-time snapshots.",
                OwnerTeam = "Storage & Backup Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"dc-dr\",\"retention\":\"90d\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjGwEngProxyId,
                ObjectKey = "GW-ENG-PROXY",
                ObjectTypeId = TypeGatewayId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Engineering Nginx Proxy",
                Description = "Synthetic internal TLS reverse proxy fronting engineering collaboration nodes.",
                OwnerTeam = "Developer Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"jira-dc\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppJiraNode1Id,
                ObjectKey = "APP-JIRA-NODE-01",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Jira Data Center Node 01",
                Description = "Synthetic primary Jira Data Center cluster application node.",
                OwnerTeam = "Developer Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"jira-dc\",\"node\":\"01\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppJiraNode2Id,
                ObjectKey = "APP-JIRA-NODE-02",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Jira Data Center Node 02",
                Description = "Synthetic secondary Jira Data Center cluster application node.",
                OwnerTeam = "Developer Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"jira-dc\",\"node\":\"02\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjDbJiraSharedId,
                ObjectKey = "DB-JIRA-SHARED",
                ObjectTypeId = TypeDatabaseId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Jira Shared PostgreSQL Store",
                Description = "Synthetic shared relational database for Jira Data Center cluster nodes.",
                OwnerTeam = "Database Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                AttributesJson = "{\"domain\":\"jira-dc\",\"engine\":\"PostgreSQL 16\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existingObj = await db.CatalogObjects.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var obj in objects)
        {
            if (!existingObj.Contains(obj.Id))
            {
                db.CatalogObjects.Add(obj);
            }
        }
        await db.SaveChangesAsync(ct);

        var rels = new[]
        {
            new CatalogRelationship
            {
                Id = RelSsoAuthId,
                RelationshipKey = "REL-ID-001",
                RelationshipTypeId = RelTypeCallsApiId,
                SourceObjectId = ObjGwSsoEdgeId,
                TargetObjectId = ObjSvcAuthTokenId,
                WorkspaceId = WsCoreId,
                Protocol = "OIDC-HTTPS",
                Criticality = "Critical",
                Purpose = "Forward SSO login and token exchange requests",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAuthDirId,
                RelationshipKey = "REL-ID-002",
                RelationshipTypeId = RelTypeReadsWritesId,
                SourceObjectId = ObjSvcAuthTokenId,
                TargetObjectId = ObjDbIdentityDirId,
                WorkspaceId = WsCoreId,
                Protocol = "LDAPS",
                Criticality = "Critical",
                Purpose = "Directory credential and group lookup",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelDrPrimaryId,
                RelationshipKey = "REL-DR-001",
                RelationshipTypeId = RelTypeDependsOnId,
                SourceObjectId = ObjGwDrFailoverId,
                TargetObjectId = ObjSysDcPrimaryId,
                WorkspaceId = WsCoreId,
                Protocol = "HTTPS",
                Criticality = "Critical",
                Purpose = "Active ingress routing to DC-1 primary cluster",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelDrStandbyId,
                RelationshipKey = "REL-DR-002",
                RelationshipTypeId = RelTypeDependsOnId,
                SourceObjectId = ObjGwDrFailoverId,
                TargetObjectId = ObjSysDcStandbyId,
                WorkspaceId = WsCoreId,
                Protocol = "HTTPS",
                Criticality = "High",
                Purpose = "Standby failover routing to DR-2 cluster",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelPrimaryBackupId,
                RelationshipKey = "REL-DR-003",
                RelationshipTypeId = RelTypeDependsOnId,
                SourceObjectId = ObjSysDcPrimaryId,
                TargetObjectId = ObjDbBackupVaultId,
                WorkspaceId = WsCoreId,
                Protocol = "S3-TLS",
                Criticality = "High",
                Purpose = "Scheduled immutable snapshot archive",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelProxyJira1Id,
                RelationshipKey = "REL-JIRA-001",
                RelationshipTypeId = RelTypeCallsApiId,
                SourceObjectId = ObjGwEngProxyId,
                TargetObjectId = ObjAppJiraNode1Id,
                WorkspaceId = WsCoreId,
                Protocol = "HTTPS",
                Criticality = "High",
                Purpose = "Balanced web traffic to Jira Node 01",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelProxyJira2Id,
                RelationshipKey = "REL-JIRA-002",
                RelationshipTypeId = RelTypeCallsApiId,
                SourceObjectId = ObjGwEngProxyId,
                TargetObjectId = ObjAppJiraNode2Id,
                WorkspaceId = WsCoreId,
                Protocol = "HTTPS",
                Criticality = "High",
                Purpose = "Balanced web traffic to Jira Node 02",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelJira1DbId,
                RelationshipKey = "REL-JIRA-003",
                RelationshipTypeId = RelTypeReadsWritesId,
                SourceObjectId = ObjAppJiraNode1Id,
                TargetObjectId = ObjDbJiraSharedId,
                WorkspaceId = WsCoreId,
                Protocol = "PostgreSQL-TLS",
                Criticality = "Critical",
                Purpose = "Shared Jira cluster persistence",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelJira2DbId,
                RelationshipKey = "REL-JIRA-004",
                RelationshipTypeId = RelTypeReadsWritesId,
                SourceObjectId = ObjAppJiraNode2Id,
                TargetObjectId = ObjDbJiraSharedId,
                WorkspaceId = WsCoreId,
                Protocol = "PostgreSQL-TLS",
                Criticality = "Critical",
                Purpose = "Shared Jira cluster persistence",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelJira1AuthId,
                RelationshipKey = "REL-JIRA-005",
                RelationshipTypeId = RelTypeAuthenticatesViaId,
                SourceObjectId = ObjAppJiraNode1Id,
                TargetObjectId = ObjSvcAuthTokenId,
                WorkspaceId = WsCoreId,
                Protocol = "OIDC-HTTPS",
                Criticality = "High",
                Purpose = "SSO sign-in for engineering users",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existingRel = await db.CatalogRelationships.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var rel in rels)
        {
            if (!existingRel.Contains(rel.Id))
            {
                db.CatalogRelationships.Add(rel);
            }
        }
        await db.SaveChangesAsync(ct);

        var specs = new (Guid DiagramId, Guid ReleaseId, Guid WorkspaceId, string Title, string Editor, BuilderDraft Draft, BuilderGraph Snapshot)[]
        {
            (
                DiagIdentityId,
                RelIdentityV1Id,
                WsCoreId,
                "Enterprise Identity & Access (DIA-IDENTITY-01)",
                "editor-core",
                new BuilderDraft(
                    [new(ObjGwSsoEdgeId, 80, 120), new(ObjSvcAuthTokenId, 400, 120), new(ObjDbIdentityDirId, 720, 120)],
                    [new(RelSsoAuthId, "animated"), new(RelAuthDirId, "solid")],
                    [
                        new("zone-id-edge", "EDGE", 40, 60, 270, 190, "#0A64C8"),
                        new("zone-id-core", "IDENTITY LAYER", 360, 60, 270, 190, "#6145A3"),
                        new("zone-id-dir", "DIRECTORY", 680, 60, 270, 190, "#B4232B"),
                    ]),
                new BuilderGraph(
                    [
                        new(ObjGwSsoEdgeId, 80, 120, "GW-SSO-EDGE", "Enterprise SSO Edge Gateway", "access", 1, (int)DataClassification.Internal),
                        new(ObjSvcAuthTokenId, 400, 120, "SVC-AUTH-TOKEN", "Identity Token Service", "auth", 1, (int)DataClassification.Internal),
                        new(ObjDbIdentityDirId, 720, 120, "DB-IDENTITY-DIR", "Enterprise Directory Store", "data", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new(RelSsoAuthId, ObjGwSsoEdgeId, ObjSvcAuthTokenId, "Calls API", "api", "animated", 1, (int)DataClassification.Internal),
                        new(RelAuthDirId, ObjSvcAuthTokenId, ObjDbIdentityDirId, "Reads / Writes", "data", "solid", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new("zone-id-edge", "EDGE", 40, 60, 270, 190, "#0A64C8"),
                        new("zone-id-core", "IDENTITY LAYER", 360, 60, 270, 190, "#6145A3"),
                        new("zone-id-dir", "DIRECTORY", 680, 60, 270, 190, "#B4232B"),
                    ])
            ),
            (
                DiagDcDrId,
                RelDcDrV1Id,
                WsCoreId,
                "Data Center and Disaster Recovery (DIA-DC-DR-01)",
                "editor-core",
                new BuilderDraft(
                    [new(ObjGwDrFailoverId, 80, 180), new(ObjSysDcPrimaryId, 400, 100), new(ObjSysDcStandbyId, 400, 280), new(ObjDbBackupVaultId, 730, 100)],
                    [new(RelDrPrimaryId, "animated"), new(RelDrStandbyId, "dashed"), new(RelPrimaryBackupId, "solid")],
                    [
                        new("zone-dr-edge", "ROUTING EDGE", 40, 120, 270, 190, "#0A64C8"),
                        new("zone-dr-dc", "PRIMARY & STANDBY DC", 360, 50, 280, 340, "#124184"),
                        new("zone-dr-bak", "BACKUP ARCHIVE", 690, 50, 270, 190, "#A15C0B"),
                    ]),
                new BuilderGraph(
                    [
                        new(ObjGwDrFailoverId, 80, 180, "GW-DR-FAILOVER", "Global Traffic Failover Gateway", "access", 1, (int)DataClassification.Internal),
                        new(ObjSysDcPrimaryId, 400, 100, "SYS-DC-PRIMARY", "Primary Data Center Cluster (DC-1)", "access", 1, (int)DataClassification.Internal),
                        new(ObjSysDcStandbyId, 400, 280, "SYS-DC-STANDBY", "Disaster Recovery Cluster (DR-2)", "access", 1, (int)DataClassification.Internal),
                        new(ObjDbBackupVaultId, 730, 100, "DB-BACKUP-VAULT", "Immutable Backup & Archive Vault", "data", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new(RelDrPrimaryId, ObjGwDrFailoverId, ObjSysDcPrimaryId, "Depends On", "api", "animated", 1, (int)DataClassification.Internal),
                        new(RelDrStandbyId, ObjGwDrFailoverId, ObjSysDcStandbyId, "Depends On", "api", "dashed", 1, (int)DataClassification.Internal),
                        new(RelPrimaryBackupId, ObjSysDcPrimaryId, ObjDbBackupVaultId, "Depends On", "data", "solid", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new("zone-dr-edge", "ROUTING EDGE", 40, 120, 270, 190, "#0A64C8"),
                        new("zone-dr-dc", "PRIMARY & STANDBY DC", 360, 50, 280, 340, "#124184"),
                        new("zone-dr-bak", "BACKUP ARCHIVE", 690, 50, 270, 190, "#A15C0B"),
                    ])
            ),
            (
                DiagJiraDcId,
                RelJiraDcV1Id,
                WsCoreId,
                "Jira Data Center (DIA-JIRA-DC-01)",
                "editor-core",
                new BuilderDraft(
                    [new(ObjGwEngProxyId, 80, 180), new(ObjAppJiraNode1Id, 400, 100), new(ObjAppJiraNode2Id, 400, 280), new(ObjDbJiraSharedId, 730, 190), new(ObjSvcAuthTokenId, 730, 360)],
                    [new(RelProxyJira1Id, "animated"), new(RelProxyJira2Id, "animated"), new(RelJira1DbId, "solid"), new(RelJira2DbId, "solid"), new(RelJira1AuthId, "dashed")],
                    [
                        new("zone-jira-edge", "EDGE", 40, 120, 270, 190, "#0A64C8"),
                        new("zone-jira-cluster", "APPLICATION CLUSTER", 360, 50, 280, 340, "#124184"),
                        new("zone-jira-data", "SHARED DATA & SSO", 690, 130, 270, 330, "#A15C0B"),
                    ]),
                new BuilderGraph(
                    [
                        new(ObjGwEngProxyId, 80, 180, "GW-ENG-PROXY", "Engineering Nginx Proxy", "access", 1, (int)DataClassification.Internal),
                        new(ObjAppJiraNode1Id, 400, 100, "APP-JIRA-NODE-01", "Jira Data Center Node 01", "api", 1, (int)DataClassification.Internal),
                        new(ObjAppJiraNode2Id, 400, 280, "APP-JIRA-NODE-02", "Jira Data Center Node 02", "api", 1, (int)DataClassification.Internal),
                        new(ObjDbJiraSharedId, 730, 190, "DB-JIRA-SHARED", "Jira Shared PostgreSQL Store", "data", 1, (int)DataClassification.Internal),
                        new(ObjSvcAuthTokenId, 730, 360, "SVC-AUTH-TOKEN", "Identity Token Service", "auth", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new(RelProxyJira1Id, ObjGwEngProxyId, ObjAppJiraNode1Id, "Calls API", "api", "animated", 1, (int)DataClassification.Internal),
                        new(RelProxyJira2Id, ObjGwEngProxyId, ObjAppJiraNode2Id, "Calls API", "api", "animated", 1, (int)DataClassification.Internal),
                        new(RelJira1DbId, ObjAppJiraNode1Id, ObjDbJiraSharedId, "Reads / Writes", "data", "solid", 1, (int)DataClassification.Internal),
                        new(RelJira2DbId, ObjAppJiraNode2Id, ObjDbJiraSharedId, "Reads / Writes", "data", "solid", 1, (int)DataClassification.Internal),
                        new(RelJira1AuthId, ObjAppJiraNode1Id, ObjSvcAuthTokenId, "Authenticates Via", "auth", "dashed", 1, (int)DataClassification.Internal),
                    ],
                    [
                        new("zone-jira-edge", "EDGE", 40, 120, 270, 190, "#0A64C8"),
                        new("zone-jira-cluster", "APPLICATION CLUSTER", 360, 50, 280, 340, "#124184"),
                        new("zone-jira-data", "SHARED DATA & SSO", 690, 130, 270, 330, "#A15C0B"),
                    ])
            ),
        };

        await UpsertPublishedDiagramsAsync(db, specs, ct);
    }

    private static async Task UpsertPublishedDiagramsAsync(
        ExplorerDbContext db,
        (Guid DiagramId, Guid ReleaseId, Guid WorkspaceId, string Title, string Editor, BuilderDraft Draft, BuilderGraph Snapshot)[] specs,
        CancellationToken ct)
    {
        var json = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        foreach (var spec in specs)
        {
            var exists = (await db.Database.SqlQuery<int>($"""
                SELECT COUNT(*)::int AS "Value" FROM builder_diagrams WHERE id = {spec.DiagramId}
                """).ToListAsync(ct)).Single() > 0;
            if (exists)
            {
                continue;
            }

            var draftJson = System.Text.Json.JsonSerializer.Serialize(spec.Draft, json);
            var snapshotJson = System.Text.Json.JsonSerializer.Serialize(spec.Snapshot, json);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO builder_diagrams (id, workspace_id, title, four_eyes, version, draft, last_editor)
                VALUES ({spec.DiagramId}, {spec.WorkspaceId}, {spec.Title}, false, 2, CAST({draftJson} AS jsonb), {spec.Editor})
                """, ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO builder_releases (id, diagram_id, version, request_key, publisher, published_at, snapshot)
                VALUES ({spec.ReleaseId}, {spec.DiagramId}, 1, {spec.ReleaseId}, {spec.Editor}, {SeedTimestamp}, CAST({snapshotJson} AS jsonb))
                """, ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE builder_diagrams SET active_release = {spec.ReleaseId} WHERE id = {spec.DiagramId}
                """, ct);

            foreach (var node in spec.Snapshot.Nodes)
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO published_diagram_nodes (
                        diagram_id, release_id, release_version, workspace_id, object_id, snapshot_classification)
                    VALUES ({spec.DiagramId}, {spec.ReleaseId}, 1, {spec.WorkspaceId}, {node.ObjectId}, {node.Classification})
                    ON CONFLICT (diagram_id, object_id) DO NOTHING
                    """, ct);
            }

            foreach (var edge in spec.Snapshot.Edges)
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO published_diagram_edges (
                        diagram_id, release_id, release_version, published_at, workspace_id,
                        relationship_id, source_object_id, target_object_id, flow_style, snapshot_classification)
                    VALUES ({spec.DiagramId}, {spec.ReleaseId}, 1, {SeedTimestamp}, {spec.WorkspaceId},
                        {edge.RelationshipId}, {edge.SourceId}, {edge.TargetId}, {edge.Style}, {edge.Classification})
                    ON CONFLICT (diagram_id, relationship_id) DO NOTHING
                    """, ct);
            }
        }
    }

    private static async Task UpsertWorkspacesAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var workspaces = new[]
        {
            new Workspace
            {
                Id = WsCoreId,
                Key = "WS-BAMBUCHA-CORE",
                Name = "Bambuchabank Core Platform",
                Description = "Synthetic core digital banking, identity, and Enterprise AI Agent architecture workspace.",
                DefaultClassification = DataClassification.Internal,
                CreatedAtUtc = SeedTimestamp,
            },
            new Workspace
            {
                Id = WsPaymentsId,
                Key = "WS-BAMBUCHA-PAYMENTS",
                Name = "Bambuchabank Payments",
                Description = "Synthetic payment switching and clearing workspace demonstrating governed cross-workspace reuse.",
                DefaultClassification = DataClassification.Internal,
                CreatedAtUtc = SeedTimestamp,
            },
            new Workspace
            {
                Id = WsSecurityId,
                Key = "WS-BAMBUCHA-SECURITY",
                Name = "Bambuchabank Security Vault",
                Description = "Synthetic restricted cryptographic & HSM workspace with no automatic cross-workspace reuse.",
                DefaultClassification = DataClassification.HighlyRestricted,
                CreatedAtUtc = SeedTimestamp,
            },
        };

        var existing = await db.Workspaces.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var ws in workspaces)
        {
            if (!existing.Contains(ws.Id))
            {
                db.Workspaces.Add(ws);
            }
        }
    }

    private static async Task UpsertObjectTypesAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var types = new[]
        {
            new ObjectType { Id = TypeSystemId, Key = "System", Name = "System", Category = "access", AllowedParentTypeKeys = ["System"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeApplicationId, Key = "Application", Name = "Application", Category = "api", AllowedParentTypeKeys = ["System"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeServiceId, Key = "Service", Name = "Service", Category = "auth", AllowedParentTypeKeys = ["System", "Application", "Service"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeDatabaseId, Key = "Database", Name = "Database", Category = "data", AllowedParentTypeKeys = ["System", "Application"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeGatewayId, Key = "Gateway", Name = "API Gateway", Category = "access", AllowedParentTypeKeys = ["System", "Application"], SchemaVersion = 1, IsActive = true },
            new ObjectType { Id = TypeQueueId, Key = "Queue", Name = "Message Queue", Category = "events", AllowedParentTypeKeys = ["System", "Application"], SchemaVersion = 1, IsActive = true },
        };

        var existing = await db.ObjectTypes.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in types)
        {
            if (!existing.Contains(item.Id))
            {
                db.ObjectTypes.Add(item);
            }
        }
    }

    private static async Task UpsertRelationshipTypesAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var relTypes = new[]
        {
            new RelationshipType
            {
                Id = RelTypeDependsOnId,
                Key = "DEPENDS_ON",
                Name = "Depends On",
                AllowedSourceTypeKeys = ["System", "Application", "Service", "Gateway"],
                AllowedTargetTypeKeys = ["System", "Application", "Service", "Database", "Gateway", "Queue"],
                DefaultFlowCategory = "api",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeCallsApiId,
                Key = "CALLS_API",
                Name = "Calls API",
                AllowedSourceTypeKeys = ["Application", "Service", "Gateway"],
                AllowedTargetTypeKeys = ["Application", "Service", "Gateway"],
                DefaultFlowCategory = "api",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeReadsWritesId,
                Key = "READS_WRITES",
                Name = "Reads / Writes",
                AllowedSourceTypeKeys = ["Application", "Service"],
                AllowedTargetTypeKeys = ["Database"],
                DefaultFlowCategory = "data",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypePublishesToId,
                Key = "PUBLISHES_TO",
                Name = "Publishes Events To",
                AllowedSourceTypeKeys = ["Application", "Service"],
                AllowedTargetTypeKeys = ["Queue"],
                DefaultFlowCategory = "events",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeAuthenticatesViaId,
                Key = "AUTHENTICATES_VIA",
                Name = "Authenticates Via",
                AllowedSourceTypeKeys = ["Application", "Service", "Gateway"],
                AllowedTargetTypeKeys = ["Service", "Gateway"],
                DefaultFlowCategory = "auth",
                IsDirected = true,
            },
        };

        var existing = await db.RelationshipTypes.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in relTypes)
        {
            if (!existing.Contains(item.Id))
            {
                db.RelationshipTypes.Add(item);
            }
        }
    }

    private static async Task UpsertCatalogObjectsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        // Ordered parents-before-children for FK safety.
        var objects = new[]
        {
            new CatalogObject
            {
                Id = ObjSysIdentityId,
                ObjectKey = "SYS-IDENTITY-PLATFORM",
                ObjectTypeId = TypeSystemId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Bambucha Identity Platform",
                Description = "Synthetic identity and access system containing core token and federation services.",
                OwnerTeam = "Identity Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = null,
                SensitiveNotes = null,
                AttributesJson = "{\"tier\":\"Tier-1\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAuthTokenId,
                ObjectKey = "SVC-AUTH-TOKEN",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjSysIdentityId,
                Title = "Identity Token Service",
                Description = "Reusable OIDC token issuance and introspection service from E2E-M1-01. Granted for reuse in Payments.",
                OwnerTeam = "Identity Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "svc-auth-token.internal.bambuchabank.example:8443",
                SensitiveNotes = "Synthetic restricted note: mutual TLS issuer zone AUTH-Z1 (fictional example).",
                AttributesJson = "{\"protocol\":\"OIDC\",\"scenario\":\"E2E-M1-01\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppDigitalBankingId,
                ObjectKey = "APP-DIGITAL-BANKING",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Bambucha Digital Banking",
                Description = "Synthetic retail & business digital banking channel application (E2E-M1-01 dependent #1).",
                OwnerTeam = "Digital Channels Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "digital-banking.internal.bambuchabank.example",
                SensitiveNotes = "Synthetic restricted note: channel edge zone DMZ-SYNTH-01.",
                AttributesJson = "{\"channel\":\"Mobile/Web\",\"scenario\":\"E2E-M1-01\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppAiAgentId,
                ObjectKey = "APP-AI-AGENT",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Enterprise AI Agent Gateway",
                Description = "Synthetic Enterprise AI Agent reference product entry application (E2E-M1-01 dependent #2).",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "ai-agent-gw.internal.bambuchabank.example",
                SensitiveNotes = "Synthetic restricted note: guardrail egress policy AI-POL-01.",
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"scenario\":\"E2E-M1-01\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcAiOrchestratorId,
                ObjectKey = "SVC-AI-ORCHESTRATOR",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsCoreId,
                ParentObjectId = ObjAppAiAgentId,
                Title = "AI Agent Orchestrator Service",
                Description = "Direct internal service child of Enterprise AI Agent Gateway routing policy-checked tool calls.",
                OwnerTeam = "AI Platform Team",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = null,
                SensitiveNotes = null,
                AttributesJson = "{\"referenceProduct\":\"Enterprise AI Agent\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjDbLedgerCoreId,
                ObjectKey = "DB-LEDGER-CORE",
                ObjectTypeId = TypeDatabaseId,
                WorkspaceId = WsCoreId,
                ParentObjectId = null,
                Title = "Core Ledger PostgreSQL Cluster",
                Description = "Synthetic restricted core ledger database (visible only to Restricted+ clearance identities).",
                OwnerTeam = "Core Data Engineering",
                Environment = "Synthetic",
                Classification = DataClassification.Restricted,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "pg-ledger-primary.internal.bambuchabank.example:5432",
                SensitiveNotes = "Synthetic restricted note: synchronous standby cluster LEDGER-DR-SYNTH.",
                AttributesJson = "{\"engine\":\"PostgreSQL 16\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjAppPaymentSwitchId,
                ObjectKey = "APP-PAYMENT-SWITCH",
                ObjectTypeId = TypeApplicationId,
                WorkspaceId = WsPaymentsId,
                ParentObjectId = null,
                Title = "Bambucha Payment Switch",
                Description = "Synthetic payment switch in Payments workspace reusing SVC-AUTH-TOKEN via explicit cross-workspace grant.",
                OwnerTeam = "Payments Engineering",
                Environment = "Synthetic",
                Classification = DataClassification.Internal,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = null,
                SensitiveNotes = null,
                AttributesJson = "{\"domain\":\"Payments\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogObject
            {
                Id = ObjSvcVaultHsmId,
                ObjectKey = "SVC-VAULT-HSM",
                ObjectTypeId = TypeServiceId,
                WorkspaceId = WsSecurityId,
                ParentObjectId = null,
                Title = "Synthetic HSM Key Custodian",
                Description = "Highly restricted security service with NO cross-workspace reuse grants (demonstrates denied access).",
                OwnerTeam = "Cryptography & IAM",
                Environment = "Synthetic",
                Classification = DataClassification.HighlyRestricted,
                Lifecycle = RecordLifecycle.Active,
                SensitiveEndpoint = "hsm-custodian.vault.bambuchabank.example",
                SensitiveNotes = "Synthetic highly restricted note: quorum ceremony partition HSM-SYNTH-99.",
                AttributesJson = "{\"securityZone\":\"Vault\",\"synthetic\":true}",
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existing = await db.CatalogObjects.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in objects)
        {
            if (!existing.Contains(item.Id))
            {
                db.CatalogObjects.Add(item);
            }
        }
    }

    private static async Task UpsertReuseGrantsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var existing = await db.ObjectReuseGrants.Select(x => x.Id).ToHashSetAsync(ct);
        if (!existing.Contains(GrantAuthTokenToPaymentsId))
        {
            db.ObjectReuseGrants.Add(new ObjectReuseGrant
            {
                Id = GrantAuthTokenToPaymentsId,
                ObjectId = ObjSvcAuthTokenId,
                TargetWorkspaceId = WsPaymentsId,
                GrantedBy = "admin-sec",
                Reason = "Authorized cross-workspace reuse of Identity Token Service for Bambucha Payment Switch.",
                IsActive = true,
                CreatedAtUtc = SeedTimestamp,
                ExpiresAtUtc = null,
            });
        }
    }

    private static async Task UpsertRelationshipsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var rels = new[]
        {
            new CatalogRelationship
            {
                Id = RelDigitalBankingAuthId,
                RelationshipKey = "REL-001",
                SourceObjectId = ObjAppDigitalBankingId,
                TargetObjectId = ObjSvcAuthTokenId,
                RelationshipTypeId = RelTypeDependsOnId,
                WorkspaceId = WsCoreId,
                Protocol = "OIDC-HTTPS",
                ChannelOrPort = "443",
                Purpose = "E2E-M1-01: Digital Banking token issuance & session verification.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                SensitiveDetails = "Synthetic token audience aud=bambucha-digital-banking.",
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelAiAgentAuthId,
                RelationshipKey = "REL-002",
                SourceObjectId = ObjAppAiAgentId,
                TargetObjectId = ObjSvcAuthTokenId,
                RelationshipTypeId = RelTypeDependsOnId,
                WorkspaceId = WsCoreId,
                Protocol = "OIDC-HTTPS",
                ChannelOrPort = "443",
                Purpose = "E2E-M1-01: Enterprise AI Agent Gateway identity token validation.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                SensitiveDetails = "Synthetic token audience aud=bambucha-ai-agent.",
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelPaymentSwitchAuthId,
                RelationshipKey = "REL-003",
                SourceObjectId = ObjAppPaymentSwitchId,
                TargetObjectId = ObjSvcAuthTokenId,
                RelationshipTypeId = RelTypeAuthenticatesViaId,
                WorkspaceId = WsPaymentsId,
                Protocol = "OIDC-mTLS",
                ChannelOrPort = "8443",
                Purpose = "Cross-workspace authentication via explicit reuse grant GRANT-001.",
                Criticality = "High",
                Classification = DataClassification.Internal,
                SensitiveDetails = null,
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
            new CatalogRelationship
            {
                Id = RelDigitalBankingLedgerId,
                RelationshipKey = "REL-004",
                SourceObjectId = ObjAppDigitalBankingId,
                TargetObjectId = ObjDbLedgerCoreId,
                RelationshipTypeId = RelTypeReadsWritesId,
                WorkspaceId = WsCoreId,
                Protocol = "PostgreSQL-TLS",
                ChannelOrPort = "5432",
                Purpose = "Restricted ledger read/write relationship hidden from Internal-only viewers.",
                Criticality = "Critical",
                Classification = DataClassification.Restricted,
                SensitiveDetails = "Synthetic restricted connection pool LEDGER-RW-POOL.",
                Lifecycle = RecordLifecycle.Active,
                RowVersion = 1,
                CreatedAtUtc = SeedTimestamp,
                UpdatedAtUtc = SeedTimestamp,
            },
        };

        var existing = await db.CatalogRelationships.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in rels)
        {
            if (!existing.Contains(item.Id))
            {
                db.CatalogRelationships.Add(item);
            }
        }
    }
}
