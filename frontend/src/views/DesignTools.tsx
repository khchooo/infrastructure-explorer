import { useEffect, useMemo, useState } from 'react';
import { catalogApi } from '../api/client';
import type {
  CatalogObjectSummary,
  DevIdentitySummary,
  ObjectTypeDto,
  RelationshipTypeDto,
} from '../api/types';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

type ToolTab = 'types' | 'hierarchy' | 'relationships';

export default function DesignTools() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [tab, setTab] = useState<ToolTab>('types');
  const [objectTypes, setObjectTypes] = useState<ObjectTypeDto[]>([]);
  const [relationshipTypes, setRelationshipTypes] = useState<RelationshipTypeDto[]>([]);
  const [objects, setObjects] = useState<CatalogObjectSummary[]>([]);
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${s.designToolsTitle} — ${tc.appTitle}`;
  }, [s.designToolsTitle, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((list) => {
        setIdentities(list);
        setUser(list[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, []);

  useEffect(() => {
    if (!user) return;
    let active = true;
    Promise.all([
      catalogApi.listObjectTypes(user),
      catalogApi.listRelationshipTypes(user),
      catalogApi.listObjects(user, {}),
    ])
      .then(([ots, rts, objs]) => {
        if (!active) return;
        setObjectTypes(ots);
        setRelationshipTypes(rts);
        setObjects(objs);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user]);

  const childrenByParent = useMemo(() => {
    const map = new Map<string, CatalogObjectSummary[]>();
    for (const obj of objects) {
      const parentKey = obj.parentObjectId ?? '__root__';
      const list = map.get(parentKey) ?? [];
      list.push(obj);
      map.set(parentKey, list);
    }
    return map;
  }, [objects]);

  const renderTree = (parentId: string, depth: number) => {
    const nodes = childrenByParent.get(parentId) ?? [];
    if (nodes.length === 0) return null;
    return (
      <ul style={{ listStyle: 'none', paddingLeft: depth === 0 ? 0 : 20, margin: '6px 0' }}>
        {nodes.map((node) => (
          <li key={node.id} style={{ marginBottom: 6 }}>
            <div className="rel-item">
              <span>
                <strong>{node.title}</strong> <span className="obj-key">{node.objectKey}</span>{' '}
                <span className="ash-nav-pill">{node.objectTypeKey}</span>
              </span>
              <a href={`/object-detail?id=${encodeURIComponent(node.id)}&user=${encodeURIComponent(user)}`}>
                {messages.catalog.openDetailedView} →
              </a>
            </div>
            {renderTree(node.id, depth + 1)}
          </li>
        ))}
      </ul>
    );
  };

  return (
    <AppShell
      activePath="/design-tools"
      breadcrumb={s.designToolsTitle}
      skipToId="design-tools-main"
      skipLabel={s.designToolsTitle}
      identities={identities}
      user={user}
      onUserChange={setUser}
    >
      <main id="design-tools-main" tabIndex={-1}>
        <section className="ash-hero">
          <div>
            <span className="eyebrow">{s.designToolsEyebrow}</span>
            <h1>{s.designToolsTitle}</h1>
            <p>{s.designToolsSubtitle}</p>
          </div>
          <div className="ash-segmented" role="tablist" aria-label={s.designToolsTitle}>
            <button type="button" role="tab" aria-selected={tab === 'types'} onClick={() => setTab('types')}>
              {s.tabObjectTypes} ({objectTypes.length})
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={tab === 'hierarchy'}
              onClick={() => setTab('hierarchy')}
            >
              {s.tabHierarchy} ({objects.length})
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={tab === 'relationships'}
              onClick={() => setTab('relationships')}
            >
              {s.tabRelationships} ({relationshipTypes.length})
            </button>
          </div>
        </section>

        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        {tab === 'types' && (
          <div className="ash-table-wrap">
            <table className="ash-table">
              <thead>
                <tr>
                  <th>{messages.builder.objectKey}</th>
                  <th>{messages.builder.objectName}</th>
                  <th>{messages.map.categoriesLabel}</th>
                  <th>Allowed Parents</th>
                </tr>
              </thead>
              <tbody>
                {objectTypes.map((ot) => (
                  <tr key={ot.id}>
                    <td className="obj-key">{ot.key}</td>
                    <td>
                      <strong>{ot.name}</strong>
                    </td>
                    <td>
                      <span className="ash-badge">{ot.category}</span>
                    </td>
                    <td>{ot.allowedParentTypeKeys.join(', ') || 'Root'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {tab === 'hierarchy' && <section className="panel">{renderTree('__root__', 0)}</section>}

        {tab === 'relationships' && (
          <div className="ash-table-wrap">
            <table className="ash-table">
              <thead>
                <tr>
                  <th>{messages.builder.objectKey}</th>
                  <th>{messages.builder.relationshipType}</th>
                  <th>{s.trafficFlows}</th>
                  <th>Allowed Source → Target</th>
                </tr>
              </thead>
              <tbody>
                {relationshipTypes.map((rt) => (
                  <tr key={rt.id}>
                    <td className="obj-key">{rt.key}</td>
                    <td>
                      <strong>{rt.name}</strong>
                    </td>
                    <td>
                      <span className="ash-badge">{rt.defaultFlowCategory}</span>
                    </td>
                    <td>
                      {rt.allowedSourceTypeKeys.join(', ')} → {rt.allowedTargetTypeKeys.join(', ')}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </main>
    </AppShell>
  );
}
