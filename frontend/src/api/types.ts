export interface WorkspaceGrant {
  workspaceId: string;
  workspaceKey: string;
  role: 'Viewer' | 'Editor' | 'Admin';
  clearance: 'Internal' | 'Restricted' | 'HighlyRestricted';
}

export interface DevIdentitySummary {
  userId: string;
  displayName: string;
  title: string;
  canRevealSensitive: boolean;
  workspaceGrants: WorkspaceGrant[];
}

export interface WorkspaceDto {
  id: string;
  key: string;
  name: string;
  description: string;
  defaultClassification: string;
  callerRole: 'Viewer' | 'Editor' | 'Admin';
  callerClearance: 'Internal' | 'Restricted' | 'HighlyRestricted';
}

export interface ObjectTypeDto {
  attributeSchemaJson?: string;
  id: string;
  key: string;
  name: string;
  category: string;
  allowedParentTypeKeys: string[];
  schemaVersion: number;
}

export interface RelationshipTypeDto {
  id: string;
  key: string;
  name: string;
  allowedSourceTypeKeys: string[];
  allowedTargetTypeKeys: string[];
  defaultFlowCategory: string;
  isDirected: boolean;
}

export interface CatalogObjectSummary {
  id: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  objectTypeName: string;
  category: string;
  workspaceId: string;
  workspaceKey: string;
  workspaceName: string;
  parentObjectId: string | null;
  parentObjectKey: string | null;
  ownerTeam: string;
  environment: string;
  classification: 'Internal' | 'Restricted' | 'HighlyRestricted';
  lifecycle: string;
  isReusedViaGrant: boolean;
  hasSensitiveFields: boolean;
  sensitiveFieldsRevealed: boolean;
  sensitiveEndpoint: string | null;
  sensitiveNotes: string | null;
  rowVersion: number;
  updatedAtUtc: string;
}

export interface ChildObjectRef {
  id: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  category: string;
  classification: string;
}

export interface ReuseGrantDto {
  id: string;
  objectId: string;
  objectKey: string;
  targetWorkspaceId: string;
  targetWorkspaceKey: string;
  targetWorkspaceName: string;
  grantedBy: string;
  reason: string;
  isActive: boolean;
  createdAtUtc: string;
  expiresAtUtc: string | null;
}

export interface RelationshipDto {
  id: string;
  relationshipKey: string;
  sourceObjectId: string;
  sourceObjectKey: string;
  sourceObjectTitle: string;
  targetObjectId: string;
  targetObjectKey: string;
  targetObjectTitle: string;
  relationshipTypeKey: string;
  relationshipTypeName: string;
  flowCategory: string;
  workspaceId: string;
  workspaceKey: string;
  protocol: string;
  channelOrPort: string;
  purpose: string;
  criticality: string;
  classification: string;
  hasSensitiveDetails: boolean;
  sensitiveFieldsRevealed: boolean;
  sensitiveDetails: string | null;
  rowVersion: number;
}

export interface CatalogObjectDetail {
  object: CatalogObjectSummary;
  description: string;
  attributesJson: string;
  canEdit: boolean;
  canManageReuseGrants: boolean;
  directChildren: ChildObjectRef[];
  outgoingRelationships: RelationshipDto[];
  incomingRelationships: RelationshipDto[];
  reuseGrants: ReuseGrantDto[];
}

export interface CreateObjectPayload {
  objectKey: string;
  title: string;
  description: string;
  objectTypeKey: string;
  workspaceId: string;
  parentObjectId: string | null;
  ownerTeam: string;
  environment: string;
  classification: 'Internal' | 'Restricted' | 'HighlyRestricted';
  sensitiveEndpoint?: string | null;
  sensitiveNotes?: string | null;
  attributesJson?: string;
}

export interface CreateRelationshipPayload {
  relationshipKey: string;
  sourceObjectId: string;
  targetObjectId: string;
  relationshipTypeKey: string;
  workspaceId: string;
  protocol: string;
  channelOrPort: string;
  purpose: string;
  criticality: string;
  classification: 'Internal' | 'Restricted' | 'HighlyRestricted';
  sensitiveDetails?: string | null;
}

