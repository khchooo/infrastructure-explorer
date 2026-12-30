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
  canReadAudit?: boolean;
  isAnyWorkspaceAdmin?: boolean;
  canExportSensitive?: boolean;
  hasStepUpMfa?: boolean;
  authScheme?: string;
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

export interface JiraSyncRunSummaryDto {
  id: string;
  connectorKey: string;
  instanceId: string;
  scenarioKey: string;
  isDryRun: boolean;
  status: string;
  recordsSeen: number;
  recordsUpserted: number;
  recordsUnmapped: number;
  recordsConflicted: number;
  errorSummary: string;
  startedAtUtc: string;
  completedAtUtc: string;
  triggeredBy: string;
}

export interface JiraConnectorHealthDto {
  connectorKey: string;
  enabled: boolean;
  connectorMode: string;
  instanceId: string;
  status: string;
  isStale: boolean;
  lastSuccessfulSyncAtUtc: string | null;
  lastAttemptAtUtc: string | null;
  lastError: string;
}

export interface JiraIntegrationStatusDto {
  enabled: boolean;
  connectorMode: string;
  instanceId: string;
  projectKey: string;
  issueType: string;
  readOnly: boolean;
  canSync: boolean;
  assetsConnector: JiraConnectorHealthDto;
  techDebtConnector: JiraConnectorHealthDto;
  recentRuns: JiraSyncRunSummaryDto[];
}

export interface JiraAssetMappingDto {
  id: string;
  jiraInstanceId: string;
  externalAssetId: string;
  externalAssetKey: string;
  assetType: string;
  displayName: string;
  externalOwner: string;
  externalStatus: string;
  canonicalObjectId: string | null;
  canonicalObjectKey: string | null;
  canonicalObjectTitle: string | null;
  canonicalOwnerTeam: string | null;
  mappingStatus: 'Mapped' | 'Unmapped' | 'Conflict' | string;
  conflictNotes: string;
  classification: string;
  sourceUpdatedAtUtc: string;
  lastSyncedAtUtc: string;
  isStale: boolean;
  externalAttributes: Record<string, string>;
}

export interface JiraAssetsResponseDto {
  enabled: boolean;
  health: JiraConnectorHealthDto;
  mappedCount: number;
  unmappedCount: number;
  conflictCount: number;
  items: JiraAssetMappingDto[];
}

export interface JiraRemediationTaskDto {
  issueId: string;
  issueKey: string;
  summary: string;
  status: string;
  eligible: boolean;
  classification: string;
}

export interface JiraLinkedObjectRefDto {
  objectId: string;
  objectKey: string;
  title: string;
  category: string;
  workspaceKey: string;
  primaryDiagramId: string | null;
  primaryReleaseId: string | null;
}

export interface JiraTechDebtItemDto {
  id: string;
  jiraInstanceId: string;
  jiraIssueId: string;
  jiraIssueKey: string;
  jiraProjectKey: string;
  issueType: string;
  summary: string;
  category: string;
  severity: 'Critical' | 'High' | 'Medium' | 'Low' | string;
  lifecycleStatus: string;
  isActive: boolean;
  isOverdue: boolean;
  isDeferredOrAccepted: boolean;
  businessImpact: string;
  ownerTeam: string;
  classification: string;
  targetDateUtc: string | null;
  reviewDateUtc: string | null;
  validationEvidence: string;
  completedEligibleTasks: number;
  totalEligibleTasks: number;
  progressPercent: number | null;
  remediationTasks: JiraRemediationTaskDto[];
  principalEstimate: number | null;
  recurringInterest: number | null;
  costOfDelay: number | null;
  costCurrency: string;
  costPeriod: string;
  costAssumptions: string;
  isUnmapped: boolean;
  sourceCreatedAtUtc: string;
  sourceUpdatedAtUtc: string;
  lastSyncedAtUtc: string;
  isStale: boolean;
  linkedObjects: JiraLinkedObjectRefDto[];
}

