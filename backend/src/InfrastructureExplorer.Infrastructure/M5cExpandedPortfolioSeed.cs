using System.Text.Json;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Infrastructure;

/// <summary>
/// Idempotent M5C synthetic portfolio expansion across all 7 Bambuchabank domains,
/// prioritizing multilevel drill-down for Jira Data Center (4 levels) and Enterprise AI Agent (3 levels),
/// preserving all existing canonical UUIDs and immutable v1 releases by publishing enriched v2 releases.
/// </summary>
public static class M5cExpandedPortfolioSeed
{
    private static readonly DateTime SeedV2Timestamp = new(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    // Additional Object Types (M5C)
    public static readonly Guid TypeStorageId = Guid.Parse("12000000-0000-0000-0000-000000000007");
    public static readonly Guid TypeHardwareId = Guid.Parse("12000000-0000-0000-0000-000000000008");

    // Additional Relationship Types (M5C — completes 9 flow categories)
    public static readonly Guid RelTypeRoutesTrafficId = Guid.Parse("13000000-0000-0000-0000-000000000006");
    public static readonly Guid RelTypeStoresFilesId = Guid.Parse("13000000-0000-0000-0000-000000000007");
    public static readonly Guid RelTypeBacksUpToId = Guid.Parse("13000000-0000-0000-0000-000000000008");
    public static readonly Guid RelTypeReplicatesToId = Guid.Parse("13000000-0000-0000-0000-000000000009");
    public static readonly Guid RelTypeReportsTelemetryId = Guid.Parse("13000000-0000-0000-0000-00000000000a");

    // Shared Platform & Cross-Domain Objects
    public static readonly Guid ObjSvcTelemetryHubId = Guid.Parse("22222222-2222-2222-2222-222222222230");
    public static readonly Guid ObjStoJiraNfsId = Guid.Parse("22222222-2222-2222-2222-222222222231");

    // Jira Data Center Level 2 (children of APP-JIRA-NODE-01)
    public static readonly Guid ObjSvcJiraTomcatId = Guid.Parse("22222222-2222-2222-2222-222222222232");
    public static readonly Guid ObjAppJiraCoreId = Guid.Parse("22222222-2222-2222-2222-222222222233");
    public static readonly Guid ObjSvcJiraRestApiId = Guid.Parse("22222222-2222-2222-2222-222222222234");
    public static readonly Guid ObjSvcJiraLuceneId = Guid.Parse("22222222-2222-2222-2222-222222222235");
    public static readonly Guid ObjSvcJiraJobsId = Guid.Parse("22222222-2222-2222-2222-222222222236");

    // Jira Data Center Level 3 (children of APP-JIRA-CORE)
    public static readonly Guid ObjSvcJiraWorkflowId = Guid.Parse("22222222-2222-2222-2222-222222222237");
    public static readonly Guid ObjSvcJiraDispatcherId = Guid.Parse("22222222-2222-2222-2222-222222222238");

    // Jira Data Center Level 4 (children of SVC-JIRA-WORKFLOW)
    public static readonly Guid ObjSvcJiraTransitionsId = Guid.Parse("22222222-2222-2222-2222-222222222239");
    public static readonly Guid ObjSvcJiraPostFuncId = Guid.Parse("22222222-2222-2222-2222-22222222223a");

    // Enterprise AI Agent Local Inference Level 2 (children of SVC-AI-MODEL-GW)
    public static readonly Guid ObjSvcAiVllmAId = Guid.Parse("22222222-2222-2222-2222-222222222241");
    public static readonly Guid ObjSvcAiVllmBId = Guid.Parse("22222222-2222-2222-2222-222222222242");
    public static readonly Guid ObjSysAiGpuAId = Guid.Parse("22222222-2222-2222-2222-222222222243");
    public static readonly Guid ObjStoAiModelRegId = Guid.Parse("22222222-2222-2222-2222-222222222244");

    // Enterprise AI Agent GPU Server A Level 3 Hardware (children of SYS-AI-GPU-A)
    public static readonly Guid ObjHwAiGpuL40sId = Guid.Parse("22222222-2222-2222-2222-222222222245");
    public static readonly Guid ObjHwAiCpuRamId = Guid.Parse("22222222-2222-2222-2222-222222222246");
    public static readonly Guid ObjHwAiNvmeAId = Guid.Parse("22222222-2222-2222-2222-222222222247");
    public static readonly Guid ObjHwAiNicAId = Guid.Parse("22222222-2222-2222-2222-222222222248");

    // Digital Banking, Payments, DC/DR, Core Banking, Identity expansion objects
    public static readonly Guid ObjGwDigitalWafId = Guid.Parse("22222222-2222-2222-2222-222222222251");
    public static readonly Guid ObjSvcMobileBffId = Guid.Parse("22222222-2222-2222-2222-222222222252");
    public static readonly Guid ObjQueChannelEventsId = Guid.Parse("22222222-2222-2222-2222-222222222253");
    public static readonly Guid ObjGwPayIsoId = Guid.Parse("22222222-2222-2222-2222-222222222254");
    public static readonly Guid ObjSvcPayFraudId = Guid.Parse("22222222-2222-2222-2222-222222222255");
    public static readonly Guid ObjDbPaySettlementId = Guid.Parse("22222222-2222-2222-2222-222222222256");
    public static readonly Guid ObjSvcDrReplicatorId = Guid.Parse("22222222-2222-2222-2222-222222222257");
    public static readonly Guid ObjSvcCorePostingId = Guid.Parse("22222222-2222-2222-2222-222222222258");
    public static readonly Guid ObjQueLedgerAuditId = Guid.Parse("22222222-2222-2222-2222-222222222259");
    public static readonly Guid ObjSvcMfaPolicyId = Guid.Parse("22222222-2222-2222-2222-22222222225a");

    // V2 Release IDs (never overwrite immutable v1 releases!)
    public static readonly Guid RelChannelsV2Id = Guid.Parse("66666666-6666-6666-6666-666666666701");
    public static readonly Guid RelAiAgentV2Id = Guid.Parse("66666666-6666-6666-6666-666666666702");
    public static readonly Guid RelPaymentsV2Id = Guid.Parse("66666666-6666-6666-6666-666666666703");
    public static readonly Guid RelCoreLedgerV2Id = Guid.Parse("66666666-6666-6666-6666-666666666704");
    public static readonly Guid RelIdentityV2Id = Guid.Parse("66666666-6666-6666-6666-666666666705");
    public static readonly Guid RelDcDrV2Id = Guid.Parse("66666666-6666-6666-6666-666666666706");
    public static readonly Guid RelJiraDcV2Id = Guid.Parse("66666666-6666-6666-6666-666666666707");

    // M5C Relationships
    private static readonly Guid RelJira1NfsId = Guid.Parse("44444444-4444-4444-4444-444444444501");
    private static readonly Guid RelJira2NfsId = Guid.Parse("44444444-4444-4444-4444-444444444502");
    private static readonly Guid RelJiraDbBackupId = Guid.Parse("44444444-4444-4444-4444-444444444503");
    private static readonly Guid RelJira1TelemetryId = Guid.Parse("44444444-4444-4444-4444-444444444504");
    private static readonly Guid RelJira2AuthId = Guid.Parse("44444444-4444-4444-4444-444444444505");
    private static readonly Guid RelJiraTomcatCoreId = Guid.Parse("44444444-4444-4444-4444-444444444506");
    private static readonly Guid RelJiraCoreRestId = Guid.Parse("44444444-4444-4444-4444-444444444507");
    private static readonly Guid RelJiraCoreLuceneId = Guid.Parse("44444444-4444-4444-4444-444444444508");
    private static readonly Guid RelJiraJobsLuceneId = Guid.Parse("44444444-4444-4444-4444-444444444509");
    private static readonly Guid RelJiraDispWorkflowId = Guid.Parse("44444444-4444-4444-4444-44444444450a");
    private static readonly Guid RelJiraTransPostId = Guid.Parse("44444444-4444-4444-4444-44444444450b");

    private static readonly Guid RelAiVllmAGpuId = Guid.Parse("44444444-4444-4444-4444-444444444511");
    private static readonly Guid RelAiVllmBGpuId = Guid.Parse("44444444-4444-4444-4444-444444444512");
    private static readonly Guid RelAiVllmARegId = Guid.Parse("44444444-4444-4444-4444-444444444513");
    private static readonly Guid RelAiCpuGpuId = Guid.Parse("44444444-4444-4444-4444-444444444514");
    private static readonly Guid RelAiCpuNvmeId = Guid.Parse("44444444-4444-4444-4444-444444444515");
    private static readonly Guid RelAiNicCpuId = Guid.Parse("44444444-4444-4444-4444-444444444516");
    private static readonly Guid RelAiVecBackupId = Guid.Parse("44444444-4444-4444-4444-444444444517");
    private static readonly Guid RelAiAppGwId = Guid.Parse("44444444-4444-4444-4444-444444444518");

    private static readonly Guid RelWafDigitalId = Guid.Parse("44444444-4444-4444-4444-444444444521");
    private static readonly Guid RelDigitalBffId = Guid.Parse("44444444-4444-4444-4444-444444444522");
    private static readonly Guid RelBffEventsId = Guid.Parse("44444444-4444-4444-4444-444444444523");
    private static readonly Guid RelIsoSwitchId = Guid.Parse("44444444-4444-4444-4444-444444444524");
    private static readonly Guid RelSwitchFraudId = Guid.Parse("44444444-4444-4444-4444-444444444525");
    private static readonly Guid RelSwitchSettleId = Guid.Parse("44444444-4444-4444-4444-444444444526");
    private static readonly Guid RelDrRepPrimaryId = Guid.Parse("44444444-4444-4444-4444-444444444527");
    private static readonly Guid RelDrRepStandbyId = Guid.Parse("44444444-4444-4444-4444-444444444528");
    private static readonly Guid RelDrTelemetryId = Guid.Parse("44444444-4444-4444-4444-444444444529");
    private static readonly Guid RelDigitalPostingId = Guid.Parse("44444444-4444-4444-4444-44444444452a");
    private static readonly Guid RelPostingLedgerId = Guid.Parse("44444444-4444-4444-4444-44444444452b");
    private static readonly Guid RelPostingAuditId = Guid.Parse("44444444-4444-4444-4444-44444444452c");
    private static readonly Guid RelLedgerBackupId = Guid.Parse("44444444-4444-4444-4444-44444444452d");
    private static readonly Guid RelAuthMfaId = Guid.Parse("44444444-4444-4444-4444-44444444452e");
    private static readonly Guid RelAuthTelemetryId = Guid.Parse("44444444-4444-4444-4444-44444444452f");

    public static async Task SeedAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        await UpsertAdditionalTypesAsync(db, ct);
        await UpsertExpandedObjectsAsync(db, ct);
        await UpsertExpandedRelationshipsAsync(db, ct);
        await PublishExpandedV2ReleasesAsync(db, ct);
    }

