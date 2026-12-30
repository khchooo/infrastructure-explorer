import { type AuthConfigDto, clearAccessToken, getAccessToken } from './authSession';
import type {
  AdminReuseGrantDto,
  ApiContractDto,
  ApiErrorPayload,
  AuditLogPageDto,
  AuthMethodSettingsDto,
  BuiltInRoleDto,
  CatalogObjectDetail,
  CatalogObjectSummary,
  CompleteSetupPayload,
  CreateApiContractPayload,
  CreateObjectPayload,
  CreateRelationshipPayload,
  DemoImportResultDto,
  DependencyRuleDto,
  DevIdentitySummary,
  EnterpriseDomainMapDto,
  EnterpriseMapResponseDto,
  EnterpriseMapSearchHitDto,
  GlobalSearchResultDto,
  JiraAssetsResponseDto,
  JiraIntegrationStatusDto,
  JiraObjectSummaryDto,
  JiraOverlayResponseDto,
  JiraSyncResultDto,
  JiraTechDebtResponseDto,
  LdapConfigDto,
  LdapGroupRoleMappingDto,
  LdapPreviewGroupDto,
  LdapPreviewUserDto,
  LdapSyncRunDto,
  LdapTestAuthResultDto,
  LdapTestConnectionResultDto,
  LiveStatusAdapterHealthDto,
  LiveStatusSnapshotResponseDto,
  LocalAuthSessionDto,
  LocalLoginPayload,
  ManagedUserDto,
  MonitoringCheckMappingDto,
  ObjectLiveStatusDto,
  ObjectTypeDto,
  PortfolioOverviewDto,
  PresentationDeckDto,
  PresentationPlaybackDto,
  PresentationSlideDto,
  RelationshipDto,
  RelationshipTypeDto,
  ReuseGrantDto,
  SanitizedArchitectureExportDto,
  ScopedObjectDetailDto,
  SecurityPostureDto,
  SensitiveRevealStatusDto,
  SetupStatusDto,
  SimulationEvaluationResponseDto,
  SimulationScenarioDto,
  WorkspaceDto,
} from './types';

export class ApiClientError extends Error {
  status: number;
  code: string;

  constructor(status: number, payload: ApiErrorPayload) {
    super(payload.message || `HTTP ${status}`);
    this.status = status;
    this.code = payload.code || 'API_ERROR';
  }
}

export async function request<T>(path: string, devUserId: string | null, init?: RequestInit): Promise<T> {
  const headers: Record<string, string> = {
    ...(init?.body ? { 'Content-Type': 'application/json' } : {}),
    ...(init?.headers as Record<string, string> | undefined),
  };
  const bearerToken = getAccessToken();
  if (bearerToken) {
    headers.Authorization = `Bearer ${bearerToken}`;
  } else if (devUserId) {
    headers['X-Dev-User'] = devUserId;
  }

  const res = await fetch(path, {
    ...init,
    headers,
    cache: 'no-store',
  });

  if (!res.ok) {
    if (res.status === 401 && bearerToken) {
      clearAccessToken();
    }
    let payload: ApiErrorPayload = { code: `HTTP_${res.status}`, message: res.statusText };
    const rawText = await res.text().catch(() => '');
    if (rawText) {
      try {
        payload = JSON.parse(rawText) as ApiErrorPayload;
      } catch {
        payload = { code: `HTTP_${res.status}`, message: `${res.statusText}: ${rawText.slice(0, 160)}` };
      }
    }
    throw new ApiClientError(res.status, payload);
  }

  return (await res.json()) as T;
}