export interface JiraTechDebtSummaryDto {
  activeCount: number;
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  overdueCount: number;
  deferredOrAcceptedCount: number;
  resolvedCount: number;
  unmappedCount: number;
  knownPrincipalTotal: number;
  knownRecurringInterestTotal: number;
  unknownCostCount: number;
  costCurrency: string;
}

export interface JiraTechDebtResponseDto {
  enabled: boolean;
  health: JiraConnectorHealthDto;
  summary: JiraTechDebtSummaryDto;
  items: JiraTechDebtItemDto[];
}

export interface JiraObjectSummaryDto {
  enabled: boolean;
  isStale: boolean;
  lastSuccessfulSyncAtUtc: string | null;
  assets: JiraAssetMappingDto[];
  techDebtItems: JiraTechDebtItemDto[];
}

export interface JiraOverlayBadgeDto {
  objectId: string;
  activeDebtCount: number;
  highestSeverity: string;
  isStale: boolean;
}

export interface JiraOverlayResponseDto {
  enabled: boolean;
  isStale: boolean;
  lastSuccessfulSyncAtUtc: string | null;
  badges: JiraOverlayBadgeDto[];
}

export interface JiraSyncPreviewRowDto {
  recordKind: string;
  externalId: string;
  externalKey: string;
  displayName: string;
  action: string;
  mappingStatus: string;
  note: string;
}

export interface JiraSyncResultDto {
  enabled: boolean;
  isDryRun: boolean;
  scenarioKey: string;
  status: string;
  message: string;
  assetsSeen: number;
  assetsUpserted: number;
  assetsUnmapped: number;
  assetsConflicted: number;
  debtSeen: number;
  debtUpserted: number;
  debtUnmapped: number;
  previewRows: JiraSyncPreviewRowDto[];
}

export type NormalizedLiveStatusValue =
  'Operational' | 'Degraded' | 'Unavailable' | 'Maintenance' | 'Unknown' | 'Unmonitored';

export interface MonitoringCheckMappingDto {
  id: string;
  objectId: string;
  objectKey: string;
  objectTitle: string;
  sourceName: string;
  externalCheckId: string;
  checkDisplayName: string;
  freshnessTtlSeconds: number;
  isEnabled: boolean;
  updatedAtUtc: string;
}

export interface LiveStatusCheckEvaluationDto {
  mappingId: string;
  externalCheckId: string;
  checkDisplayName: string;
  sourceName: string;
  normalizedStatus: NormalizedLiveStatusValue | string;
  rawState: string;
  observedAtUtc: string | null;
  fetchedAtUtc: string;
  freshnessTtlSeconds: number;
  ageSeconds: number | null;
  isStale: boolean;
  reason: string;
}

export interface ObjectLiveStatusDto {
  objectId: string;
  objectKey: string;
  title: string;
  category: string;
  workspaceKey: string;
  normalizedStatus: NormalizedLiveStatusValue | string;
  isStale: boolean;
  mappedCheckCount: number;
  observedAtUtc: string | null;
  fetchedAtUtc: string;
  freshnessTtlSeconds: number | null;
  ageSeconds: number | null;
  sourceName: string;
  reason: string;
  checks: LiveStatusCheckEvaluationDto[];
}

export interface LiveStatusSummaryDto {
  operationalCount: number;
  degradedCount: number;
  unavailableCount: number;
  maintenanceCount: number;
  unknownCount: number;
  unmonitoredCount: number;
}

export interface LiveStatusSnapshotResponseDto {
  enabled: boolean;
  adapterAvailable: boolean;
  connectorMode: string;
  sourceName: string;
  scenarioKey: string;
  fetchedAtUtc: string;
  adapterError: string;
  summary: LiveStatusSummaryDto;
  items: ObjectLiveStatusDto[];
}

export interface LiveStatusAdapterHealthDto {
  enabled: boolean;
  connectorMode: string;
  sourceName: string;
  defaultFreshnessTtlSeconds: number;
  readOnly: boolean;
  canManageMappings: boolean;
  authorizedMappedObjectCount: number;
}

export interface AuditEventViewDto {
  id: string;
  actorId: string;
  action: string;
  targetType: string;
  targetId: string | null;
  workspaceId: string | null;
  workspaceKey: string | null;
  outcome: string;
  detailsRedacted: string;
  correlationId: string;
  authScheme: string;
  occurredAtUtc: string;
}

