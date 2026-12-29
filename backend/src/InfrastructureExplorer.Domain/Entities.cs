namespace InfrastructureExplorer.Domain;

public sealed class Workspace
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DataClassification DefaultClassification { get; set; } = DataClassification.Internal;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<CatalogObject> Objects { get; set; } = [];
    public ICollection<CatalogRelationship> Relationships { get; set; } = [];
}

public sealed class ObjectType
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "api";
    public string[] AllowedParentTypeKeys { get; set; } = [];
    public int SchemaVersion { get; set; } = 1;
    public string AttributeSchemaJson { get; set; } = "{}";
    public bool IsActive { get; set; } = true;
}

public sealed class CatalogObject
{
    public Guid Id { get; set; }
    public string ObjectKey { get; set; } = string.Empty;
    public Guid ObjectTypeId { get; set; }
    public ObjectType ObjectType { get; set; } = null!;
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;
    public Guid? ParentObjectId { get; set; }
    public CatalogObject? ParentObject { get; set; }
    public ICollection<CatalogObject> Children { get; set; } = [];

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OwnerTeam { get; set; } = string.Empty;
    public string Environment { get; set; } = "Synthetic";
    public DataClassification Classification { get; set; } = DataClassification.Internal;
    public RecordLifecycle Lifecycle { get; set; } = RecordLifecycle.Active;

    // Restricted fields — NEVER serialized unless explicit authorized reveal is active.
    public string? SensitiveEndpoint { get; set; }
    public string? SensitiveNotes { get; set; }

    public string AttributesJson { get; set; } = "{}";
    public int RowVersion { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<CatalogRelationship> OutgoingRelationships { get; set; } = [];
    public ICollection<CatalogRelationship> IncomingRelationships { get; set; } = [];
    public ICollection<ObjectReuseGrant> ReuseGrants { get; set; } = [];
}

public sealed class RelationshipType
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string[] AllowedSourceTypeKeys { get; set; } = [];
    public string[] AllowedTargetTypeKeys { get; set; } = [];
    public string DefaultFlowCategory { get; set; } = "api";
    public bool IsDirected { get; set; } = true;
}

public sealed class CatalogRelationship
{
    public Guid Id { get; set; }
    public string RelationshipKey { get; set; } = string.Empty;
    public Guid SourceObjectId { get; set; }
    public CatalogObject SourceObject { get; set; } = null!;
    public Guid TargetObjectId { get; set; }
    public CatalogObject TargetObject { get; set; } = null!;
    public Guid RelationshipTypeId { get; set; }
    public RelationshipType RelationshipType { get; set; } = null!;
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public string Protocol { get; set; } = string.Empty;
    public string ChannelOrPort { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string Criticality { get; set; } = "Standard";
    public DataClassification Classification { get; set; } = DataClassification.Internal;
    public string? SensitiveDetails { get; set; }
    public RecordLifecycle Lifecycle { get; set; } = RecordLifecycle.Active;
    public int RowVersion { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ObjectReuseGrant
{
    public Guid Id { get; set; }
    public Guid ObjectId { get; set; }
    public CatalogObject Object { get; set; } = null!;
    public Guid TargetWorkspaceId { get; set; }
    public Workspace TargetWorkspace { get; set; } = null!;
    public string GrantedBy { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }

    public bool IsCurrentlyEffective(DateTime utcNow) =>
        IsActive && (!ExpiresAtUtc.HasValue || ExpiresAtUtc.Value > utcNow);
}

public sealed class AuditEvent
{
    public Guid Id { get; set; }
    public string ActorId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }
    public Guid? WorkspaceId { get; set; }
    public string Outcome { get; set; } = "Allowed";
    public string DetailsRedacted { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public string AuthScheme { get; set; } = "SyntheticDevAuth";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
