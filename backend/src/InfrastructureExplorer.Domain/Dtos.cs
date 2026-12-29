namespace InfrastructureExplorer.Domain;

public sealed record DevIdentitySummaryDto(
    string UserId,
    string DisplayName,
    string Title,
    bool CanRevealSensitive,
    IReadOnlyList<WorkspaceGrant> WorkspaceGrants,
    bool CanReadAudit = false,
    bool IsAnyWorkspaceAdmin = false,
    bool CanExportSensitive = false,
    bool HasStepUpMfa = false,
    string AuthScheme = "SyntheticDevAuth");

public sealed record WorkspaceDto(
    Guid Id,
    string Key,
    string Name,
    string Description,
    string DefaultClassification,
    string CallerRole,
    string CallerClearance);

public sealed record ObjectTypeDto(
    Guid Id,
    string Key,
    string Name,
    string Category,
    string[] AllowedParentTypeKeys,
    int SchemaVersion,
    string AttributeSchemaJson);

public sealed record CatalogAttributeRule(string Kind, bool Required, string[]? Options, bool CopyOnClone = false);

public sealed record CreateObjectTypeRequest(
    string Key, string Name, string Category, string[]? AllowedParentTypeKeys,
    Dictionary<string, CatalogAttributeRule>? Attributes);

public sealed record RelationshipTypeDto(
    Guid Id,
    string Key,
    string Name,
    string[] AllowedSourceTypeKeys,
    string[] AllowedTargetTypeKeys,
    string DefaultFlowCategory,
    bool IsDirected);

public sealed record CatalogObjectSummaryDto(
    Guid Id,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string ObjectTypeName,
    string Category,
    Guid WorkspaceId,
    string WorkspaceKey,
    string WorkspaceName,
    Guid? ParentObjectId,
    string? ParentObjectKey,
    string OwnerTeam,
    string Environment,
    string Classification,
    string Lifecycle,
    bool IsReusedViaGrant,
    bool HasSensitiveFields,
    bool SensitiveFieldsRevealed,
    string? SensitiveEndpoint,
    string? SensitiveNotes,
    int RowVersion,
    DateTime UpdatedAtUtc);

public sealed record ChildObjectRefDto(
    Guid Id,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    string Classification);

public sealed record ReuseGrantDto(
    Guid Id,
    Guid ObjectId,
    string ObjectKey,
    Guid TargetWorkspaceId,
    string TargetWorkspaceKey,
    string TargetWorkspaceName,
    string GrantedBy,
    string Reason,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? ExpiresAtUtc);

public sealed record RelationshipDto(
    Guid Id,
    string RelationshipKey,
    Guid SourceObjectId,
    string SourceObjectKey,
    string SourceObjectTitle,
    Guid TargetObjectId,
    string TargetObjectKey,
    string TargetObjectTitle,
    string RelationshipTypeKey,
    string RelationshipTypeName,
    string FlowCategory,
    Guid WorkspaceId,
    string WorkspaceKey,
    string Protocol,
    string ChannelOrPort,
    string Purpose,
    string Criticality,
    string Classification,
    bool HasSensitiveDetails,
    bool SensitiveFieldsRevealed,
    string? SensitiveDetails,
    int RowVersion);

public sealed record CatalogObjectDetailDto(
    CatalogObjectSummaryDto Object,
    string Description,
    string AttributesJson,
    bool CanEdit,
    bool CanManageReuseGrants,
    IReadOnlyList<ChildObjectRefDto> DirectChildren,
    IReadOnlyList<RelationshipDto> OutgoingRelationships,
    IReadOnlyList<RelationshipDto> IncomingRelationships,
    IReadOnlyList<ReuseGrantDto> ReuseGrants);

public sealed record CreateObjectRequest(
    string ObjectKey,
    string Title,
    string Description,
    string ObjectTypeKey,
    Guid WorkspaceId,
    Guid? ParentObjectId,
    string OwnerTeam,
    string Environment,
    DataClassification Classification,
    string? SensitiveEndpoint,
    string? SensitiveNotes,
    string? AttributesJson);

public sealed record CloneObjectRequest(string ObjectKey, string Title, Guid WorkspaceId, Guid? ParentObjectId);
public sealed record RetireObjectRequest(int ExpectedRowVersion);