export interface AuditLogPageDto {
  totalMatching: number;
  limit: number;
  availableActions: string[];
  items: AuditEventViewDto[];
}

export interface SensitiveRevealStatusDto {
  isActive: boolean;
  sessionId: string | null;
  grantedAtUtc: string | null;
  expiresAtUtc: string | null;
  remainingSeconds: number;
  stepUpVerified: boolean;
  canRevealSensitive: boolean;
  requireStepUpForReveal: boolean;
  hasStepUpMfa: boolean;
  allowSensitiveExport: boolean;
  canExportSensitive: boolean;
}

export interface SanitizedArchitectureExportDto {
  schemaVersion: string;
  exportedAtUtc: string;
  exportedBy: string;
  authScheme: string;
  correlationId: string;
  sanitized: boolean;
  sensitiveFieldsOmitted: boolean;
  workspaces: { id: string; key: string; name: string; defaultClassification: string }[];
  objects: {
    id: string;
    objectKey: string;
    title: string;
    objectTypeKey: string;
    category: string;
    workspaceId: string;
    workspaceKey: string;
    parentObjectId: string | null;
    ownerTeam: string;
    environment: string;
    classification: string;
    lifecycle: string;
    rowVersion: number;
  }[];
  relationships: {
    id: string;
    relationshipKey: string;
    sourceObjectId: string;
    targetObjectId: string;
    relationshipTypeKey: string;
    workspaceId: string;
    protocol: string;
    channelOrPort: string;
    purpose: string;
    criticality: string;
    classification: string;
  }[];
  publishedDiagrams: {
    diagramId: string;
    activeReleaseId: string;
    releaseNumber: number;
    title: string;
    workspaceId: string;
    workspaceKey: string;
    publishedAtUtc: string;
  }[];
}

export interface AdminReuseGrantDto {
  id: string;
  objectId: string;
  objectKey: string;
  objectTitle: string;
  sourceWorkspaceKey: string;
  targetWorkspaceId: string;
  targetWorkspaceKey: string;
  targetWorkspaceName: string;
  grantedBy: string;
  reason: string;
  isActive: boolean;
  createdAtUtc: string;
  expiresAtUtc: string | null;
  canRevoke: boolean;
}

export interface SecurityPostureDto {
  environment: string;
  authMode: string;
  oidcConfigured: boolean;
  oidcHttpsEnforced: boolean;
  devAuthEnabled: boolean;
  requireStepUpForReveal: boolean;
  revealSessionTtlMinutes: number;
  allowSensitiveExport: boolean;
  auditImmutabilityTriggerActive: boolean;
  securityHeadersActive: boolean;
  jiraIntegrationEnabled: boolean;
  liveStatusEnabled: boolean;
  authorizedAuditEventCount: number;
  activeReuseGrantCount: number;
  openPilotDecisions: string[];
}

export type SimulatedStateValue =
  | 'AssumedAvailable'
  | 'DirectlyFailed'
  | 'Unavailable'
  | 'RedundancyDegraded'
  | 'OptionalDegraded'
  | 'Unknown';

export interface DependencyRuleProviderRefDto {
  objectId: string;
  objectKey: string;
  title: string;
  category: string;
}

export interface DependencyRuleDto {
  id: string;
  workspaceId: string;
  workspaceKey: string;
  dependentObjectId: string;
  dependentObjectKey: string;
  dependentObjectTitle: string;
  groupName: string;
  isOptional: boolean;
  quorumMode: 'ALL' | 'ANY' | 'K_OF_N' | string;
  quorumK: number;
  providers: DependencyRuleProviderRefDto[];
  hasRestrictedProviders: boolean;
  description: string;
  ownerTeam: string;
  version: number;
  createdBy: string;
  updatedAtUtc: string;
  canEdit: boolean;
}

export interface RuleEvaluationEvidenceDto {
  ruleId: string;
  groupName: string;
  isOptional: boolean;
  quorumLabel: string;
  requiredCount: number;
  availableCount: number;
  failedOrUnavailableCount: number;
  unknownCount: number;
  outcome: string;
  reason: string;
}