    public static async Task UpsertAdditionalTypesAsync(ExplorerDbContext db, CancellationToken ct = default)
    {
        var newObjTypes = new[]
        {
            new ObjectType
            {
                Id = TypeStorageId,
                Key = "Storage",
                Name = "Storage",
                Category = "storage",
                AllowedParentTypeKeys = ["System", "Application", "Service"],
                SchemaVersion = 1,
                IsActive = true,
            },
            new ObjectType
            {
                Id = TypeHardwareId,
                Key = "Hardware",
                Name = "Hardware Component",
                Category = "access",
                AllowedParentTypeKeys = ["System", "Hardware"],
                SchemaVersion = 1,
                IsActive = true,
            },
        };

        var existingObjTypes = await db.ObjectTypes.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in newObjTypes)
        {
            if (!existingObjTypes.Contains(item.Id))
            {
                db.ObjectTypes.Add(item);
            }
        }

        var newRelTypes = new[]
        {
            new RelationshipType
            {
                Id = RelTypeRoutesTrafficId,
                Key = "ROUTES_TRAFFIC",
                Name = "Routes Traffic",
                AllowedSourceTypeKeys = ["Gateway", "System", "Hardware", "Service"],
                AllowedTargetTypeKeys = ["Application", "Service", "System", "Gateway", "Hardware"],
                DefaultFlowCategory = "access",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeStoresFilesId,
                Key = "STORES_FILES",
                Name = "Stores Files",
                AllowedSourceTypeKeys = ["Application", "Service", "System", "Hardware"],
                AllowedTargetTypeKeys = ["Storage", "Database", "Hardware"],
                DefaultFlowCategory = "storage",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeBacksUpToId,
                Key = "BACKS_UP_TO",
                Name = "Backs Up To",
                AllowedSourceTypeKeys = ["Database", "Storage", "System", "Application"],
                AllowedTargetTypeKeys = ["Database", "Storage"],
                DefaultFlowCategory = "backup",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeReplicatesToId,
                Key = "REPLICATES_TO",
                Name = "Replicates To",
                AllowedSourceTypeKeys = ["System", "Database", "Service", "Storage"],
                AllowedTargetTypeKeys = ["System", "Database", "Service", "Storage"],
                DefaultFlowCategory = "replication",
                IsDirected = true,
            },
            new RelationshipType
            {
                Id = RelTypeReportsTelemetryId,
                Key = "REPORTS_TELEMETRY",
                Name = "Reports Telemetry",
                AllowedSourceTypeKeys = ["Application", "Service", "System", "Gateway", "Database"],
                AllowedTargetTypeKeys = ["Service", "System"],
                DefaultFlowCategory = "monitoring",
                IsDirected = true,
            },
        };