export interface ApiErrorPayload {
  code: string;
  message: string;
  detail?: string;
}

export interface NodeProvenanceDto {
  diagramId: string;
  diagramTitle: string;
  workspaceId: string;
  workspaceKey: string;
  releaseId: string;
  releaseVersion: number;
}

export interface EdgeProvenanceDto extends NodeProvenanceDto {
  publishedAtUtc: string;
}

export interface EnterpriseMapNodeDto {
  objectId: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  category: string;
  workspaceId: string;
  workspaceKey: string;
  ownerTeam: string;
  classification: string;
  isReusedAcrossDiagrams: boolean;
  isReusedViaGrant: boolean;
  publishedDiagramCount: number;
  upstreamCount: number;
  downstreamCount: number;
  hasMoreUpstream: boolean;
  hasMoreDownstream: boolean;
  provenance: NodeProvenanceDto[];
}

export interface EnterpriseMapEdgeDto {
  relationshipId: string;
  relationshipKey: string;
  sourceObjectId: string;
  targetObjectId: string;
  relationshipTypeKey: string;
  relationshipTypeName: string;
  category: string;
  protocol: string;
  channelOrPort: string;
  criticality: string;
  style: 'solid' | 'dashed' | 'animated';
  provenance: EdgeProvenanceDto[];
}

export interface EnterpriseMapBoundsDto {
  maxNodes: number;
  maxDepth: number;
  direction: 'both' | 'upstream' | 'downstream';
}

export interface EnterpriseMapResponseDto {
  mode: string;
  nodes: EnterpriseMapNodeDto[];
  edges: EnterpriseMapEdgeDto[];
  truncated: boolean;
  appliedBounds: EnterpriseMapBoundsDto;
}

export interface EnterpriseMapSearchHitDto {
  objectId: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  category: string;
  workspaceKey: string;
  publishedDiagramCount: number;
}

export interface DomainMapMemberObjectDto {
  objectId: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  category: string;
  isShared: boolean;
}

export interface EnterpriseDomainSummaryDto {
  diagramId: string;
  title: string;
  workspaceId: string;
  workspaceKey: string;
  releaseId: string;
  releaseVersion: number;
  publishedAtUtc: string;
  objectCount: number;
  relationshipCount: number;
  sharedObjectCount: number;
  objects: DomainMapMemberObjectDto[];
}

export interface SharedDomainObjectDto {
  objectId: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  category: string;
  workspaceId: string;
  workspaceKey: string;
  ownerTeam: string;
  classification: string;
  isReusedViaGrant: boolean;
  publishedDiagramCount: number;
  domains: NodeProvenanceDto[];
}

export interface DomainObjectMembershipDto {
  diagramId: string;
  objectId: string;
}

export interface EnterpriseDomainMapDto {
  mode: string;
  publishedDiagramCount: number;
  canonicalObjectCount: number;
  sharedObjectCount: number;
  domains: EnterpriseDomainSummaryDto[];
  sharedObjects: SharedDomainObjectDto[];
  memberships: DomainObjectMembershipDto[];
}

export interface AncestorCrumbDto {
  id: string;
  objectKey: string;
  title: string;
}

export interface ScopedInternalChildDto {
  id: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  category: string;
  ownerTeam: string;
  classification: string;
  directChildCount: number;
  providedApiCount: number;
}

export interface ScopedInternalEdgeDto {
  relationshipId: string;
  relationshipKey: string;
  sourceObjectId: string;
  targetObjectId: string;
  relationshipTypeKey: string;
  relationshipTypeName: string;
  category: string;
  protocol: string;
  channelOrPort: string;
  criticality: string;
}