export interface SimulatedObjectResultDto {
  objectId: string;
  objectKey: string;
  title: string;
  category: string;
  workspaceKey: string;
  state: SimulatedStateValue | string;
  isAssumedBaseline: boolean;
  reasons: string[];
  evidence: RuleEvaluationEvidenceDto[];
}

export interface SimulationSummaryDto {
  assumedAvailableCount: number;
  directlyFailedCount: number;
  unavailableCount: number;
  redundancyDegradedCount: number;
  optionalDegradedCount: number;
  unknownCount: number;
}

export interface SimulationEvaluationResponseDto {
  mode: string;
  isolatedFromRealSystems: boolean;
  mutatesCanonicalState: boolean;
  assumptionsNotice: string;
  evaluatedAtUtc: string;
  diagramId: string | null;
  releaseId: string | null;
  summary: SimulationSummaryDto;
  results: SimulatedObjectResultDto[];
}

export interface SimulationScenarioDto {
  id: string;
  workspaceId: string;
  workspaceKey: string;
  name: string;
  description: string;
  diagramId: string | null;
  diagramTitle: string | null;
  pinnedReleaseId: string | null;
  pinnedReleaseVersion: number | null;
  failedObjectIds: string[];
  unknownObjectIds: string[];
  assumptionsNotes: string;
  createdBy: string;
  updatedAtUtc: string;
  canDelete: boolean;
}

export interface PresentationSlideDto {
  id: string;
  slideOrder: number;
  title: string;
  speakerNotes: string;
  diagramId: string;
  diagramTitle: string;
  pinnedReleaseId: string;
  pinnedReleaseVersion: number;
  pinnedPublishedAtUtc: string;
  scenarioId: string | null;
  scenarioName: string | null;
  highlightObjectId: string | null;
}

export interface PresentationDeckDto {
  id: string;
  workspaceId: string;
  workspaceKey: string;
  title: string;
  description: string;
  isPublished: boolean;
  createdBy: string;
  updatedAtUtc: string;
  canEdit: boolean;
  slides: PresentationSlideDto[];
}

export interface PinnedDiagramGraphNodeDto {
  objectId: string;
  x: number;
  y: number;
  key: string;
  title: string;
  category: string;
}

export interface PinnedDiagramGraphEdgeDto {
  relationshipId: string;
  sourceId: string;
  targetId: string;
  type: string;
  category: string;
  style: 'solid' | 'dashed' | 'animated';
  protocol?: string | null;
  channelOrPort?: string | null;
}

export interface PinnedDiagramVersionDto {
  version: number;
  releaseId: string | null;
  state: string;
  canApprove: boolean;
  graph: {
    nodes: PinnedDiagramGraphNodeDto[];
    edges: PinnedDiagramGraphEdgeDto[];
    zones?: BuilderZoneDto[];
  };
}

export interface PresentationSlidePlaybackDto {
  slide: PresentationSlideDto;
  sensitiveModeForcedOff: boolean;
  pinnedReleaseGraph: PinnedDiagramVersionDto | null;
  simulationOverlay: SimulationEvaluationResponseDto | null;
}

export interface PresentationPlaybackDto {
  presentationId: string;
  title: string;
  description: string;
  workspaceKey: string;
  sensitiveModeForcedOff: boolean;
  slides: PresentationSlidePlaybackDto[];
}

export interface SetupStatusDto {
  setupRequired: boolean;
  setupCompleted: boolean;
  organizationName: string;
  defaultLanguage: string;
  timezone: string;
  defaultWorkspaceId: string | null;
  demoImportAllowed: boolean;
  hasExistingCatalogData: boolean;
  setupCompletedAtUtc: string | null;
}

export interface CompleteSetupPayload {
  installToken: string;
  organizationName: string;
  defaultLanguage: string;
  timezone: string;
  defaultWorkspaceKey: string;
  defaultWorkspaceName: string;
  adminUsername: string;
  adminDisplayName: string;
  adminEmail: string;
  adminPassword: string;
}