public sealed record UpdateObjectRequest(
    string Title,
    string Description,
    string OwnerTeam,
    string Environment,
    DataClassification Classification,
    string? SensitiveEndpoint,
    string? SensitiveNotes,
    string? AttributesJson,
    int ExpectedRowVersion);

public sealed record MoveObjectRequest(
    Guid? NewParentObjectId,
    int ExpectedRowVersion);

public sealed record CreateRelationshipRequest(
    string RelationshipKey,
    Guid SourceObjectId,
    Guid TargetObjectId,
    string RelationshipTypeKey,
    Guid WorkspaceId,
    string Protocol,
    string ChannelOrPort,
    string Purpose,
    string Criticality,
    DataClassification Classification,
    string? SensitiveDetails);

public sealed record CreateReuseGrantRequest(
    Guid TargetWorkspaceId,
    string Reason,
    DateTime? ExpiresAtUtc);

public sealed record ApiErrorResponse(
    string Code,
    string Message,
    string? Detail = null);

public static class CatalogProjectionMapper
{
    public static CatalogObjectSummaryDto ToSummary(
        CatalogObject obj,
        bool isReusedViaGrant,
        bool revealSensitive,
        string? parentObjectKey,
        bool canInspectSensitive = false)
    {
        var hasSensitive = !string.IsNullOrWhiteSpace(obj.SensitiveEndpoint)
            || !string.IsNullOrWhiteSpace(obj.SensitiveNotes);

        // Server-side default-OFF DTO projection: never include restricted field values unless explicitly revealed.
        return new CatalogObjectSummaryDto(
            Id: obj.Id,
            ObjectKey: obj.ObjectKey,
            Title: obj.Title,
            ObjectTypeKey: obj.ObjectType.Key,
            ObjectTypeName: obj.ObjectType.Name,
            Category: obj.ObjectType.Category,
            WorkspaceId: obj.WorkspaceId,
            WorkspaceKey: obj.Workspace.Key,
            WorkspaceName: obj.Workspace.Name,
            ParentObjectId: parentObjectKey is null ? null : obj.ParentObjectId,
            ParentObjectKey: parentObjectKey,
            OwnerTeam: obj.OwnerTeam,
            Environment: obj.Environment,
            Classification: obj.Classification.ToString(),
            Lifecycle: obj.Lifecycle.ToString(),
            IsReusedViaGrant: isReusedViaGrant,
            HasSensitiveFields: (revealSensitive || canInspectSensitive) && hasSensitive,
            SensitiveFieldsRevealed: revealSensitive && hasSensitive,
            SensitiveEndpoint: revealSensitive ? obj.SensitiveEndpoint : null,
            SensitiveNotes: revealSensitive ? obj.SensitiveNotes : null,
            RowVersion: obj.RowVersion,
            UpdatedAtUtc: obj.UpdatedAtUtc);
    }

    public static RelationshipDto ToRelationshipDto(
        CatalogRelationship rel,
        bool revealSensitive,
        bool canInspectSensitive = false)
    {
        var hasSensitive = !string.IsNullOrWhiteSpace(rel.SensitiveDetails);

        return new RelationshipDto(
            Id: rel.Id,
            RelationshipKey: rel.RelationshipKey,
            SourceObjectId: rel.SourceObjectId,
            SourceObjectKey: rel.SourceObject.ObjectKey,
            SourceObjectTitle: rel.SourceObject.Title,
            TargetObjectId: rel.TargetObjectId,
            TargetObjectKey: rel.TargetObject.ObjectKey,
            TargetObjectTitle: rel.TargetObject.Title,
            RelationshipTypeKey: rel.RelationshipType.Key,
            RelationshipTypeName: rel.RelationshipType.Name,
            FlowCategory: rel.RelationshipType.DefaultFlowCategory,
            WorkspaceId: rel.WorkspaceId,
            WorkspaceKey: rel.Workspace.Key,
            Protocol: rel.Protocol,
            ChannelOrPort: rel.ChannelOrPort,
            Purpose: rel.Purpose,
            Criticality: rel.Criticality,
            Classification: rel.Classification.ToString(),
            HasSensitiveDetails: (revealSensitive || canInspectSensitive) && hasSensitive,
            SensitiveFieldsRevealed: revealSensitive && hasSensitive,
            SensitiveDetails: revealSensitive ? rel.SensitiveDetails : null,
            RowVersion: rel.RowVersion);
    }
}