export interface ScopedExternalDependencyDto {
  relationshipId: string;
  relationshipKey: string;
  direction: 'upstream' | 'downstream';
  counterpartyId: string;
  counterpartyKey: string;
  counterpartyTitle: string;
  counterpartyTypeKey: string;
  counterpartyCategory: string;
  relationshipTypeKey: string;
  relationshipTypeName: string;
  protocol: string;
  channelOrPort: string;
  criticality: string;
}

export interface ApiConsumerSummaryDto {
  objectId: string;
  objectKey: string;
  title: string;
  usagePurpose: string;
}

export interface ApiContractDto {
  id: string;
  apiKey: string;
  name: string;
  protocol: string;
  contractVersion: string;
  endpointPattern: string;
  authScheme: string;
  description: string;
  ownerTeam: string;
  workspaceId: string;
  workspaceKey: string;
  providerObjectId: string;
  providerObjectKey: string;
  providerObjectTitle: string;
  classification: string;
  consumers: ApiConsumerSummaryDto[];
}

export interface CreateApiContractPayload {
  apiKey: string;
  name: string;
  protocol: string;
  contractVersion: string;
  endpointPattern: string;
  authScheme: string;
  description: string;
  ownerTeam: string;
  providerObjectId: string;
  classification: 'Internal' | 'Restricted' | 'HighlyRestricted';
}

export interface ScopedObjectDetailDto {
  object: CatalogObjectSummary;
  description: string;
  canEdit: boolean;
  parentChain: AncestorCrumbDto[];
  internalChildren: ScopedInternalChildDto[];
  internalEdges: ScopedInternalEdgeDto[];
  externalUpstream: ScopedExternalDependencyDto[];
  externalDownstream: ScopedExternalDependencyDto[];
  providedApis: ApiContractDto[];
  consumedApis: ApiContractDto[];
  publishedDiagrams: NodeProvenanceDto[];
}

export interface BuilderZoneDto {
  id: string;
  label: string;
  x: number;
  y: number;
  width: number;
  height: number;
  color?: string | null;
}

export interface PortfolioPreviewNodeDto {
  objectId: string;
  objectKey: string;
  title: string;
  category: string;
}

export interface PortfolioDomainCardDto {
  diagramId: string;
  title: string;
  workspaceId: string;
  workspaceKey: string;
  workspaceName: string;
  releaseId: string;
  releaseVersion: number;
  publishedAtUtc: string;
  nodeCount: number;
  edgeCount: number;
  zoneCount: number;
  canEdit: boolean;
  previewNodes: PortfolioPreviewNodeDto[];
  description?: string | null;
  rto?: string | null;
}

export interface BrowseCategoryCountDto {
  categoryKey: string;
  count: number;
}

export interface PortfolioAuditItemDto {
  id: string;
  actorId: string;
  action: string;
  targetType: string;
  targetId: string | null;
  outcome: string;
  detailsRedacted: string;
  occurredAtUtc: string;
}

export interface PortfolioOverviewDto {
  publishedDiagramCount: number;
  canonicalObjectCount: number;
  apiContractCount: number;
  ownershipTeamCount: number;
  domains: PortfolioDomainCardDto[];
  browseCategories: BrowseCategoryCountDto[];
  recentChanges: PortfolioAuditItemDto[];
}

export interface GlobalSearchObjectHitDto {
  id: string;
  objectKey: string;
  title: string;
  objectTypeKey: string;
  category: string;
  workspaceKey: string;
  ownerTeam: string;
}

export interface GlobalSearchDiagramHitDto {
  id: string;
  title: string;
  workspaceKey: string;
  activeRelease: string | null;
  canEdit: boolean;
}

export interface GlobalSearchApiHitDto {
  id: string;
  apiKey: string;
  name: string;
  protocol: string;
  endpointPattern: string;
  providerObjectId: string;
  providerObjectKey: string;
}

export interface GlobalSearchResultDto {
  objects: GlobalSearchObjectHitDto[];
  diagrams: GlobalSearchDiagramHitDto[];
  apis: GlobalSearchApiHitDto[];
}