export interface LocalLoginPayload {
  username: string;
  password: string;
}

export interface LocalAuthSessionDto {
  accessToken: string;
  expiresAtUtc: string;
  userId: string;
  username: string;
  displayName: string;
  systemRole: string;
  organizationName: string;
  defaultLanguage: string;
  timezone: string;
}

export interface DemoImportResultDto {
  imported: boolean;
  workspaceCount: number;
  objectCount: number;
  diagramCount: number;
  importedAtUtc: string;
}

export interface BuiltInRoleDto {
  roleKey: string;
  displayName: string;
  description: string;
  defaultWorkspaceRole: string;
  defaultClearance: string;
  canManageUsersAndAuth: boolean;
  canEditArchitecture: boolean;
  canPublishArchitecture: boolean;
  canManageIntegrations: boolean;
  canRunSimulation: boolean;
  canReadAudit: boolean;
  canRevealSensitive: boolean;
}

export interface WorkspacePermissionOverrideDto {
  workspaceKey: string;
  role: string;
  clearance: string;
}

export interface ManagedUserDto {
  id: string;
  username: string;
  displayName: string;
  email: string;
  systemRole: string;
  authSource: 'Local' | 'LDAP' | string;
  externalDn: string | null;
  isEmergencyAdmin: boolean;
  isActive: boolean;
  ldapGroups: string[];
  workspaceOverrides: WorkspacePermissionOverrideDto[];
  createdAtUtc: string;
  lastLoginAtUtc: string | null;
}

export interface AuthMethodSettingsDto {
  localAccountsEnabled: boolean;
  ldapEnabled: boolean;
  oidcEnabled: boolean;
  oidcAuthority: string;
  oidcAudience: string;
  oidcRequireHttps: boolean;
  sessionTtlHours: number;
  updatedAtUtc: string;
  updatedBy: string | null;
}

export interface LdapConfigDto {
  enabled: boolean;
  host: string;
  port: number;
  securityMode: 'LDAPS' | 'StartTLS' | 'None' | string;
  hasTrustedCaPem: boolean;
  baseDn: string;
  userSearchBase: string;
  groupSearchBase: string;
  bindDn: string;
  hasBindSecret: boolean;
  bindSecretRedacted: string;
  userSearchFilter: string;
  groupSearchFilter: string;
  usernameAttribute: string;
  displayNameAttribute: string;
  emailAttribute: string;
  groupMembershipAttribute: string;
  allowedGroups: string[];
  connectTimeoutSeconds: number;
  searchTimeoutSeconds: number;
  syncIntervalMinutes: number;
  lastSyncAtUtc: string | null;
  lastSyncStatus: string | null;
  updatedAtUtc: string;
  updatedBy: string | null;
}

export interface LdapTestConnectionResultDto {
  success: boolean;
  elapsedMs: number;
  securityMode: string;
  message: string;
}

export interface LdapTestAuthResultDto {
  authenticated: boolean;
  allowedByGroupPolicy: boolean;
  userDn: string | null;
  displayName: string | null;
  email: string | null;
  resolvedSystemRole: string;
  groups: string[];
  message: string;
}

export interface LdapPreviewUserDto {
  username: string;
  displayName: string;
  email: string;
  dn: string;
  groups: string[];
  allowedByPolicy: boolean;
  resolvedSystemRole: string;
}

export interface LdapPreviewGroupDto {
  name: string;
  dn: string;
  memberCount: number;
}

export interface LdapGroupRoleMappingDto {
  id: string;
  groupIdentifier: string;
  systemRole: string;
  workspaceKey: string;
  workspaceRole: string;
  clearance: string;
  canRevealSensitive: boolean;
  canReadAudit: boolean;
  canExportSensitive: boolean;
  createdAtUtc: string;
}

export interface LdapSyncRunDto {
  id: string;
  triggerMode: string;
  triggeredBy: string;
  status: string;
  usersScanned: number;
  usersCreated: number;
  usersUpdated: number;
  usersDisabled: number;
  errorSummary: string | null;
  startedAtUtc: string;
  completedAtUtc: string | null;
}