        var existingRelTypes = await db.RelationshipTypes.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in newRelTypes)
        {
            if (!existingRelTypes.Contains(item.Id))
            {
                db.RelationshipTypes.Add(item);
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task UpsertExpandedObjectsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        // Parents are listed before children to satisfy FK constraints cleanly.
        var objects = new[]
        {
            // Shared Platform
            Obj(ObjSvcTelemetryHubId, "SVC-TELEMETRY-HUB", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, null,
                "Synthetic Telemetry Collector", "Shared internal architecture telemetry sink (Architecture Mode logical target; live status deferred to M7).",
                "Platform Reliability Team", "{\"domain\":\"platform\",\"role\":\"monitoring\",\"synthetic\":true}"),
            Obj(ObjStoJiraNfsId, "STO-JIRA-SHARED-HOME", TypeStorageId, SyntheticSeedData.WsCoreId, null,
                "Jira Shared NFS Storage", "Synthetic shared network file system storing attachments, avatars, and cluster plugins.",
                "Storage & Backup Team", "{\"domain\":\"jira-dc\",\"rto\":\"4h\",\"protocol\":\"NFSv4\",\"synthetic\":true}"),

            // Jira Data Center Level 2 (Direct children of APP-JIRA-NODE-01)
            Obj(ObjSvcJiraTomcatId, "SVC-JIRA-TOMCAT", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjAppJiraNode1Id,
                "Apache Tomcat Runtime", "Synthetic embedded servlet container terminating proxied HTTP/1.1 requests inside Jira Node 01.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":2,\"synthetic\":true}"),
            Obj(ObjAppJiraCoreId, "APP-JIRA-CORE", SyntheticSeedData.TypeApplicationId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjAppJiraNode1Id,
                "Jira Application Core", "Core Jira issue tracking runtime hosting workflow execution and request dispatching inside Node 01.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":2,\"synthetic\":true}"),
            Obj(ObjSvcJiraRestApiId, "SVC-JIRA-REST-API", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjAppJiraNode1Id,
                "Jira REST API Module", "Internal REST/JSON interface serving board, issue, and webhook endpoints.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":2,\"synthetic\":true}"),
            Obj(ObjSvcJiraLuceneId, "SVC-JIRA-LUCENE", TypeStorageId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjAppJiraNode1Id,
                "Lucene Local Search Index", "Node-local full-text index synchronized via cluster index snapshots.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":2,\"synthetic\":true}"),
            Obj(ObjSvcJiraJobsId, "SVC-JIRA-JOBS", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjAppJiraNode1Id,
                "Scheduled Jobs Runner", "Background index maintenance, mail queue, and SLA recalculation worker.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":2,\"synthetic\":true}"),

            // Jira Data Center Level 3 (Direct children of APP-JIRA-CORE)
            Obj(ObjSvcJiraDispatcherId, "SVC-JIRA-DISPATCHER", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, ObjAppJiraCoreId,
                "Request Dispatcher", "Routes authenticated Jira web and API actions to workflow and issue services.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":3,\"synthetic\":true}"),
            Obj(ObjSvcJiraWorkflowId, "SVC-JIRA-WORKFLOW", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, ObjAppJiraCoreId,
                "Workflow Engine", "Executes state transitions, validators, and post-functions for Jira issues.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":3,\"synthetic\":true}"),

            // Jira Data Center Level 4 (Direct children of SVC-JIRA-WORKFLOW)
            Obj(ObjSvcJiraTransitionsId, "SVC-JIRA-TRANSITIONS", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, ObjSvcJiraWorkflowId,
                "Transition Validator", "Checks permissions and field invariants before allowing an issue state transition.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":4,\"synthetic\":true}"),
            Obj(ObjSvcJiraPostFuncId, "SVC-JIRA-POSTFUNC", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, ObjSvcJiraWorkflowId,
                "Post-Function Executor", "Applies synthetic change history updates and webhook notifications after transition commit.",
                "Developer Platform Team", "{\"domain\":\"jira-dc\",\"level\":4,\"synthetic\":true}"),

            // Enterprise AI Agent Level 2 (Direct children of SVC-AI-MODEL-GW — Local Inference)
            Obj(ObjSvcAiVllmAId, "SVC-AI-VLLM-A", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjSvcAiModelGwId,
                "vLLM Inference Replica A", "Synthetic local model serving worker replica A handling token streaming.",
                "AI Platform Team", "{\"domain\":\"ai-agent\",\"level\":2,\"synthetic\":true}"),
            Obj(ObjSvcAiVllmBId, "SVC-AI-VLLM-B", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjSvcAiModelGwId,
                "vLLM Inference Replica B", "Synthetic local model serving worker replica B for active-active inference capacity.",
                "AI Platform Team", "{\"domain\":\"ai-agent\",\"level\":2,\"synthetic\":true}"),
            Obj(ObjSysAiGpuAId, "SYS-AI-GPU-A", SyntheticSeedData.TypeSystemId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjSvcAiModelGwId,
                "GPU Compute Server A", "Synthetic dedicated on-premise GPU compute host in Primary DC Rack A.",
                "AI Infrastructure Team", "{\"domain\":\"ai-agent\",\"level\":2,\"rack\":\"RACK-A-SYNTH\",\"synthetic\":true}"),
            Obj(ObjStoAiModelRegId, "STO-AI-MODEL-REG", TypeStorageId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjSvcAiModelGwId,
                "Local Model Registry", "Synthetic internal artifact store for approved quantized model weights.",
                "AI Platform Team", "{\"domain\":\"ai-agent\",\"level\":2,\"synthetic\":true}"),

            // Enterprise AI Agent Level 3 (Direct children of SYS-AI-GPU-A — Hardware Components)
            Obj(ObjHwAiGpuL40sId, "HW-AI-GPU-L40S", TypeHardwareId, SyntheticSeedData.WsCoreId, ObjSysAiGpuAId,
                "4× Synthetic GPU Accelerator A", "Synthetic PCIe tensor accelerator cards executing local inference kernels.",
                "AI Infrastructure Team", "{\"domain\":\"ai-agent\",\"level\":3,\"layer\":\"Compute\",\"synthetic\":true}"),
            Obj(ObjHwAiCpuRamId, "HW-AI-CPU-RAM", TypeHardwareId, SyntheticSeedData.WsCoreId, ObjSysAiGpuAId,
                "Host CPU & Memory Subsystem A", "Synthetic dual-socket host compute and ECC RAM orchestrating tensor queues.",
                "AI Infrastructure Team", "{\"domain\":\"ai-agent\",\"level\":3,\"layer\":\"Compute\",\"synthetic\":true}"),
            Obj(ObjHwAiNvmeAId, "HW-AI-NVME-A", TypeStorageId, SyntheticSeedData.WsCoreId, ObjSysAiGpuAId,
                "NVMe Model Cache Mirror A", "Synthetic RAID-1 NVMe tier caching warm model checkpoints locally.",
                "AI Infrastructure Team", "{\"domain\":\"ai-agent\",\"level\":3,\"layer\":\"Storage\",\"synthetic\":true}"),
            Obj(ObjHwAiNicAId, "HW-AI-NIC-A", SyntheticSeedData.TypeGatewayId, SyntheticSeedData.WsCoreId, ObjSysAiGpuAId,
                "Dual-Port 25GbE Fabric NIC A", "Synthetic redundant east-west network interface connected to leaf switches.",
                "Network Engineering Team", "{\"domain\":\"ai-agent\",\"level\":3,\"layer\":\"Network\",\"synthetic\":true}"),

            // Digital Banking expansion
            Obj(ObjGwDigitalWafId, "GW-DIGITAL-WAF", SyntheticSeedData.TypeGatewayId, SyntheticSeedData.WsCoreId, null,
                "Digital Channels Edge WAF", "Synthetic web application firewall and TLS edge gateway for retail & business banking.",
                "Network Engineering Team", "{\"domain\":\"digital-banking\",\"rto\":\"15m\",\"synthetic\":true}"),
            Obj(ObjSvcMobileBffId, "SVC-MOBILE-BFF", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, null,
                "Mobile & Web BFF Service", "Synthetic backend-for-frontend aggregating customer dashboard and assistant APIs.",
                "Digital Channels Team", "{\"domain\":\"digital-banking\",\"synthetic\":true}"),
            Obj(ObjQueChannelEventsId, "QUE-CHANNEL-EVENTS", SyntheticSeedData.TypeQueueId, SyntheticSeedData.WsCoreId, null,
                "Channel Notification Event Bus", "Synthetic asynchronous event stream for push alerts and session audit hooks.",
                "Digital Channels Team", "{\"domain\":\"digital-banking\",\"synthetic\":true}"),

            // Payments expansion (WS-BAMBUCHA-PAYMENTS)
            Obj(ObjGwPayIsoId, "GW-PAY-ISO", SyntheticSeedData.TypeGatewayId, SyntheticSeedData.WsPaymentsId, null,
                "ISO 20022 Clearing Gateway", "Synthetic message gateway exchanging ISO 20022 clearing envelopes.",
                "Payments Engineering", "{\"domain\":\"payments\",\"rto\":\"15m\",\"synthetic\":true}"),
            Obj(ObjSvcPayFraudId, "SVC-PAY-FRAUD", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsPaymentsId, null,
                "Transaction Screening Engine", "Synthetic real-time rules screening service validating outbound payment instructions.",
                "Payments Risk Team", "{\"domain\":\"payments\",\"synthetic\":true}"),
            Obj(ObjDbPaySettlementId, "DB-PAY-SETTLEMENT", SyntheticSeedData.TypeDatabaseId, SyntheticSeedData.WsPaymentsId, null,
                "Payments Settlement Store", "Synthetic transactional PostgreSQL store for clearing batches and settlement journals.",
                "Payments Engineering", "{\"domain\":\"payments\",\"synthetic\":true}"),

            // DC & DR expansion
            Obj(ObjSvcDrReplicatorId, "SVC-DR-REPLICATOR", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, null,
                "Storage & DB Replication Controller", "Synthetic replication orchestrator coordinating synchronous DC-1 to DR-2 mirroring.",
                "Infrastructure & DR Team", "{\"domain\":\"dc-dr\",\"rto\":\"30m\",\"synthetic\":true}"),

            // Core Banking expansion
            Obj(ObjSvcCorePostingId, "SVC-CORE-POSTING", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, null,
                "Core Ledger Posting Engine", "Synthetic double-entry ledger posting service processing authorized balance updates.",
                "Core Data Engineering", "{\"domain\":\"core-banking\",\"rto\":\"15m\",\"synthetic\":true}"),
            Obj(ObjQueLedgerAuditId, "QUE-LEDGER-AUDIT", SyntheticSeedData.TypeQueueId, SyntheticSeedData.WsCoreId, null,
                "Ledger Journal Event Stream", "Synthetic immutable event bus publishing ledger commit notifications.",
                "Core Data Engineering", "{\"domain\":\"core-banking\",\"synthetic\":true}"),

            // Identity expansion
            Obj(ObjSvcMfaPolicyId, "SVC-MFA-POLICY", SyntheticSeedData.TypeServiceId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjSysIdentityId,
                "Adaptive MFA Policy Engine", "Synthetic step-up authentication policy engine evaluating session risk factors.",
                "Identity Platform Team", "{\"domain\":\"identity\",\"rto\":\"15m\",\"synthetic\":true}"),
        };

        var existingObj = await db.CatalogObjects.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in objects)
        {
            if (!existingObj.Contains(item.Id))
            {
                db.CatalogObjects.Add(item);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task UpsertExpandedRelationshipsAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var rels = new[]
        {
            // Jira DC Level 1 + Multilevel
            Rel(RelJira1NfsId, "REL-JIRA-101", RelTypeStoresFilesId, SyntheticSeedData.ObjAppJiraNode1Id, ObjStoJiraNfsId, SyntheticSeedData.WsCoreId, "NFSv4-TLS", "2049", "Shared attachments and plugin home"),
            Rel(RelJira2NfsId, "REL-JIRA-102", RelTypeStoresFilesId, SyntheticSeedData.ObjAppJiraNode2Id, ObjStoJiraNfsId, SyntheticSeedData.WsCoreId, "NFSv4-TLS", "2049", "Shared attachments and plugin home"),
            Rel(RelJiraDbBackupId, "REL-JIRA-103", RelTypeBacksUpToId, SyntheticSeedData.ObjDbJiraSharedId, SyntheticSeedData.ObjDbBackupVaultId, SyntheticSeedData.WsCoreId, "S3-TLS", "443", "Scheduled nightly PostgreSQL archive"),
            Rel(RelJira1TelemetryId, "REL-JIRA-104", RelTypeReportsTelemetryId, SyntheticSeedData.ObjAppJiraNode1Id, ObjSvcTelemetryHubId, SyntheticSeedData.WsCoreId, "OTLP-gRPC", "4317", "Logical telemetry export path"),
            Rel(RelJira2AuthId, "REL-JIRA-105", SyntheticSeedData.RelTypeAuthenticatesViaId, SyntheticSeedData.ObjAppJiraNode2Id, SyntheticSeedData.ObjSvcAuthTokenId, SyntheticSeedData.WsCoreId, "OIDC-HTTPS", "443", "SSO sign-in for Node 02"),
            Rel(RelJiraTomcatCoreId, "REL-JIRA-201", RelTypeRoutesTrafficId, ObjSvcJiraTomcatId, ObjAppJiraCoreId, SyntheticSeedData.WsCoreId, "HTTP-Internal", "8080", "Dispatch servlet requests to Jira Core"),
            Rel(RelJiraCoreRestId, "REL-JIRA-202", SyntheticSeedData.RelTypeCallsApiId, ObjAppJiraCoreId, ObjSvcJiraRestApiId, SyntheticSeedData.WsCoreId, "In-Process", "", "Expose REST issue & board operations"),
            Rel(RelJiraCoreLuceneId, "REL-JIRA-203", RelTypeStoresFilesId, ObjAppJiraCoreId, ObjSvcJiraLuceneId, SyntheticSeedData.WsCoreId, "Local-IO", "", "Update and query local Lucene index"),
            Rel(RelJiraJobsLuceneId, "REL-JIRA-204", RelTypeStoresFilesId, ObjSvcJiraJobsId, ObjSvcJiraLuceneId, SyntheticSeedData.WsCoreId, "Local-IO", "", "Periodic background index optimization"),
            Rel(RelJiraDispWorkflowId, "REL-JIRA-301", SyntheticSeedData.RelTypeCallsApiId, ObjSvcJiraDispatcherId, ObjSvcJiraWorkflowId, SyntheticSeedData.WsCoreId, "Internal-RPC", "", "Invoke workflow state machine"),
            Rel(RelJiraTransPostId, "REL-JIRA-401", SyntheticSeedData.RelTypeCallsApiId, ObjSvcJiraTransitionsId, ObjSvcJiraPostFuncId, SyntheticSeedData.WsCoreId, "Internal-RPC", "", "Run post-functions after validation"),

            // Enterprise AI Agent Level 1 & Multilevel Local Inference + Hardware
            Rel(RelAiAppGwId, "REL-AI-101", RelTypeRoutesTrafficId, SyntheticSeedData.ObjAppAiAgentId, SyntheticSeedData.ObjGwAiApiId, SyntheticSeedData.WsCoreId, "HTTPS-mTLS", "443", "Route assistant ingress to AI API Gateway"),
            Rel(RelAiVecBackupId, "REL-AI-102", RelTypeBacksUpToId, SyntheticSeedData.ObjDbAiVectorIndexId, SyntheticSeedData.ObjDbBackupVaultId, SyntheticSeedData.WsCoreId, "S3-TLS", "443", "Encrypted vector index snapshots"),
            Rel(RelAiVllmAGpuId, "REL-AI-201", SyntheticSeedData.RelTypeDependsOnId, ObjSvcAiVllmAId, ObjSysAiGpuAId, SyntheticSeedData.WsCoreId, "CUDA-PCIe", "", "Execute tensor inference on GPU Server A"),
            Rel(RelAiVllmBGpuId, "REL-AI-202", SyntheticSeedData.RelTypeDependsOnId, ObjSvcAiVllmBId, ObjSysAiGpuAId, SyntheticSeedData.WsCoreId, "CUDA-PCIe", "", "Share active-active inference host"),
            Rel(RelAiVllmARegId, "REL-AI-203", RelTypeStoresFilesId, ObjSvcAiVllmAId, ObjStoAiModelRegId, SyntheticSeedData.WsCoreId, "OCI-HTTPS", "443", "Pull signed model weights at boot"),
            Rel(RelAiNicCpuId, "REL-AI-301", RelTypeRoutesTrafficId, ObjHwAiNicAId, ObjHwAiCpuRamId, SyntheticSeedData.WsCoreId, "PCIe-Gen4", "", "Ingest inference batches over 25GbE fabric"),
            Rel(RelAiCpuGpuId, "REL-AI-302", SyntheticSeedData.RelTypeCallsApiId, ObjHwAiCpuRamId, ObjHwAiGpuL40sId, SyntheticSeedData.WsCoreId, "PCIe-Gen4", "", "Schedule prompt tensors onto 4× GPUs"),
            Rel(RelAiCpuNvmeId, "REL-AI-303", RelTypeStoresFilesId, ObjHwAiCpuRamId, ObjHwAiNvmeAId, SyntheticSeedData.WsCoreId, "NVMe", "", "Load warm model layers from NVMe mirror"),

            // Digital Banking v2
            Rel(RelWafDigitalId, "REL-CH-101", RelTypeRoutesTrafficId, ObjGwDigitalWafId, SyntheticSeedData.ObjAppDigitalBankingId, SyntheticSeedData.WsCoreId, "HTTPS-TLS1.3", "443", "Filter and route customer web/mobile sessions"),
            Rel(RelDigitalBffId, "REL-CH-102", SyntheticSeedData.RelTypeCallsApiId, SyntheticSeedData.ObjAppDigitalBankingId, ObjSvcMobileBffId, SyntheticSeedData.WsCoreId, "REST-HTTPS", "8443", "Aggregate channel dashboard payloads"),
            Rel(RelBffEventsId, "REL-CH-103", SyntheticSeedData.RelTypePublishesToId, ObjSvcMobileBffId, ObjQueChannelEventsId, SyntheticSeedData.WsCoreId, "AMQP-TLS", "5671", "Publish customer notification events"),

            // Payments v2 (WS-BAMBUCHA-PAYMENTS)
            Rel(RelIsoSwitchId, "REL-PAY-101", RelTypeRoutesTrafficId, ObjGwPayIsoId, SyntheticSeedData.ObjAppPaymentSwitchId, SyntheticSeedData.WsPaymentsId, "ISO20022-mTLS", "8443", "Forward clearing messages to switch"),
            Rel(RelSwitchFraudId, "REL-PAY-102", SyntheticSeedData.RelTypeCallsApiId, SyntheticSeedData.ObjAppPaymentSwitchId, ObjSvcPayFraudId, SyntheticSeedData.WsPaymentsId, "gRPC-mTLS", "9090", "Evaluate payment risk rules"),
            Rel(RelSwitchSettleId, "REL-PAY-103", SyntheticSeedData.RelTypeReadsWritesId, SyntheticSeedData.ObjAppPaymentSwitchId, ObjDbPaySettlementId, SyntheticSeedData.WsPaymentsId, "PostgreSQL-TLS", "5432", "Persist payment clearing journals"),

            // DC & DR v2
            Rel(RelDrRepPrimaryId, "REL-DR-101", RelTypeReplicatesToId, SyntheticSeedData.ObjSysDcPrimaryId, ObjSvcDrReplicatorId, SyntheticSeedData.WsCoreId, "FC-IP-TLS", "3260", "Stream synchronous journal blocks"),
            Rel(RelDrRepStandbyId, "REL-DR-102", RelTypeReplicatesToId, ObjSvcDrReplicatorId, SyntheticSeedData.ObjSysDcStandbyId, SyntheticSeedData.WsCoreId, "FC-IP-TLS", "3260", "Mirror blocks to DR-2 standby cluster"),
            Rel(RelDrTelemetryId, "REL-DR-103", RelTypeReportsTelemetryId, SyntheticSeedData.ObjSysDcPrimaryId, ObjSvcTelemetryHubId, SyntheticSeedData.WsCoreId, "OTLP-gRPC", "4317", "Logical telemetry export path"),

            // Core Banking v2
            Rel(RelDigitalPostingId, "REL-CORE-101", SyntheticSeedData.RelTypeCallsApiId, SyntheticSeedData.ObjAppDigitalBankingId, ObjSvcCorePostingId, SyntheticSeedData.WsCoreId, "gRPC-mTLS", "9443", "Submit authorized ledger transfer instructions"),
            Rel(RelPostingLedgerId, "REL-CORE-102", SyntheticSeedData.RelTypeReadsWritesId, ObjSvcCorePostingId, SyntheticSeedData.ObjDbLedgerCoreId, SyntheticSeedData.WsCoreId, "PostgreSQL-TLS", "5432", "Commit double-entry ledger transactions", DataClassification.Restricted),
            Rel(RelPostingAuditId, "REL-CORE-103", SyntheticSeedData.RelTypePublishesToId, ObjSvcCorePostingId, ObjQueLedgerAuditId, SyntheticSeedData.WsCoreId, "Kafka-TLS", "9093", "Publish ledger posting journal events"),
            Rel(RelLedgerBackupId, "REL-CORE-104", RelTypeBacksUpToId, SyntheticSeedData.ObjDbLedgerCoreId, SyntheticSeedData.ObjDbBackupVaultId, SyntheticSeedData.WsCoreId, "S3-TLS", "443", "Immutable encrypted ledger WAL backups", DataClassification.Restricted),

            // Identity v2
            Rel(RelAuthMfaId, "REL-ID-101", SyntheticSeedData.RelTypeAuthenticatesViaId, SyntheticSeedData.ObjSvcAuthTokenId, ObjSvcMfaPolicyId, SyntheticSeedData.WsCoreId, "REST-mTLS", "8443", "Evaluate step-up MFA policy"),
            Rel(RelAuthTelemetryId, "REL-ID-102", RelTypeReportsTelemetryId, SyntheticSeedData.ObjSvcAuthTokenId, ObjSvcTelemetryHubId, SyntheticSeedData.WsCoreId, "OTLP-gRPC", "4317", "Emit logical identity audit telemetry"),
        };

        var existingRel = await db.CatalogRelationships.Select(x => x.Id).ToHashSetAsync(ct);
        foreach (var item in rels)
        {
            if (!existingRel.Contains(item.Id))
            {
                db.CatalogRelationships.Add(item);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task PublishExpandedV2ReleasesAsync(ExplorerDbContext db, CancellationToken ct)
    {
        var specs = new (Guid DiagramId, Guid ReleaseV2Id, Guid WorkspaceId, string Editor, BuilderDraft Draft, BuilderGraph Snapshot)[]
        {
            // 1. Jira Data Center v2 (8 objects, 9 edges, 4 zones, 6 flow categories!)
            (
                SyntheticSeedData.DiagJiraDcId,
                RelJiraDcV2Id,
                SyntheticSeedData.WsCoreId,
                "editor-core",
                new BuilderDraft(
                    [
                        new(SyntheticSeedData.ObjGwEngProxyId, 60, 210),
                        new(SyntheticSeedData.ObjAppJiraNode1Id, 370, 120),
                        new(SyntheticSeedData.ObjAppJiraNode2Id, 370, 310),
                        new(SyntheticSeedData.ObjDbJiraSharedId, 710, 90),
                        new(ObjStoJiraNfsId, 710, 240),
                        new(SyntheticSeedData.ObjSvcAuthTokenId, 710, 390),
                        new(SyntheticSeedData.ObjDbBackupVaultId, 1050, 90),
                        new(ObjSvcTelemetryHubId, 1050, 240),
                    ],
                    [
                        new(SyntheticSeedData.RelProxyJira1Id, "animated"),
                        new(SyntheticSeedData.RelProxyJira2Id, "animated"),
                        new(SyntheticSeedData.RelJira1DbId, "animated"),
                        new(SyntheticSeedData.RelJira2DbId, "animated"),
                        new(RelJira1NfsId, "animated"),
                        new(RelJira2NfsId, "solid"),
                        new(SyntheticSeedData.RelJira1AuthId, "animated"),
                        new(RelJira2AuthId, "dashed"),
                        new(RelJiraDbBackupId, "animated"),
                        new(RelJira1TelemetryId, "dashed"),
                    ],
                    [
                        new("zone-jira-edge", "EDGE INGRESS", 30, 150, 270, 190, "#0A64C8"),
                        new("zone-jira-cluster", "APPLICATION CLUSTER", 340, 60, 290, 360, "#124184"),
                        new("zone-jira-data", "DATA, STORAGE & IDENTITY", 680, 35, 290, 465, "#A15C0B"),
                        new("zone-jira-shared", "BACKUP & TELEMETRY", 1020, 35, 290, 320, "#087B83"),
                    ]),
                new BuilderGraph(
                    [
                        Node(SyntheticSeedData.ObjGwEngProxyId, 60, 210, "GW-ENG-PROXY", "Engineering Nginx Proxy", "access"),
                        Node(SyntheticSeedData.ObjAppJiraNode1Id, 370, 120, "APP-JIRA-NODE-01", "Jira Data Center Node 01", "api"),
                        Node(SyntheticSeedData.ObjAppJiraNode2Id, 370, 310, "APP-JIRA-NODE-02", "Jira Data Center Node 02", "api"),
                        Node(SyntheticSeedData.ObjDbJiraSharedId, 710, 90, "DB-JIRA-SHARED", "Jira Shared PostgreSQL Store", "data"),
                        Node(ObjStoJiraNfsId, 710, 240, "STO-JIRA-SHARED-HOME", "Jira Shared NFS Storage", "storage"),
                        Node(SyntheticSeedData.ObjSvcAuthTokenId, 710, 390, "SVC-AUTH-TOKEN", "Identity Token Service", "auth"),
                        Node(SyntheticSeedData.ObjDbBackupVaultId, 1050, 90, "DB-BACKUP-VAULT", "Immutable Backup & Archive Vault", "backup"),
                        Node(ObjSvcTelemetryHubId, 1050, 240, "SVC-TELEMETRY-HUB", "Synthetic Telemetry Collector", "monitoring"),
                    ],
                    [
                        Edge(SyntheticSeedData.RelProxyJira1Id, SyntheticSeedData.ObjGwEngProxyId, SyntheticSeedData.ObjAppJiraNode1Id, "Calls API", "access", "animated", "HTTPS", "443"),
                        Edge(SyntheticSeedData.RelProxyJira2Id, SyntheticSeedData.ObjGwEngProxyId, SyntheticSeedData.ObjAppJiraNode2Id, "Calls API", "access", "animated", "HTTPS", "443"),
                        Edge(SyntheticSeedData.RelJira1DbId, SyntheticSeedData.ObjAppJiraNode1Id, SyntheticSeedData.ObjDbJiraSharedId, "Reads / Writes", "data", "animated", "PostgreSQL-TLS", "5432"),
                        Edge(SyntheticSeedData.RelJira2DbId, SyntheticSeedData.ObjAppJiraNode2Id, SyntheticSeedData.ObjDbJiraSharedId, "Reads / Writes", "data", "animated", "PostgreSQL-TLS", "5432"),
                        Edge(RelJira1NfsId, SyntheticSeedData.ObjAppJiraNode1Id, ObjStoJiraNfsId, "Stores Files", "storage", "animated", "NFSv4-TLS", "2049"),
                        Edge(RelJira2NfsId, SyntheticSeedData.ObjAppJiraNode2Id, ObjStoJiraNfsId, "Stores Files", "storage", "solid", "NFSv4-TLS", "2049"),
                        Edge(SyntheticSeedData.RelJira1AuthId, SyntheticSeedData.ObjAppJiraNode1Id, SyntheticSeedData.ObjSvcAuthTokenId, "Authenticates Via", "auth", "animated", "OIDC-HTTPS", "443"),
                        Edge(RelJira2AuthId, SyntheticSeedData.ObjAppJiraNode2Id, SyntheticSeedData.ObjSvcAuthTokenId, "Authenticates Via", "auth", "dashed", "OIDC-HTTPS", "443"),
                        Edge(RelJiraDbBackupId, SyntheticSeedData.ObjDbJiraSharedId, SyntheticSeedData.ObjDbBackupVaultId, "Backs Up To", "backup", "animated", "S3-TLS", "443"),
                        Edge(RelJira1TelemetryId, SyntheticSeedData.ObjAppJiraNode1Id, ObjSvcTelemetryHubId, "Reports Telemetry", "monitoring", "dashed", "OTLP-gRPC", "4317"),
                    ],
                    [
                        new("zone-jira-edge", "EDGE INGRESS", 30, 150, 270, 190, "#0A64C8"),
                        new("zone-jira-cluster", "APPLICATION CLUSTER", 340, 60, 290, 360, "#124184"),
                        new("zone-jira-data", "DATA, STORAGE & IDENTITY", 680, 35, 290, 465, "#A15C0B"),
                        new("zone-jira-shared", "BACKUP & TELEMETRY", 1020, 35, 290, 320, "#087B83"),
                    ])
            ),
            // 2. Enterprise AI Agent v2 (8 Internal objects, 8 edges, 4 zones — safe for viewer-core!)
            (
                SyntheticSeedData.DiagAiAgentId,
                RelAiAgentV2Id,
                SyntheticSeedData.WsCoreId,
                "editor-core",
                new BuilderDraft(
                    [
                        new(SyntheticSeedData.ObjAppAiAgentId, 60, 180),
                        new(SyntheticSeedData.ObjGwAiApiId, 370, 180),
                        new(SyntheticSeedData.ObjSvcAiOrchestratorId, 680, 180),
                        new(SyntheticSeedData.ObjSvcAiGuardrailId, 680, 360),
                        new(SyntheticSeedData.ObjDbAiVectorIndexId, 1010, 80),
                        new(SyntheticSeedData.ObjSvcAiModelGwId, 1010, 240),
                        new(SyntheticSeedData.ObjSvcAuthTokenId, 370, 360),
                        new(SyntheticSeedData.ObjDbBackupVaultId, 1340, 80),
                    ],
                    [
                        new(RelAiAppGwId, "animated"),
                        new(SyntheticSeedData.RelAiAgentAuthId, "animated"),
                        new(SyntheticSeedData.RelAiGwOrchId, "animated"),
                        new(SyntheticSeedData.RelAiOrchGuardId, "animated"),
                        new(SyntheticSeedData.RelAiOrchVectorId, "animated"),
                        new(SyntheticSeedData.RelAiOrchModelId, "animated"),
                        new(RelAiVecBackupId, "dashed"),
                    ],
                    [
                        new("zone-ai-access", "EMPLOYEE ACCESS", 30, 120, 270, 190, "#0A64C8"),
                        new("zone-ai-trust", "TRUST & IDENTITY", 340, 120, 270, 350, "#6145A3"),
                        new("zone-ai-orch", "AGENT ORCHESTRATION", 650, 120, 280, 350, "#124184"),
                        new("zone-ai-model", "KNOWLEDGE & LOCAL INFERENCE", 980, 25, 630, 330, "#A15C0B"),
                    ]),
                new BuilderGraph(
                    [
                        Node(SyntheticSeedData.ObjAppAiAgentId, 60, 180, "APP-AI-AGENT", "Enterprise AI Agent Gateway", "api"),
                        Node(SyntheticSeedData.ObjGwAiApiId, 370, 180, "GW-AI-API", "AI Agent API Gateway", "access"),
                        Node(SyntheticSeedData.ObjSvcAiOrchestratorId, 680, 180, "SVC-AI-ORCHESTRATOR", "AI Agent Orchestrator Service", "api"),
                        Node(SyntheticSeedData.ObjSvcAiGuardrailId, 680, 360, "SVC-AI-GUARDRAIL", "Policy & PII Guardrail Service", "auth"),
                        Node(SyntheticSeedData.ObjDbAiVectorIndexId, 1010, 80, "DB-AI-VECTOR-INDEX", "Enterprise Knowledge Vector Index", "data"),
                        Node(SyntheticSeedData.ObjSvcAiModelGwId, 1010, 240, "SVC-AI-MODEL-GW", "Synthetic Model Gateway", "api"),
                        Node(SyntheticSeedData.ObjSvcAuthTokenId, 370, 360, "SVC-AUTH-TOKEN", "Identity Token Service", "auth"),
                        Node(SyntheticSeedData.ObjDbBackupVaultId, 1340, 80, "DB-BACKUP-VAULT", "Immutable Backup & Archive Vault", "backup"),
                    ],
                    [
                        Edge(RelAiAppGwId, SyntheticSeedData.ObjAppAiAgentId, SyntheticSeedData.ObjGwAiApiId, "Routes Traffic", "access", "animated", "HTTPS-mTLS", "443"),
                        Edge(SyntheticSeedData.RelAiAgentAuthId, SyntheticSeedData.ObjAppAiAgentId, SyntheticSeedData.ObjSvcAuthTokenId, "Authenticates Via", "auth", "animated", "OIDC-HTTPS", "443"),
                        Edge(SyntheticSeedData.RelAiGwOrchId, SyntheticSeedData.ObjGwAiApiId, SyntheticSeedData.ObjSvcAiOrchestratorId, "Calls API", "api", "animated", "gRPC", "9090"),
                        Edge(SyntheticSeedData.RelAiOrchGuardId, SyntheticSeedData.ObjSvcAiOrchestratorId, SyntheticSeedData.ObjSvcAiGuardrailId, "Calls API", "auth", "animated", "REST-HTTPS", "8443"),
                        Edge(SyntheticSeedData.RelAiOrchVectorId, SyntheticSeedData.ObjSvcAiOrchestratorId, SyntheticSeedData.ObjDbAiVectorIndexId, "Reads / Writes", "data", "animated", "PostgreSQL-TLS", "5432"),
                        Edge(SyntheticSeedData.RelAiOrchModelId, SyntheticSeedData.ObjSvcAiOrchestratorId, SyntheticSeedData.ObjSvcAiModelGwId, "Calls API", "api", "animated", "REST-HTTPS", "8443"),
                        Edge(RelAiVecBackupId, SyntheticSeedData.ObjDbAiVectorIndexId, SyntheticSeedData.ObjDbBackupVaultId, "Backs Up To", "backup", "dashed", "S3-TLS", "443"),
                    ],
                    [
                        new("zone-ai-access", "EMPLOYEE ACCESS", 30, 120, 270, 190, "#0A64C8"),
                        new("zone-ai-trust", "TRUST & IDENTITY", 340, 120, 270, 350, "#6145A3"),
                        new("zone-ai-orch", "AGENT ORCHESTRATION", 650, 120, 280, 350, "#124184"),
                        new("zone-ai-model", "KNOWLEDGE & LOCAL INFERENCE", 980, 25, 630, 330, "#A15C0B"),
                    ])
            ),
            // 3. Digital Channels v2 (6 objects, 5 edges, 3 zones)
            (
                SyntheticSeedData.DiagChannelsId,
                RelChannelsV2Id,
                SyntheticSeedData.WsCoreId,
                "editor-core",
                new BuilderDraft(
                    [
                        new(ObjGwDigitalWafId, 60, 180),
                        new(SyntheticSeedData.ObjAppDigitalBankingId, 380, 180),
                        new(ObjSvcMobileBffId, 710, 90),
                        new(SyntheticSeedData.ObjAppAiAgentId, 710, 240),
                        new(SyntheticSeedData.ObjSvcAuthTokenId, 710, 390),
                        new(ObjQueChannelEventsId, 1040, 90),
                    ],
                    [
                        new(RelWafDigitalId, "animated"),
                        new(RelDigitalBffId, "animated"),
                        new(SyntheticSeedData.RelBankingAiChatId, "animated"),
                        new(SyntheticSeedData.RelDigitalBankingAuthId, "animated"),
                        new(RelBffEventsId, "animated"),
                    ],
                    [
                        new("zone-ch-edge", "EDGE SECURITY", 30, 120, 270, 190, "#0A64C8"),
                        new("zone-ch-channels", "CUSTOMER CHANNELS", 350, 120, 280, 190, "#124184"),
                        new("zone-ch-services", "CHANNEL & SHARED SERVICES", 680, 35, 630, 465, "#6145A3"),
                    ]),
                new BuilderGraph(
                    [
                        Node(ObjGwDigitalWafId, 60, 180, "GW-DIGITAL-WAF", "Digital Channels Edge WAF", "access"),
                        Node(SyntheticSeedData.ObjAppDigitalBankingId, 380, 180, "APP-DIGITAL-BANKING", "Bambucha Digital Banking", "api"),
                        Node(ObjSvcMobileBffId, 710, 90, "SVC-MOBILE-BFF", "Mobile & Web BFF Service", "api"),
                        Node(SyntheticSeedData.ObjAppAiAgentId, 710, 240, "APP-AI-AGENT", "Enterprise AI Agent Gateway", "api"),
                        Node(SyntheticSeedData.ObjSvcAuthTokenId, 710, 390, "SVC-AUTH-TOKEN", "Identity Token Service", "auth"),
                        Node(ObjQueChannelEventsId, 1040, 90, "QUE-CHANNEL-EVENTS", "Channel Notification Event Bus", "events"),
                    ],
                    [
                        Edge(RelWafDigitalId, ObjGwDigitalWafId, SyntheticSeedData.ObjAppDigitalBankingId, "Routes Traffic", "access", "animated", "HTTPS-TLS1.3", "443"),
                        Edge(RelDigitalBffId, SyntheticSeedData.ObjAppDigitalBankingId, ObjSvcMobileBffId, "Calls API", "api", "animated", "REST-HTTPS", "8443"),
                        Edge(SyntheticSeedData.RelBankingAiChatId, SyntheticSeedData.ObjAppDigitalBankingId, SyntheticSeedData.ObjAppAiAgentId, "Calls API", "api", "animated", "REST-HTTPS", "443"),
                        Edge(SyntheticSeedData.RelDigitalBankingAuthId, SyntheticSeedData.ObjAppDigitalBankingId, SyntheticSeedData.ObjSvcAuthTokenId, "Authenticates Via", "auth", "animated", "OIDC-HTTPS", "443"),
                        Edge(RelBffEventsId, ObjSvcMobileBffId, ObjQueChannelEventsId, "Publishes Events To", "events", "animated", "AMQP-TLS", "5671"),
                    ],
                    [
                        new("zone-ch-edge", "EDGE SECURITY", 30, 120, 270, 190, "#0A64C8"),
                        new("zone-ch-channels", "CUSTOMER CHANNELS", 350, 120, 280, 190, "#124184"),
                        new("zone-ch-services", "CHANNEL & SHARED SERVICES", 680, 35, 630, 465, "#6145A3"),
                    ])
            ),
            // 4. Payments Switching v2 (WS-BAMBUCHA-PAYMENTS — 5 objects, 4 edges, 3 zones)
            (
                SyntheticSeedData.DiagPaymentsId,
                RelPaymentsV2Id,
                SyntheticSeedData.WsPaymentsId,
                "editor-payments",
                new BuilderDraft(
                    [
                        new(ObjGwPayIsoId, 60, 180),
                        new(SyntheticSeedData.ObjAppPaymentSwitchId, 380, 180),
                        new(ObjSvcPayFraudId, 710, 80),
                        new(ObjDbPaySettlementId, 710, 210),
                        new(SyntheticSeedData.ObjSvcAuthTokenId, 710, 350),
                    ],
                    [
                        new(RelIsoSwitchId, "animated"),
                        new(RelSwitchFraudId, "animated"),
                        new(RelSwitchSettleId, "animated"),
                        new(SyntheticSeedData.RelPaymentSwitchAuthId, "animated"),
                    ],
                    [
                        new("zone-pay-edge", "CLEARING GATEWAY", 30, 120, 270, 190, "#0A64C8"),
                        new("zone-pay-core", "PAYMENT SWITCHING", 350, 120, 280, 190, "#087B83"),
                        new("zone-pay-ctrl", "RISK, SETTLEMENT & IDENTITY", 680, 30, 290, 430, "#6145A3"),
                    ]),
                new BuilderGraph(
                    [
                        Node(ObjGwPayIsoId, 60, 180, "GW-PAY-ISO", "ISO 20022 Clearing Gateway", "access"),
                        Node(SyntheticSeedData.ObjAppPaymentSwitchId, 380, 180, "APP-PAYMENT-SWITCH", "Bambucha Payment Switch", "api"),
                        Node(ObjSvcPayFraudId, 710, 80, "SVC-PAY-FRAUD", "Transaction Screening Engine", "auth"),
                        Node(ObjDbPaySettlementId, 710, 210, "DB-PAY-SETTLEMENT", "Payments Settlement Store", "data"),
                        Node(SyntheticSeedData.ObjSvcAuthTokenId, 710, 350, "SVC-AUTH-TOKEN", "Identity Token Service", "auth"),
                    ],
                    [
                        Edge(RelIsoSwitchId, ObjGwPayIsoId, SyntheticSeedData.ObjAppPaymentSwitchId, "Routes Traffic", "access", "animated", "ISO20022-mTLS", "8443"),
                        Edge(RelSwitchFraudId, SyntheticSeedData.ObjAppPaymentSwitchId, ObjSvcPayFraudId, "Calls API", "api", "animated", "gRPC-mTLS", "9090"),
                        Edge(RelSwitchSettleId, SyntheticSeedData.ObjAppPaymentSwitchId, ObjDbPaySettlementId, "Reads / Writes", "data", "animated", "PostgreSQL-TLS", "5432"),
                        Edge(SyntheticSeedData.RelPaymentSwitchAuthId, SyntheticSeedData.ObjAppPaymentSwitchId, SyntheticSeedData.ObjSvcAuthTokenId, "Authenticates Via", "auth", "animated", "OIDC-mTLS", "443"),
                    ],
                    [
                        new("zone-pay-edge", "CLEARING GATEWAY", 30, 120, 270, 190, "#0A64C8"),
                        new("zone-pay-core", "PAYMENT SWITCHING", 350, 120, 280, 190, "#087B83"),
                        new("zone-pay-ctrl", "RISK, SETTLEMENT & IDENTITY", 680, 30, 290, 430, "#6145A3"),
                    ])
            ),
            // 5. Data Center & DR v2 (6 objects, 6 edges, 3 zones)
            (
                SyntheticSeedData.DiagDcDrId,
                RelDcDrV2Id,
                SyntheticSeedData.WsCoreId,
                "editor-core",
                new BuilderDraft(
                    [
                        new(SyntheticSeedData.ObjGwDrFailoverId, 60, 190),
                        new(SyntheticSeedData.ObjSysDcPrimaryId, 380, 95),
                        new(ObjSvcDrReplicatorId, 710, 190),
                        new(SyntheticSeedData.ObjSysDcStandbyId, 380, 300),
                        new(SyntheticSeedData.ObjDbBackupVaultId, 710, 70),
                        new(ObjSvcTelemetryHubId, 710, 330),
                    ],
                    [
                        new(SyntheticSeedData.RelDrPrimaryId, "animated"),
                        new(SyntheticSeedData.RelDrStandbyId, "dashed"),
                        new(SyntheticSeedData.RelPrimaryBackupId, "animated"),
                        new(RelDrRepPrimaryId, "animated"),
                        new(RelDrRepStandbyId, "animated"),
                        new(RelDrTelemetryId, "dashed"),
                    ],
                    [
                        new("zone-dr-edge", "ROUTING EDGE", 30, 130, 270, 190, "#0A64C8"),
                        new("zone-dr-dc", "PRIMARY & STANDBY DC", 350, 40, 280, 370, "#124184"),
                        new("zone-dr-bak", "REPLICATION, BACKUP & TELEMETRY", 680, 25, 300, 420, "#A15C0B"),
                    ]),
                new BuilderGraph(
                    [
                        Node(SyntheticSeedData.ObjGwDrFailoverId, 60, 190, "GW-DR-FAILOVER", "Global Traffic Failover Gateway", "access"),
                        Node(SyntheticSeedData.ObjSysDcPrimaryId, 380, 95, "SYS-DC-PRIMARY", "Primary Data Center Cluster (DC-1)", "access"),
                        Node(SyntheticSeedData.ObjSysDcStandbyId, 380, 300, "SYS-DC-STANDBY", "Disaster Recovery Cluster (DR-2)", "access"),
                        Node(ObjSvcDrReplicatorId, 710, 190, "SVC-DR-REPLICATOR", "Storage & DB Replication Controller", "replication"),
                        Node(SyntheticSeedData.ObjDbBackupVaultId, 710, 70, "DB-BACKUP-VAULT", "Immutable Backup & Archive Vault", "backup"),
                        Node(ObjSvcTelemetryHubId, 710, 330, "SVC-TELEMETRY-HUB", "Synthetic Telemetry Collector", "monitoring"),
                    ],
                    [
                        Edge(SyntheticSeedData.RelDrPrimaryId, SyntheticSeedData.ObjGwDrFailoverId, SyntheticSeedData.ObjSysDcPrimaryId, "Depends On", "access", "animated", "HTTPS", "443"),
                        Edge(SyntheticSeedData.RelDrStandbyId, SyntheticSeedData.ObjGwDrFailoverId, SyntheticSeedData.ObjSysDcStandbyId, "Depends On", "access", "dashed", "HTTPS", "443"),
                        Edge(SyntheticSeedData.RelPrimaryBackupId, SyntheticSeedData.ObjSysDcPrimaryId, SyntheticSeedData.ObjDbBackupVaultId, "Backs Up To", "backup", "animated", "S3-TLS", "443"),
                        Edge(RelDrRepPrimaryId, SyntheticSeedData.ObjSysDcPrimaryId, ObjSvcDrReplicatorId, "Replicates To", "replication", "animated", "FC-IP-TLS", "3260"),
                        Edge(RelDrRepStandbyId, ObjSvcDrReplicatorId, SyntheticSeedData.ObjSysDcStandbyId, "Replicates To", "replication", "animated", "FC-IP-TLS", "3260"),
                        Edge(RelDrTelemetryId, SyntheticSeedData.ObjSysDcPrimaryId, ObjSvcTelemetryHubId, "Reports Telemetry", "monitoring", "dashed", "OTLP-gRPC", "4317"),
                    ],
                    [
                        new("zone-dr-edge", "ROUTING EDGE", 30, 130, 270, 190, "#0A64C8"),
                        new("zone-dr-dc", "PRIMARY & STANDBY DC", 350, 40, 280, 370, "#124184"),
                        new("zone-dr-bak", "REPLICATION, BACKUP & TELEMETRY", 680, 25, 300, 420, "#A15C0B"),
                    ])
            ),
            // 6. Core Ledger v2 (Restricted — 5 objects, 5 edges, 3 zones)
            (
                SyntheticSeedData.DiagCoreLedgerId,
                RelCoreLedgerV2Id,
                SyntheticSeedData.WsCoreId,
                "editor-core",
                new BuilderDraft(
                    [
                        new(SyntheticSeedData.ObjAppDigitalBankingId, 60, 160),
                        new(ObjSvcCorePostingId, 380, 160),
                        new(SyntheticSeedData.ObjDbLedgerCoreId, 710, 90),
                        new(ObjQueLedgerAuditId, 710, 250),
                        new(SyntheticSeedData.ObjDbBackupVaultId, 1040, 90),
                    ],
                    [
                        new(RelDigitalPostingId, "animated"),
                        new(SyntheticSeedData.RelDigitalBankingLedgerId, "solid"),
                        new(RelPostingLedgerId, "animated"),
                        new(RelPostingAuditId, "animated"),
                        new(RelLedgerBackupId, "dashed"),
                    ],
                    [
                        new("zone-ledger-app", "CHANNELS", 30, 100, 270, 190, "#0A64C8"),
                        new("zone-ledger-proc", "CORE POSTING ENGINE", 350, 100, 280, 190, "#124184"),
                        new("zone-ledger-db", "LEDGER DATA & ARCHIVE", 680, 35, 630, 330, "#A15C0B"),
                    ]),
                new BuilderGraph(
                    [
                        Node(SyntheticSeedData.ObjAppDigitalBankingId, 60, 160, "APP-DIGITAL-BANKING", "Bambucha Digital Banking", "api"),
                        Node(ObjSvcCorePostingId, 380, 160, "SVC-CORE-POSTING", "Core Ledger Posting Engine", "api"),
                        Node(SyntheticSeedData.ObjDbLedgerCoreId, 710, 90, "DB-LEDGER-CORE", "Core Ledger PostgreSQL Cluster", "data", DataClassification.Restricted),
                        Node(ObjQueLedgerAuditId, 710, 250, "QUE-LEDGER-AUDIT", "Ledger Journal Event Stream", "events"),
                        Node(SyntheticSeedData.ObjDbBackupVaultId, 1040, 90, "DB-BACKUP-VAULT", "Immutable Backup & Archive Vault", "backup"),
                    ],
                    [
                        Edge(RelDigitalPostingId, SyntheticSeedData.ObjAppDigitalBankingId, ObjSvcCorePostingId, "Calls API", "api", "animated", "gRPC-mTLS", "9443"),
                        Edge(SyntheticSeedData.RelDigitalBankingLedgerId, SyntheticSeedData.ObjAppDigitalBankingId, SyntheticSeedData.ObjDbLedgerCoreId, "Reads / Writes", "data", "solid", "PostgreSQL-TLS", "5432", DataClassification.Restricted),
                        Edge(RelPostingLedgerId, ObjSvcCorePostingId, SyntheticSeedData.ObjDbLedgerCoreId, "Reads / Writes", "data", "animated", "PostgreSQL-TLS", "5432", DataClassification.Restricted),
                        Edge(RelPostingAuditId, ObjSvcCorePostingId, ObjQueLedgerAuditId, "Publishes Events To", "events", "animated", "Kafka-TLS", "9093"),
                        Edge(RelLedgerBackupId, SyntheticSeedData.ObjDbLedgerCoreId, SyntheticSeedData.ObjDbBackupVaultId, "Backs Up To", "backup", "dashed", "S3-TLS", "443", DataClassification.Restricted),
                    ],
                    [
                        new("zone-ledger-app", "CHANNELS", 30, 100, 270, 190, "#0A64C8"),
                        new("zone-ledger-proc", "CORE POSTING ENGINE", 350, 100, 280, 190, "#124184"),
                        new("zone-ledger-db", "LEDGER DATA & ARCHIVE", 680, 35, 630, 330, "#A15C0B"),
                    ])
            ),
            // 7. Enterprise Identity & Access v2 (5 objects, 4 edges, 3 zones)
            (
                SyntheticSeedData.DiagIdentityId,
                RelIdentityV2Id,
                SyntheticSeedData.WsCoreId,
                "editor-core",
                new BuilderDraft(
                    [
                        new(SyntheticSeedData.ObjGwSsoEdgeId, 60, 170),
                        new(SyntheticSeedData.ObjSvcAuthTokenId, 380, 170),
                        new(ObjSvcMfaPolicyId, 710, 70),
                        new(SyntheticSeedData.ObjDbIdentityDirId, 710, 200),
                        new(ObjSvcTelemetryHubId, 710, 335),
                    ],
                    [
                        new(SyntheticSeedData.RelSsoAuthId, "animated"),
                        new(RelAuthMfaId, "animated"),
                        new(SyntheticSeedData.RelAuthDirId, "animated"),
                        new(RelAuthTelemetryId, "dashed"),
                    ],
                    [
                        new("zone-id-edge", "SSO EDGE", 30, 110, 270, 190, "#0A64C8"),
                        new("zone-id-core", "IDENTITY LAYER", 350, 110, 280, 190, "#6145A3"),
                        new("zone-id-dir", "MFA, DIRECTORY & AUDIT", 680, 25, 290, 425, "#B4232B"),
                    ]),
                new BuilderGraph(
                    [
                        Node(SyntheticSeedData.ObjGwSsoEdgeId, 60, 170, "GW-SSO-EDGE", "Enterprise SSO Edge Gateway", "access"),
                        Node(SyntheticSeedData.ObjSvcAuthTokenId, 380, 170, "SVC-AUTH-TOKEN", "Identity Token Service", "auth"),
                        Node(ObjSvcMfaPolicyId, 710, 70, "SVC-MFA-POLICY", "Adaptive MFA Policy Engine", "auth"),
                        Node(SyntheticSeedData.ObjDbIdentityDirId, 710, 200, "DB-IDENTITY-DIR", "Enterprise Directory Store", "data"),
                        Node(ObjSvcTelemetryHubId, 710, 335, "SVC-TELEMETRY-HUB", "Synthetic Telemetry Collector", "monitoring"),
                    ],
                    [
                        Edge(SyntheticSeedData.RelSsoAuthId, SyntheticSeedData.ObjGwSsoEdgeId, SyntheticSeedData.ObjSvcAuthTokenId, "Calls API", "access", "animated", "OIDC-HTTPS", "443"),
                        Edge(RelAuthMfaId, SyntheticSeedData.ObjSvcAuthTokenId, ObjSvcMfaPolicyId, "Authenticates Via", "auth", "animated", "REST-mTLS", "8443"),
                        Edge(SyntheticSeedData.RelAuthDirId, SyntheticSeedData.ObjSvcAuthTokenId, SyntheticSeedData.ObjDbIdentityDirId, "Reads / Writes", "data", "animated", "LDAPS", "636"),
                        Edge(RelAuthTelemetryId, SyntheticSeedData.ObjSvcAuthTokenId, ObjSvcTelemetryHubId, "Reports Telemetry", "monitoring", "dashed", "OTLP-gRPC", "4317"),
                    ],
                    [
                        new("zone-id-edge", "SSO EDGE", 30, 110, 270, 190, "#0A64C8"),
                        new("zone-id-core", "IDENTITY LAYER", 350, 110, 280, 190, "#6145A3"),
                        new("zone-id-dir", "MFA, DIRECTORY & AUDIT", 680, 25, 290, 425, "#B4232B"),
                    ])
            ),
        };

        foreach (var spec in specs)
        {
            var diagramExists = (await db.Database.SqlQuery<int>($"""
                SELECT COUNT(*)::int AS "Value" FROM builder_diagrams WHERE id = {spec.DiagramId}
                """).ToListAsync(ct)).Single() > 0;
            if (!diagramExists)
            {
                continue;
            }

            var v2Exists = (await db.Database.SqlQuery<int>($"""
                SELECT COUNT(*)::int AS "Value" FROM builder_releases WHERE id = {spec.ReleaseV2Id}
                """).ToListAsync(ct)).Single() > 0;
            if (v2Exists)
            {
                continue;
            }

            var draftJson = JsonSerializer.Serialize(spec.Draft, WebJson);
            var snapshotJson = JsonSerializer.Serialize(spec.Snapshot, WebJson);

            // Insert immutable v2 release without modifying historical v1 release!
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO builder_releases (id, diagram_id, version, request_key, publisher, published_at, snapshot)
                VALUES ({spec.ReleaseV2Id}, {spec.DiagramId}, 2, {spec.ReleaseV2Id}, {spec.Editor}, {SeedV2Timestamp}, CAST({snapshotJson} AS jsonb))
                """, ct);

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE builder_diagrams
                SET draft = CAST({draftJson} AS jsonb),
                    active_release = {spec.ReleaseV2Id},
                    version = 3,
                    last_editor = {spec.Editor}
                WHERE id = {spec.DiagramId}
                """, ct);

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM published_diagram_edges WHERE diagram_id = {spec.DiagramId};
                DELETE FROM published_diagram_nodes WHERE diagram_id = {spec.DiagramId};
                """, ct);

            foreach (var node in spec.Snapshot.Nodes)
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO published_diagram_nodes (
                        diagram_id, release_id, release_version, workspace_id, object_id, snapshot_classification)
                    VALUES ({spec.DiagramId}, {spec.ReleaseV2Id}, 2, {spec.WorkspaceId}, {node.ObjectId}, {node.Classification})
                    ON CONFLICT (diagram_id, object_id) DO NOTHING
                    """, ct);
            }

            foreach (var edge in spec.Snapshot.Edges)
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO published_diagram_edges (
                        diagram_id, release_id, release_version, published_at, workspace_id,
                        relationship_id, source_object_id, target_object_id, flow_style, snapshot_classification)
                    VALUES ({spec.DiagramId}, {spec.ReleaseV2Id}, 2, {SeedV2Timestamp}, {spec.WorkspaceId},
                        {edge.RelationshipId}, {edge.SourceId}, {edge.TargetId}, {edge.Style}, {edge.Classification})
                    ON CONFLICT (diagram_id, relationship_id) DO NOTHING
                    """, ct);
            }
        }
    }

    private static CatalogObject Obj(
        Guid id,
        string key,
        Guid typeId,
        Guid workspaceId,
        Guid? parentId,
        string title,
        string desc,
        string owner,
        string attributesJson,
        DataClassification classification = DataClassification.Internal) =>
        new()
        {
            Id = id,
            ObjectKey = key,
            ObjectTypeId = typeId,
            WorkspaceId = workspaceId,
            ParentObjectId = parentId,
            Title = title,
            Description = desc,
            OwnerTeam = owner,
            Environment = "Synthetic",
            Classification = classification,
            Lifecycle = RecordLifecycle.Active,
            AttributesJson = attributesJson,
            RowVersion = 1,
            CreatedAtUtc = SeedV2Timestamp,
            UpdatedAtUtc = SeedV2Timestamp,
        };

    private static CatalogRelationship Rel(
        Guid id,
        string key,
        Guid typeId,
        Guid sourceId,
        Guid targetId,
        Guid workspaceId,
        string protocol,
        string port,
        string purpose,
        DataClassification classification = DataClassification.Internal) =>
        new()
        {
            Id = id,
            RelationshipKey = key,
            RelationshipTypeId = typeId,
            SourceObjectId = sourceId,
            TargetObjectId = targetId,
            WorkspaceId = workspaceId,
            Protocol = protocol,
            ChannelOrPort = port,
            Purpose = purpose,
            Criticality = "High",
            Classification = classification,
            Lifecycle = RecordLifecycle.Active,
            RowVersion = 1,
            CreatedAtUtc = SeedV2Timestamp,
            UpdatedAtUtc = SeedV2Timestamp,
        };

    private static BuilderNode Node(
        Guid objectId,
        double x,
        double y,
        string key,
        string title,
        string category,
        DataClassification classification = DataClassification.Internal) =>
        new(objectId, x, y, key, title, category, 1, (int)classification);

    private static BuilderEdge Edge(
        Guid relId,
        Guid sourceId,
        Guid targetId,
        string type,
        string category,
        string style,
        string protocol,
        string port,
        DataClassification classification = DataClassification.Internal) =>
        new(relId, sourceId, targetId, type, category, style, 1, (int)classification, protocol, port);
}