export const catalogApi = {
  getAuthConfig: () => request<AuthConfigDto>('/api/v1/auth/config', null),
  getCurrentUser: () => request<DevIdentitySummary>('/api/v1/me', null),
  listDevIdentities: async (): Promise<DevIdentitySummary[]> => {
    // In production OIDC mode, /api/v1/dev/identities is not mounted (404); resolve active principal via /api/v1/me.
    if (getAccessToken()) {
      try {
        return [await request<DevIdentitySummary>('/api/v1/me', null)];
      } catch {
        return [];
      }
    }
    try {
      return await request<DevIdentitySummary[]>('/api/v1/dev/identities', null);
    } catch (err) {
      if (err instanceof ApiClientError && (err.status === 404 || err.status === 401)) {
        try {
          return [await request<DevIdentitySummary>('/api/v1/me', null)];
        } catch {
          return [];
        }
      }
      throw err;
    }
  },
  listWorkspaces: (userId: string) => request<WorkspaceDto[]>('/api/v1/workspaces', userId),
  listObjectTypes: (userId: string) => request<ObjectTypeDto[]>('/api/v1/object-types', userId),
  listRelationshipTypes: (userId: string) =>
    request<RelationshipTypeDto[]>('/api/v1/relationship-types', userId),

  listObjects: (
    userId: string,
    params: { search?: string; workspaceId?: string; type?: string; revealSensitive?: boolean },
  ) => {
    const qs = new URLSearchParams();
    if (params.search?.trim()) qs.set('search', params.search.trim());
    if (params.workspaceId) qs.set('workspaceId', params.workspaceId);
    if (params.type) qs.set('type', params.type);
    if (params.revealSensitive) qs.set('revealSensitive', 'true');
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<CatalogObjectSummary[]>(`/api/v1/objects${suffix}`, userId);
  },

  getObjectDetail: (userId: string, id: string, revealSensitive: boolean) => {
    const suffix = revealSensitive ? '?revealSensitive=true' : '';
    return request<CatalogObjectDetail>(`/api/v1/objects/${id}${suffix}`, userId);
  },

  createObject: (userId: string, body: CreateObjectPayload) =>
    request<CatalogObjectDetail>('/api/v1/objects', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  cloneObject: (
    userId: string,
    id: string,
    body: { objectKey: string; title: string; workspaceId: string },
  ) =>
    request<CatalogObjectDetail>(`/api/v1/objects/${id}/clone`, userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  moveObject: (userId: string, id: string, newParentObjectId: string | null, expectedRowVersion: number) =>
    request<CatalogObjectDetail>(`/api/v1/objects/${id}/move`, userId, {
      method: 'POST',
      body: JSON.stringify({ newParentObjectId, expectedRowVersion }),
    }),

  createRelationship: (userId: string, body: CreateRelationshipPayload) =>
    request<RelationshipDto>('/api/v1/relationships', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  createReuseGrant: (userId: string, objectId: string, targetWorkspaceId: string, reason: string) =>
    request<ReuseGrantDto>(`/api/v1/objects/${objectId}/reuse-grants`, userId, {
      method: 'POST',
      body: JSON.stringify({ targetWorkspaceId, reason }),
    }),
};

export const enterpriseMapApi = {
  getOverview: (
    userId: string,
    params: {
      search?: string;
      workspaceId?: string;
      categories?: string[];
      relationshipType?: string;
      limit?: number;
    },
  ) => {
    const qs = new URLSearchParams();
    if (params.search?.trim()) qs.set('search', params.search.trim());
    if (params.workspaceId) qs.set('workspaceId', params.workspaceId);
    if (params.relationshipType) qs.set('relationshipType', params.relationshipType);
    if (params.limit) qs.set('limit', String(params.limit));
    for (const cat of params.categories ?? []) {
      qs.append('category', cat);
    }
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<EnterpriseMapResponseDto>(`/api/v1/enterprise-map${suffix}`, userId);
  },

  getDependencies: (
    userId: string,
    objectId: string,
    params: {
      direction?: 'both' | 'upstream' | 'downstream';
      depth?: number;
      categories?: string[];
      relationshipType?: string;
      excludeObjectIds?: string[];
      limit?: number;
    },
  ) => {
    const qs = new URLSearchParams();
    if (params.direction) qs.set('direction', params.direction);
    if (params.depth) qs.set('depth', String(params.depth));
    if (params.relationshipType) qs.set('relationshipType', params.relationshipType);
    if (params.limit) qs.set('limit', String(params.limit));
    for (const cat of params.categories ?? []) {
      qs.append('category', cat);
    }
    for (const id of params.excludeObjectIds ?? []) {
      qs.append('excludeObjectIds', id);
    }
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<EnterpriseMapResponseDto>(
      `/api/v1/enterprise-map/dependencies/${objectId}${suffix}`,
      userId,
    );
  },

  search: (
    userId: string,
    params: { q: string; workspaceId?: string; categories?: string[]; limit?: number },
  ) => {
    const qs = new URLSearchParams();
    if (params.q.trim()) qs.set('q', params.q.trim());
    if (params.workspaceId) qs.set('workspaceId', params.workspaceId);
    if (params.limit) qs.set('limit', String(params.limit));
    for (const cat of params.categories ?? []) {
      qs.append('category', cat);
    }
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<EnterpriseMapSearchHitDto[]>(`/api/v1/enterprise-map/search${suffix}`, userId);
  },

  getDomainMap: (userId: string) => request<EnterpriseDomainMapDto>('/api/v1/enterprise-map/domains', userId),
};

export const objectDetailApi = {
  getScopedDetail: (userId: string, objectId: string) =>
    request<ScopedObjectDetailDto>(`/api/v1/objects/${objectId}/scoped-detail`, userId),

  listApis: (userId: string, params?: { search?: string; workspaceId?: string; objectId?: string }) => {
    const qs = new URLSearchParams();
    if (params?.search?.trim()) qs.set('search', params.search.trim());
    if (params?.workspaceId) qs.set('workspaceId', params.workspaceId);
    if (params?.objectId) qs.set('objectId', params.objectId);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<ApiContractDto[]>(`/api/v1/apis${suffix}`, userId);
  },

  createApi: (userId: string, body: CreateApiContractPayload) =>
    request<ApiContractDto>('/api/v1/apis', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  linkConsumer: (userId: string, apiId: string, consumerObjectId: string, usagePurpose: string) =>
    request<ApiContractDto>(`/api/v1/apis/${apiId}/consumers`, userId, {
      method: 'POST',
      body: JSON.stringify({ consumerObjectId, usagePurpose }),
    }),
};

export const portfolioApi = {
  getOverview: (userId: string) => request<PortfolioOverviewDto>('/api/v1/portfolio/overview', userId),

  globalSearch: (userId: string, q: string, limit = 12) => {
    const qs = new URLSearchParams();
    if (q.trim()) qs.set('q', q.trim());
    qs.set('limit', String(limit));
    return request<GlobalSearchResultDto>(`/api/v1/search?${qs.toString()}`, userId);
  },
};

export const jiraIntegrationApi = {
  getStatus: (userId: string) =>
    request<JiraIntegrationStatusDto>('/api/v1/integrations/jira/status', userId),

  listAssets: (userId: string, params?: { status?: string; search?: string; objectId?: string }) => {
    const qs = new URLSearchParams();
    if (params?.status) qs.set('status', params.status);
    if (params?.search?.trim()) qs.set('search', params.search.trim());
    if (params?.objectId) qs.set('objectId', params.objectId);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<JiraAssetsResponseDto>(`/api/v1/integrations/jira/assets${suffix}`, userId);
  },

  listTechDebt: (
    userId: string,
    params?: {
      severity?: string;
      status?: string;
      category?: string;
      search?: string;
      objectId?: string;
      includeResolved?: boolean;
    },
  ) => {
    const qs = new URLSearchParams();
    if (params?.severity) qs.set('severity', params.severity);
    if (params?.status) qs.set('status', params.status);
    if (params?.category) qs.set('category', params.category);
    if (params?.search?.trim()) qs.set('search', params.search.trim());
    if (params?.objectId) qs.set('objectId', params.objectId);
    if (params?.includeResolved !== undefined) {
      qs.set('includeResolved', String(params.includeResolved));
    }
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<JiraTechDebtResponseDto>(`/api/v1/integrations/jira/tech-debt${suffix}`, userId);
  },

  getObjectSummary: (userId: string, objectId: string) =>
    request<JiraObjectSummaryDto>(`/api/v1/integrations/jira/objects/${objectId}`, userId),

  getOverlay: (userId: string, objectIds?: string[]) => {
    const qs = new URLSearchParams();
    for (const id of objectIds ?? []) {
      qs.append('objectIds', id);
    }
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<JiraOverlayResponseDto>(`/api/v1/integrations/jira/overlay${suffix}`, userId);
  },

  runSync: (
    userId: string,
    body: {
      target?: 'all' | 'assets' | 'tech_debt';
      dryRun?: boolean;
      scenario?: 'baseline' | 'key_rename' | 'outage';
    },
  ) =>
    request<JiraSyncResultDto>('/api/v1/integrations/jira/sync', userId, {
      method: 'POST',
      body: JSON.stringify({
        target: body.target ?? 'all',
        dryRun: body.dryRun ?? false,
        scenario: body.scenario ?? 'baseline',
      }),
    }),
};

export const liveStatusApi = {
  getHealth: (userId: string) =>
    request<LiveStatusAdapterHealthDto>('/api/v1/integrations/live-status/health', userId),

  getSnapshot: (
    userId: string,
    params?: { objectIds?: string[]; scenario?: 'baseline' | 'all_stale' | 'outage' },
  ) => {
    const qs = new URLSearchParams();
    for (const id of params?.objectIds ?? []) {
      qs.append('objectIds', id);
    }
    if (params?.scenario) qs.set('scenario', params.scenario);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<LiveStatusSnapshotResponseDto>(
      `/api/v1/integrations/live-status/objects${suffix}`,
      userId,
    );
  },

  getObjectStatus: (userId: string, objectId: string, scenario?: 'baseline' | 'all_stale' | 'outage') => {
    const suffix = scenario ? `?scenario=${encodeURIComponent(scenario)}` : '';
    return request<ObjectLiveStatusDto>(
      `/api/v1/integrations/live-status/objects/${objectId}${suffix}`,
      userId,
    );
  },

  listMappings: (userId: string, objectId?: string) => {
    const suffix = objectId ? `?objectId=${encodeURIComponent(objectId)}` : '';
    return request<MonitoringCheckMappingDto[]>(`/api/v1/integrations/live-status/mappings${suffix}`, userId);
  },

  upsertMapping: (
    userId: string,
    body: {
      objectId: string;
      externalCheckId: string;
      checkDisplayName: string;
      freshnessTtlSeconds: number;
      sourceName?: string;
    },
  ) =>
    request<MonitoringCheckMappingDto>('/api/v1/integrations/live-status/mappings', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  deleteMapping: (userId: string, mappingId: string) =>
    request<boolean>(`/api/v1/integrations/live-status/mappings/${mappingId}`, userId, {
      method: 'DELETE',
    }),
};

export const adminSecurityApi = {
  getSecurityPosture: (userId: string) =>
    request<SecurityPostureDto>('/api/v1/admin/security-posture', userId),

  queryAudit: (
    userId: string,
    params?: {
      action?: string;
      outcome?: string;
      actorId?: string;
      search?: string;
      limit?: number;
    },
  ) => {
    const qs = new URLSearchParams();
    if (params?.action) qs.set('action', params.action);
    if (params?.outcome) qs.set('outcome', params.outcome);
    if (params?.actorId?.trim()) qs.set('actorId', params.actorId.trim());
    if (params?.search?.trim()) qs.set('search', params.search.trim());
    if (params?.limit) qs.set('limit', String(params.limit));
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<AuditLogPageDto>(`/api/v1/admin/audit${suffix}`, userId);
  },

  listReuseGrants: (userId: string) => request<AdminReuseGrantDto[]>('/api/v1/admin/reuse-grants', userId),

  revokeReuseGrant: (userId: string, grantId: string, reason?: string) =>
    request<AdminReuseGrantDto>(`/api/v1/admin/reuse-grants/${grantId}/revoke`, userId, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),

  getRevealStatus: (userId: string) =>
    request<SensitiveRevealStatusDto>('/api/v1/sensitive-access/status', userId),

  requestReveal: (userId: string, reason?: string) =>
    request<SensitiveRevealStatusDto>('/api/v1/sensitive-access/reveal', userId, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),

  hideReveal: (userId: string) =>
    request<SensitiveRevealStatusDto>('/api/v1/sensitive-access/hide', userId, {
      method: 'POST',
    }),

  exportSanitizedArchitecture: (userId: string, workspaceId?: string) =>
    request<SanitizedArchitectureExportDto>('/api/v1/exports/architecture', userId, {
      method: 'POST',
      body: JSON.stringify({ workspaceId: workspaceId ?? null, includeSensitive: false }),
    }),
};

export const simulationApi = {
  listRules: (userId: string, objectId?: string) => {
    const suffix = objectId ? `?objectId=${encodeURIComponent(objectId)}` : '';
    return request<DependencyRuleDto[]>(`/api/v1/dependency-rules${suffix}`, userId);
  },

  createRule: (
    userId: string,
    body: {
      dependentObjectId: string;
      groupName: string;
      isOptional: boolean;
      quorumMode: 'ALL' | 'ANY' | 'K_OF_N';
      quorumK: number;
      providerObjectIds: string[];
      description?: string;
      ownerTeam?: string;
    },
  ) =>
    request<DependencyRuleDto>('/api/v1/dependency-rules', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  deleteRule: (userId: string, ruleId: string) =>
    request<boolean>(`/api/v1/dependency-rules/${ruleId}`, userId, {
      method: 'DELETE',
    }),

  evaluate: (
    userId: string,
    body: {
      failedObjectIds?: string[];
      unknownObjectIds?: string[];
      diagramId?: string | null;
      releaseId?: string | null;
      workspaceId?: string | null;
    },
  ) =>
    request<SimulationEvaluationResponseDto>('/api/v1/simulations/evaluate', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  listScenarios: (userId: string) => request<SimulationScenarioDto[]>('/api/v1/scenarios', userId),

  createScenario: (
    userId: string,
    body: {
      workspaceId: string;
      name: string;
      description?: string;
      diagramId?: string | null;
      pinnedReleaseId?: string | null;
      failedObjectIds?: string[];
      unknownObjectIds?: string[];
      assumptionsNotes?: string;
    },
  ) =>
    request<SimulationScenarioDto>('/api/v1/scenarios', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  deleteScenario: (userId: string, scenarioId: string) =>
    request<boolean>(`/api/v1/scenarios/${scenarioId}`, userId, {
      method: 'DELETE',
    }),

  listPresentations: (userId: string) => request<PresentationDeckDto[]>('/api/v1/presentations', userId),

  createPresentation: (
    userId: string,
    body: { workspaceId: string; title: string; description?: string; isPublished?: boolean },
  ) =>
    request<PresentationDeckDto>('/api/v1/presentations', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  addSlide: (
    userId: string,
    presentationId: string,
    body: {
      title: string;
      speakerNotes?: string;
      diagramId: string;
      pinnedReleaseId: string;
      scenarioId?: string | null;
      highlightObjectId?: string | null;
    },
  ) =>
    request<PresentationSlideDto>(`/api/v1/presentations/${presentationId}/slides`, userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  getPlayback: (userId: string, presentationId: string) =>
    request<PresentationPlaybackDto>(`/api/v1/presentations/${presentationId}/playback`, userId),
};

export const setupApi = {
  getStatus: () => request<SetupStatusDto>('/api/v1/setup/status', null),

  completeSetup: (body: CompleteSetupPayload) =>
    request<LocalAuthSessionDto>('/api/v1/setup/complete', null, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  login: (body: LocalLoginPayload) =>
    request<LocalAuthSessionDto>('/api/v1/auth/login', null, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  logout: () =>
    request<{ loggedOut: boolean }>('/api/v1/auth/logout', null, {
      method: 'POST',
    }),

  importDemo: (userId: string | null = null) =>
    request<DemoImportResultDto>('/api/v1/setup/import-demo', userId, {
      method: 'POST',
    }),
};

export const adminAuthApi = {
  listRoles: (userId: string) => request<BuiltInRoleDto[]>('/api/v1/admin/roles', userId),
  listUsers: (userId: string) => request<ManagedUserDto[]>('/api/v1/admin/users', userId),
  createUser: (
    userId: string,
    body: { username: string; displayName: string; email: string; password: string; systemRole: string },
  ) =>
    request<ManagedUserDto>('/api/v1/admin/users', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),
  updateUser: (
    userId: string,
    targetId: string,
    body: {
      displayName?: string;
      email?: string;
      systemRole?: string;
      isActive?: boolean;
      newPassword?: string;
    },
  ) =>
    request<ManagedUserDto>(`/api/v1/admin/users/${targetId}`, userId, {
      method: 'PATCH',
      body: JSON.stringify(body),
    }),
  getAuthSettings: (userId: string) => request<AuthMethodSettingsDto>('/api/v1/admin/auth/settings', userId),
  updateAuthSettings: (
    userId: string,
    body: {
      localAccountsEnabled: boolean;
      ldapEnabled: boolean;
      oidcEnabled: boolean;
      oidcAuthority: string;
      oidcAudience: string;
      oidcRequireHttps: boolean;
      sessionTtlHours: number;
    },
  ) =>
    request<AuthMethodSettingsDto>('/api/v1/admin/auth/settings', userId, {
      method: 'PUT',
      body: JSON.stringify(body),
    }),
  getLdapConfig: (userId: string) => request<LdapConfigDto>('/api/v1/admin/auth/ldap', userId),
  updateLdapConfig: (userId: string, body: Record<string, unknown>) =>
    request<LdapConfigDto>('/api/v1/admin/auth/ldap', userId, {
      method: 'PUT',
      body: JSON.stringify(body),
    }),
  testLdapConnection: (userId: string) =>
    request<LdapTestConnectionResultDto>('/api/v1/admin/auth/ldap/test-connection', userId, {
      method: 'POST',
    }),
  testLdapAuth: (userId: string, username: string, password: string) =>
    request<LdapTestAuthResultDto>('/api/v1/admin/auth/ldap/test-auth', userId, {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),
  previewLdapUsers: (userId: string, limit = 25) =>
    request<LdapPreviewUserDto[]>(`/api/v1/admin/auth/ldap/preview-users?limit=${limit}`, userId),
  previewLdapGroups: (userId: string, limit = 50) =>
    request<LdapPreviewGroupDto[]>(`/api/v1/admin/auth/ldap/preview-groups?limit=${limit}`, userId),
  syncLdapUsers: (userId: string) =>
    request<LdapSyncRunDto>('/api/v1/admin/auth/ldap/sync', userId, { method: 'POST' }),
  listLdapSyncHistory: (userId: string, limit = 25) =>
    request<LdapSyncRunDto[]>(`/api/v1/admin/auth/ldap/sync-history?limit=${limit}`, userId),
  listLdapRoleMappings: (userId: string) =>
    request<LdapGroupRoleMappingDto[]>('/api/v1/admin/auth/ldap/role-mappings', userId),
  upsertLdapRoleMapping: (
    userId: string,
    body: {
      groupIdentifier: string;
      systemRole: string;
      workspaceKey: string;
      workspaceRole: string;
      clearance: string;
      canRevealSensitive: boolean;
      canReadAudit: boolean;
      canExportSensitive: boolean;
    },
  ) =>
    request<LdapGroupRoleMappingDto>('/api/v1/admin/auth/ldap/role-mappings', userId, {
      method: 'POST',
      body: JSON.stringify(body),
    }),
  deleteLdapRoleMapping: (userId: string, mappingId: string) =>
    request<boolean>(`/api/v1/admin/auth/ldap/role-mappings/${mappingId}`, userId, { method: 'DELETE' }),
};
