# Infrastructure Explorer — Localization Glossary (`EN` / `HY` / `RU`) & Enterprise AI Agent Reference Walkthrough

## 1. Canonical Banking & Architecture Terminology Glossary (`OQ-11` Baseline)

All UI chrome across **Object Catalog** (`/`), **Architecture Builder** (`/builder`), **Enterprise Map & Dependency Explorer** (`/enterprise-map`), and **Scoped Object Detail & API Catalog** (`/object-detail`) is localized using externalized catalogs in:
- `frontend/src/i18n/translations/en.ts` (`EN`)
- `frontend/src/i18n/translations/hy.ts` (`HY`)
- `frontend/src/i18n/translations/ru.ts` (`RU`)

| Domain Concept | English (`EN`) | Armenian (`HY`) | Russian (`RU`) |
| --- | --- | --- | --- |
| Application Title | Infrastructure Explorer | Ենթակառուցվածքների հետազոտող | Обозреватель инфраструктуры |
| Object Catalog | Object catalog | Օբյեկտների կատալոգ | Каталог объектов |
| Architecture Builder | Architecture Builder | Ճարտարապետության կառուցիչ | Конструктор архитектуры |
| Enterprise Map | Enterprise Map | Կազմակերպության քարտեզ | Карта предприятия |
| Dependency Explorer | Dependency Explorer | Կախվածությունների դիտարկիչ | Обозреватель зависимостей |
| Scoped Object Detail | Scoped Object Detail | Օբյեկտի սահմանափակված մանրամասն դիտում | Детальный просмотр объекта |
| Internal Services | Internal Services | Ներքին ծառայություններ | Внутренние сервисы |
| External Dependencies | External Dependencies | Արտաքին կախվածություններ | Внешние зависимости |
| Provided / Consumed APIs | APIs Provided & Consumed | Տրամադրվող և օգտագործվող API-ներ | Предоставляемые и потребляемые API |
| Architecture Mode | Architecture Mode · Logical Model Only | Ճարտարապետության ռեժիմ · Միայն տրամաբանական մոդել | Режим архитектуры · Только логическая модель |
| Logical Flows | Logical data flows · no live traffic | Տրամաբանական տվյալների հոսքեր · իրական տրաֆիկ չէ | Логические потоки данных · без реального трафика |
| Draft / Published | Draft / Published | Սևագիր / Հրապարակված | Черновик / Опубликовано |
| Four-Eyes Approval | Four-eyes approval | Չորս աչքի հաստատում | Согласование «четыре глаза» |
| Relationship Provenance | Relationship provenance | Կապի աղբյուրային պատկանելություն | Происхождение связи |
| Reused via Grant | Reused via grant | Օգտագործված թույլտվությամբ | Переиспользовано по разрешению |
| Sensitive Details (OFF) | Sensitive details: Hidden (OFF) | Գաղտնի տվյալներ․ Թաքցված է (ԱՆՋ) | Конфиденциальные данные: Скрыто (ВЫКЛ) |
| Unknown / Unmonitored *(M7 reserved)* | Unknown / Unmonitored | Անհայտ / Չմոնիտորվող | Неизвестно / Не мониторится |

> **Governance note (`OQ-11`):** UI translation parity across `EN`, `HY`, and `RU` is enforced by automated Vitest checks (`0` missing keys, `0` empty values, Armenian and Cyrillic script verification). Presentation export formats (PNG/SVG/JSON) remain open under `OQ-11` outside M5 scope.

---

## 2. Synthetic Reference Product Walkthrough — Enterprise AI Agent (`Bambuchabank`)

All entities below are **100% synthetic** (`SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync`), with zero real bank topology, IPs, credentials, or external live dependencies.

### Canonical Containment Tree
- **`APP-AI-AGENT`** — *Enterprise AI Agent Gateway* (`Application`, `Internal`, `WS-BAMBUCHA-CORE`)
  - **`GW-AI-API`** — *AI Agent API Gateway* (`Gateway`, `Internal`)
  - **`SVC-AI-ORCHESTRATOR`** — *AI Agent Orchestrator Service* (`Service`, `Internal`)
    - **`SVC-AI-TOOL-ROUTER`** — *Tool Execution Router* (`Service`, `Internal`) *(Level 2 recursive drill-down)*
    - **`SVC-AI-PROMPT-BUILDER`** — *Prompt Context Assembler* (`Service`, `Internal`) *(Level 2 recursive drill-down)*
  - **`SVC-AI-GUARDRAIL`** — *Policy & PII Guardrail Service* (`Service`, `Internal`)
  - **`DB-AI-VECTOR-INDEX`** — *Enterprise Knowledge Vector Index* (`Database`, `Internal`)
  - **`SVC-AI-MODEL-GW`** — *Synthetic Model Gateway* (`Service`, `Internal`)
  - **`DB-AI-AUDIT-STORE`** — *AI Interaction Audit Store* (`Database`, **`Restricted`** — hidden from `Internal`-only identities such as `viewer-core`)

### Internal vs. External Separation (`AC-005`, `BR-006`)
- **Internal Services Canvas** on `APP-AI-AGENT` displays **only** its authorized direct children (`6` for `editor-core`, `5` for `viewer-core`) and the internal calls between them (`REL-AI-001`–`REL-AI-005`). Grandchildren (`SVC-AI-TOOL-ROUTER`, `SVC-AI-PROMPT-BUILDER`), peers (`APP-DIGITAL-BANKING`), and external providers (`SVC-AUTH-TOKEN`) never appear on `APP-AI-AGENT`'s internal canvas.
- **Recursive Drill-Down:** Selecting `SVC-AI-ORCHESTRATOR` → **Detailed View** opens its own 2-node internal canvas (`SVC-AI-TOOL-ROUTER → SVC-AI-PROMPT-BUILDER`); clicking **Back** restores `APP-AI-AGENT` and its prior tab/viewport state.
- **External Dependencies Tab:** Displays upstream `APP-DIGITAL-BANKING` (`REL-AI-007`) and downstream `SVC-AUTH-TOKEN` (`REL-002`) separately from internal services.
- **Provided & Consumed APIs Tab:**
  - *Provided by `APP-AI-AGENT`:* `API-AI-ASSISTANT` (`REST-HTTPS`, `v1.2`, `/api/v1/ai-assistant/chat`, consumed by `APP-DIGITAL-BANKING`).
  - *Consumed by `APP-AI-AGENT`:* `API-OIDC-TOKEN` (`OIDC-HTTPS`, `v1.0`, `/oauth2/introspect`, provided by `SVC-AUTH-TOKEN`).
  - *Internal child APIs:* `API-AI-ORCHESTRATE` (`gRPC`), `API-AI-GUARDRAIL-CHECK` (`REST-HTTPS`), `API-AI-MODEL-INFER` (`REST-HTTPS`), and `API-AI-AUDIT-INGEST` (`Restricted`).
