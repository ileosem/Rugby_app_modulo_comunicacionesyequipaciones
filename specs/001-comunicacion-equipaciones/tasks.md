---
description: "Task list for Comunicación y Equipaciones"
---

# Tasks: Comunicaciones y Equipaciones (G4)

**Input**: Design documents from `specs/001-comunicacion-equipaciones/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md),
[research.md](./research.md), [data-model.md](./data-model.md),
[contracts/rest-api.md](./contracts/rest-api.md),
[contracts/integration-events.md](./contracts/integration-events.md)

**Organization**: Tasks are grouped by user story so each increment can be
implemented and validated independently after the foundational phase.

## Phase 1: Setup

**Purpose**: Create the independent application/test roots and resolve project
decisions that must not be silently selected by G4.

- [x] T001 Create the backend solution, .NET 10 API project, xUnit contract-test project and xUnit integration-test project in `backend/ValenciaRugby.G4.sln`, `backend/src/modules/comunicacion-equipaciones/ComunicacionEquipaciones.Api.csproj`, `backend/tests/contract/comunicacion-equipaciones/ComunicacionEquipaciones.ContractTests.csproj` and `backend/tests/integration/comunicacion-equipaciones/ComunicacionEquipaciones.IntegrationTests.csproj`
- [x] T002 [P] Create the React/TypeScript PWA root, npm test scripts and Playwright configuration in `frontend/package.json`, `frontend/tsconfig.json` and `frontend/playwright.config.ts`
- [x] T003 [P] Create the G4 API, application, domain, integration, mock, persistence and validation folders under `backend/src/modules/comunicacion-equipaciones/` and contract/integration test folders under `backend/tests/`
- [ ] T004 Research approved React/TypeScript build and PWA tooling candidates, coordinate the project decision and record alternatives/rationale in `specs/001-comunicacion-equipaciones/research.md` and `specs/001-comunicacion-equipaciones/plan.md` without adding a parallel design system
- [x] T005 Document deprecation behavior, migration plan and compatibility period for the agreed `/api/v1/` route-based REST versioning (with `application/problem+json` `g4.*` and `X-Correlation-ID`) in `specs/001-comunicacion-equipaciones/contracts/rest-api.md`, `specs/001-comunicacion-equipaciones/spec.md` and `specs/001-comunicacion-equipaciones/plan.md`
- [x] T006 Coordinate the EF Core relational provider decision and record provider, migration approach and rationale in `specs/001-comunicacion-equipaciones/research.md` and `specs/001-comunicacion-equipaciones/plan.md`
- [x] T007 [ALINEADO CON G2/G3] Confirm final `eventId` in `cuota.vence` (G3 resolves tutor `userId` for minors and emission timing), transport (HTTP/Service Bus/simulated) and title/priority mapping; update `specs/001-comunicacion-equipaciones/contracts/integration-events.md` and `specs/001-comunicacion-equipaciones/research.md`
- [ ] T008 Obtain project/legal approval for contact-purpose notice and retention/deletion policy before real data collection, then document the decision in `specs/001-comunicacion-equipaciones/spec.md` and `specs/001-comunicacion-equipaciones/contracts/rest-api.md`
- [ ] T009 Coordinate public-form abuse controls and the owner of the public web channel, then record the approved publication boundary in `specs/001-comunicacion-equipaciones/plan.md` and `specs/001-comunicacion-equipaciones/quickstart.md`

---

## Phase 2: Foundational

**Purpose**: Establish reusable security, persistence, API and UI boundaries
before implementing user stories.

- [x] T010 Configure the selected REST versioning strategy and OpenAPI documents in `backend/src/modules/comunicacion-equipaciones/Program.cs` and `backend/src/modules/comunicacion-equipaciones/api/OpenApiConfiguration.cs`
- [x] T011 Implement the stable error response and exception-to-error mapping from `contracts/rest-api.md` in `backend/src/modules/comunicacion-equipaciones/api/errors/ApiError.cs` and `backend/src/modules/comunicacion-equipaciones/api/errors/ApiErrorMiddleware.cs`
- [x] T012 Define the G1 OpenAPI/REST identity client boundary (sin NuGet de DTOs de G1, validando `aud` propia tras D-016), G2 scope client boundary and development/test-only mock guard in `backend/src/modules/comunicacion-equipaciones/integrations/infraestructura/IInfraestructuraClient.cs` and `backend/src/modules/comunicacion-equipaciones/mocks/MockInfraestructuraClient.cs`
- [x] T013 Implement server-side authorization policies using only the validated G1 context, never client-supplied role or `userId`, in `backend/src/modules/comunicacion-equipaciones/validation/AuthorizationPolicies.cs`
- [x] T014 Configure the EF Core `DbContext`, transaction boundary and migrations for the project-selected provider in `backend/src/modules/comunicacion-equipaciones/persistence/ComunicacionEquipacionesDbContext.cs`
- [x] T015 [P] Implement the shared frontend API client and stable error-state mapping in `frontend/src/modules/comunicacion-equipaciones/api/apiClient.ts`
- [x] T016 Integrate the project-shared design-system provider and Spanish localization without local palette/theme duplication in `frontend/src/modules/comunicacion-equipaciones/ui/ModuleLayout.tsx` and `frontend/src/modules/comunicacion-equipaciones/i18n/es.json`
- [x] T017 Add foundational xUnit coverage for error shapes, unauthorized client identity claims and production mock exclusion in `backend/tests/contract/comunicacion-equipaciones/FoundationContractTests.cs`

**Checkpoint**: Application roots, versioned API boundary, identity policies,
provider configuration and shared UI integration are ready. Story work may use
contract-faithful mocks; real integrations remain subject to the project gates.

---

## Phase 3: User Story 1 - Noticias, agenda y contacto público (Priority: P1) 🎯 MVP

**Goal**: Let a visitor browse published news/agenda and submit a minimal
«Quiero unirme» contact request.

**Independent Test**: Without a session, list and filter published news, open a
published detail and submit a valid synthetic contact request; invalid inputs
identify correctable fields and unpublished/unknown news returns `404`.

### Tests for User Story 1

- [x] T018 [P] [US1] Add xUnit contract tests for public news listing, categories `general`, `base`, `senior`, pagination and invalid filters in `backend/tests/contract/comunicacion-equipaciones/NoticiasListTests.cs`
- [x] T019 [P] [US1] Add xUnit contract tests for published, unpublished and unknown news details in `backend/tests/contract/comunicacion-equipaciones/NoticiasDetailTests.cs`
- [x] T020 [P] [US1] Add xUnit contract tests for contact submission requiring adult contact name, at least one valid email/phone and `aceptaAvisoPrivacidad=true` in `backend/tests/contract/comunicacion-equipaciones/SolicitudContactoCreateTests.cs`
- [ ] T021 [P] [US1] Add Playwright coverage for public news filters, agenda CTA, valid form confirmation and invalid form errors in `frontend/tests/e2e/comunicacion-equipaciones/PublicNewsContact.spec.ts`

### Implementation for User Story 1

- [x] T022 [P] [US1] Create `Noticia` with `categoria` restricted to `general`, `base`, `senior`, `tipo` restricted to `noticia`, `jornada_puertas_abiertas`, `acto_institucional`, and public visibility only when `publicada=true` in `backend/src/modules/comunicacion-equipaciones/domain/Noticia.cs`
- [x] T023 [P] [US1] Create `SolicitudContacto` with adult `nombreContacto`, email or phone required, optional `interes` in `general`, `base`, `senior`, `otro`, mandatory `aceptaAvisoPrivacidad=true`, and initial `estado=recibida` in `backend/src/modules/comunicacion-equipaciones/domain/SolicitudContacto.cs`
- [x] T024 [P] [US1] Add Spanish mock news for each category, a public event CTA, and synthetic valid/invalid contact payloads that contain no minor identifiers in `backend/src/modules/comunicacion-equipaciones/mocks/NoticiasAndContactFixtures.cs`
- [x] T025 [US1] Implement public `GET /api/v1/comunicacion/noticias` filtering/pagination and `GET /api/v1/comunicacion/noticias/{id}` visibility rules in `backend/src/modules/comunicacion-equipaciones/api/noticias/NoticiasEndpoints.cs`
- [x] T026 [US1] Implement `POST /api/v1/comunicacion/solicitudes-contacto` with explicit validation, confirmation and the approved anti-abuse controls; do not collect minor identifiers or enable real collection before T008-T009 gates in `backend/src/modules/comunicacion-equipaciones/api/solicitudes-contacto/SolicitudContactoEndpoints.cs`
- [ ] T027 [US1] Build mobile-first news list/detail cards, category filters, the «Quiero unirme» form and the route integration approved by the public-channel owner using shared design-system components in `frontend/src/modules/comunicacion-equipaciones/ui/NewsList.tsx`, `frontend/src/modules/comunicacion-equipaciones/ui/NewsDetail.tsx`, `frontend/src/modules/comunicacion-equipaciones/ui/ContactForm.tsx` and `frontend/src/modules/comunicacion-equipaciones/ui/PublicRoutes.tsx`
- [ ] T028 [US1] Verify the independent public news and contact journey against `specs/001-comunicacion-equipaciones/quickstart.md` using `frontend/tests/e2e/comunicacion-equipaciones/PublicNewsContact.spec.ts`

**Checkpoint**: Public news, agenda and mock-mode contact submission work
without authentication and expose no minor identifiers.

---

## Phase 4: User Story 2 - Avisos segmentados y eventos (Priority: P1)

**Goal**: Deliver authorized notices from manual creation (including manual
Conselleria `cambio_campo` notices in v1) and idempotent G2/G3 events.

**Independent Test**: Validate notice filtering by authenticated G1 context,
manual sender permissions, alert source traceability and duplicate-event
handling without calling G2/G3 read APIs.

### Tests for User Story 2

- [x] T029 [P] [US2] Add xUnit tests for `GET /api/v1/comunicacion/avisos` covering authenticated recipient filtering, expiry, invalid context `401` and G1 outage `503` in `backend/tests/contract/comunicacion-equipaciones/AvisosReadTests.cs`
- [x] T030 [P] [US2] Add xUnit tests for manual notice creation by `coach`/`club_admin`, explicit recipients, urgent expiry and denied roles in `backend/tests/contract/comunicacion-equipaciones/AvisosCreateTests.cs`
- [x] T031 [P] [US2] Add xUnit integration tests for manual Conselleria `cambio_campo` notices (`origen=manual`), duplicate `(origen,eventId)` events creating one notice, and conflicting key reuse in `backend/tests/integration/comunicacion-equipaciones/AvisoSourceAndIdempotencyTests.cs`

### Implementation for User Story 2

- [x] T032 [P] [US2] Create `Aviso` with `prioridad` in `informativa`, `importante`, `urgente`, origins `manual`, `fuente_conselleria`, `evento_g2`, `evento_g3`, and an origin-unique `claveIdempotencia` for event notices in `backend/src/modules/comunicacion-equipaciones/domain/Aviso.cs`
- [x] T033 [P] [US2] After T007 approves producer payloads, add DTOs and contract-faithful fixtures for the agreed v1 `evento.cambiado` and `cuota.vence` schemas in `backend/src/modules/comunicacion-equipaciones/integrations/events/EventContracts.cs` and `backend/src/modules/comunicacion-equipaciones/mocks/EventFixtures.cs`
- [x] T034 [US2] Implement the G1 REST client (identidad/sesión) and G2 scope REST client; G4 keeps Conselleria notices as manual creation in v1 (`origen=manual`) without calling Conselleria or G1 `/dependents` in Fase A in `backend/src/modules/comunicacion-equipaciones/integrations/infraestructura/InfraestructuraClient.cs`
- [x] T035 [US2] Implement the T007-approved event transport adapter and transport-neutral G2/G3 handlers that map explicit recipients and atomically persist `(origen,eventId)` with the notice; do not infer title/priority before the project mapping decision in `backend/src/modules/comunicacion-equipaciones/integrations/events/EventTransportAdapter.cs` and `backend/src/modules/comunicacion-equipaciones/integrations/events/EventNoticeHandler.cs`
- [x] T036 [US2] Implement authenticated notice reading and manual creation with role/scope checks, urgent expiry and explicit cohort `userIdsDestino` in `backend/src/modules/comunicacion-equipaciones/api/avisos/AvisosEndpoints.cs`
- [x] T037 [US2] Build the segmented notice center and urgent pop-up with accessible loading, empty, expired, success and error states in `frontend/src/modules/comunicacion-equipaciones/ui/NoticeCenter.tsx`
- [x] T038 [US2] Verify manual notices (including manual Conselleria field changes) and G2/G3 event idempotency against `specs/001-comunicacion-equipaciones/quickstart.md` in `backend/tests/integration/comunicacion-equipaciones/AvisoSourceAndIdempotencyTests.cs`

**Checkpoint**: Users see only notices authorized for their validated context;
G2/G3 are consumed only through the versioned event contracts.

---

## Phase 5: User Story 3 - Consulta y ciclo de equipaciones (Priority: P2)

**Goal**: Let authorized users read equipment and let `kit_staff`
maintain unit-level assignment, return and cleaning states.

**Independent Test**: Verify own/family/scoped reads and the reusable lifecycle;
confirm every status transition is audited and non-reusable units reject
return/washing states.

### Tests for User Story 3

- [x] T039 [P] [US3] Add xUnit contract tests for own-user, G1-validated family, scoped-role and hidden-resource behavior of `GET /api/v1/equipaciones/{userId}` in `backend/tests/contract/comunicacion-equipaciones/EquipacionesReadTests.cs`
- [ ] T040 [P] [US3] Add xUnit transition tests for `pendiente`, `asignada`, `pendiente_devolucion`, `pendiente_lavar`, `en_lavado`, `limpia_lista`, `incidencia`, `baja`, append-only history/atomic writes, and rejection of wash states when `reutilizable=false` in `backend/tests/integration/comunicacion-equipaciones/EquipacionLifecycleTests.cs`

### Implementation for User Story 3

- [ ] T041 [P] [US3] Create `Equipacion` as a physical unit with opaque `id`, G1 `userId` or null, `reutilizable`, the exact state catalog `pendiente`, `asignada`, `pendiente_devolucion`, `pendiente_lavar`, `en_lavado`, `limpia_lista`, `incidencia`, `baja`, and assignment/return/cleaning timestamps in `backend/src/modules/comunicacion-equipaciones/domain/Equipacion.cs`
- [ ] T042 [P] [US3] Create append-only `HistorialEquipacion` with `accion` in `creada`, `asignada`, `devolucion_pendiente`, `devuelta`, `lavado_pendiente`, `lavado_iniciado`, `limpia_lista`, `incidencia`, `baja`, actor, previous/new state and timestamp in `backend/src/modules/comunicacion-equipaciones/domain/HistorialEquipacion.cs`
- [ ] T043 [US3] Configure the `Equipacion`/`HistorialEquipacion` relationship, state constraints and atomic history writes in `backend/src/modules/comunicacion-equipaciones/persistence/EquipacionConfiguration.cs`
- [ ] T044 [P] [US3] Add mock units for reusable and non-reusable items across assigned, return, wash and clean/list states without storing G2 IDs or names in `backend/src/modules/comunicacion-equipaciones/mocks/EquipacionFixtures.cs`
- [x] T045 [US3] Implement `GET /api/v1/equipaciones/{userId}` using G1 family/scope validation and returning only G4 fields plus the opaque G1 `userId` in `backend/src/modules/comunicacion-equipaciones/api/v1/equipaciones/EquipacionesReadEndpoint.cs`
- [x] T046 [US3] Implement `PATCH /api/v1/equipaciones/{id}/estado` for `kit_staff`, enforce reusable/non-reusable transitions, derive actor from session and persist `HistorialEquipacion` atomically in `backend/src/modules/comunicacion-equipaciones/api/v1/equipaciones/EquipacionesStateEndpoint.cs`
- [ ] T047 [US3] Build the role-segmented equipment view and material state controls with shared design-system components and Spanish status labels in `frontend/src/modules/comunicacion-equipaciones/ui/EquipmentView.tsx`
- [ ] T048 [US3] Verify equipment access and full reusable lifecycle against `specs/001-comunicacion-equipaciones/quickstart.md` in `backend/tests/integration/comunicacion-equipaciones/EquipacionLifecycleTests.cs`

**Checkpoint**: G4 stores only the player `userId` for equipment and preserves
unit-level assignment, return and cleaning traceability.

---

## Phase 6: User Story 4 - Registro y resolución de incidencias (Priority: P2)

**Goal**: Let players, family members and trainers report damage while
restricting resolution/rejection to `kit_staff`.

**Independent Test**: Create incidents for allowed roles, reject other roles
and invalid inputs, confirm the initial state is `abierta`, and prove reporting
does not change equipment state.

### Tests for User Story 4

- [x] T049 [P] [US4] Add xUnit tests for `POST /api/v1/equipaciones/incidencia` covering `rotura`, `desperfecto`, `perdida`, `talla_incorrecta`, `otro`, reporter roles, invalid description and unauthorized scope in `backend/tests/contract/comunicacion-equipaciones/IncidenciasCreateTests.cs`
- [ ] T050 [P] [US4] Add xUnit tests for incident transitions `abierta`, `en_revision`, `resuelta`, `rechazada`, `resueltaEn` and `409` conflicts in `backend/tests/contract/comunicacion-equipaciones/IncidenciasStateTests.cs`

### Implementation for User Story 4

- [ ] T051 [P] [US4] Create `IncidenciaMaterial` with `equipacionId`, authenticated `userIdReportante`, G1 `userIdDeportista`, the exact incident type catalog, `prioridad` in `normal`/`urgente` and initial `estado=abierta` in `backend/src/modules/comunicacion-equipaciones/domain/IncidenciaMaterial.cs`
- [x] T052 [US4] Implement `POST /api/v1/equipaciones/incidencia`, deriving the reporter from the validated session, checking equipment/family scope and leaving `Equipacion.estado` unchanged in `backend/src/modules/comunicacion-equipaciones/api/incidencias/IncidenciasCreateEndpoint.cs`
- [x] T053 [US4] Implement incident state changes for `kit_staff` only, with actor/time audit and `409 CONFLICTO_ESTADO` for invalid transitions in `backend/src/modules/comunicacion-equipaciones/api/incidencias/IncidenciasStateEndpoint.cs`
- [ ] T054 [US4] Build the mobile «Pasar nota» form and material incident review state using shared components and accessible validation in `frontend/src/modules/comunicacion-equipaciones/ui/IncidentForm.tsx` and `frontend/src/modules/comunicacion-equipaciones/ui/IncidentReview.tsx`
- [ ] T055 [US4] Verify report, resolution and non-mutating equipment behavior against `specs/001-comunicacion-equipaciones/quickstart.md` in `backend/tests/integration/comunicacion-equipaciones/IncidentEquipmentInvariantTests.cs`

**Checkpoint**: Reports are traceable, do not automatically alter inventory,
and only `kit_staff` can resolve or reject them.

---

## Phase 7: User Story 5 - Administración de noticias y contactos (Priority: P3)

**Goal**: Let administrators create news, consult contact requests and advance
their audited follow-up state.

**Independent Test**: Verify administrator success, explicit denial for all
other profiles, private request data and the only valid sequence
`recibida` → `en_seguimiento` → `cerrada`.

### Tests for User Story 5

- [x] T056 [P] [US5] Add xUnit tests for `POST /api/v1/comunicacion/noticias` covering administrator creation, actor derivation and non-administrator `403` in `backend/tests/contract/comunicacion-equipaciones/NoticiasCreateTests.cs`
- [x] T057 [P] [US5] Add xUnit tests for contact-request listing and state changes, including administrator-only access, actor/time audit and `409` for invalid transitions in `backend/tests/contract/comunicacion-equipaciones/SolicitudContactoAdminTests.cs`

### Implementation for User Story 5

- [x] T058 [US5] Implement administrator-only `POST /api/v1/comunicacion/noticias`, derive `autorUserId` from G1 and validate the news schema in `backend/src/modules/comunicacion-equipaciones/api/noticias/NoticiasCreateEndpoint.cs`
- [x] T059 [US5] Implement administrator-only paginated `GET /api/v1/comunicacion/solicitudes-contacto` without exposing records to other profiles in `backend/src/modules/comunicacion-equipaciones/api/solicitudes-contacto/SolicitudContactoReadEndpoint.cs`
- [x] T060 [US5] Implement administrator-only `PATCH /api/v1/comunicacion/solicitudes-contacto/{id}/estado` allowing only `recibida` → `en_seguimiento` → `cerrada` and auditing actor/time in `backend/src/modules/comunicacion-equipaciones/api/solicitudes-contacto/SolicitudContactoStateEndpoint.cs`
- [x] T061 [US5] Build the administrator news form and private contact follow-up queue using shared design-system components and role-gated navigation in `frontend/src/modules/comunicacion-equipaciones/ui/AdminNewsForm.tsx` and `frontend/src/modules/comunicacion-equipaciones/ui/ContactRequestQueue.tsx`
- [x] T062 [US5] Verify administrator-only news/contact workflows and privacy boundaries against `specs/001-comunicacion-equipaciones/quickstart.md` in `backend/tests/integration/comunicacion-equipaciones/SolicitudContactoAdminTests.cs`

**Checkpoint**: Administrative writing and contact follow-up are auditable and
restricted to `club_admin`.

---

## Phase 8: Polish and Cross-Cutting Concerns

**Purpose**: Close acceptance evidence and production gates across user stories.

- [ ] T063 [P] Verify every REST operation and event schema against `specs/001-comunicacion-equipaciones/contracts/rest-api.md` and `specs/001-comunicacion-equipaciones/contracts/integration-events.md` in `backend/tests/contract/comunicacion-equipaciones/ContractDriftTests.cs`
- [ ] T064 [P] Add cross-story authorization regression tests for all five authenticated profiles, public access, G1 scopes and family links in `backend/tests/contract/comunicacion-equipaciones/AuthorizationRegressionTests.cs`
- [ ] T065 [P] Add Playwright accessibility coverage for WCAG 2.1 AA (keyboard navigation, assistive-technology `aria-*` labels, form label/error association, touch targets, focus, contrast, mobile/desktop viewports, and all four shared themes) in `frontend/tests/e2e/comunicacion-equipaciones/Accessibility.spec.ts`
- [ ] T066 Agree and record the reproducible data set, network profile, operations and request count for SC-003 in `specs/001-comunicacion-equipaciones/quickstart.md`, then record measured performance in `frontend/tests/e2e/comunicacion-equipaciones/Performance.spec.ts`
- [ ] T067 Agree and record the SC-007 sample, role composition, devices and task protocol in `specs/001-comunicacion-equipaciones/quickstart.md`, then record per-task completion in `frontend/tests/e2e/comunicacion-equipaciones/Usability.spec.ts`
- [ ] T068 Run every runnable scenario in `specs/001-comunicacion-equipaciones/quickstart.md`, verify mocks cannot authorize real requests and record final evidence in `specs/001-comunicacion-equipaciones/quickstart.md`
- [ ] T069 Verify backup creation and restore recovery on the G4 database before any real personal data is enabled, recording the recovery procedure in `specs/001-comunicacion-equipaciones/quickstart.md`
- [ ] T070 Run full automated tests, static analysis, formatting (`dotnet format` / ESLint) and release build compilation before integration in `specs/001-comunicacion-equipaciones/quickstart.md`
- [ ] T071 Coordinate and record the final `D-016` JWT audience (`aud`) and scope matrix with G1 (required before enabling real G1 token validation in `T012`/`T013`) in `specs/001-comunicacion-equipaciones/contracts/rest-api.md` and `specs/001-comunicacion-equipaciones/plan.md`
- [ ] T072 Execute the Constitution's shared visual acceptance checklist (`checklist de aceptación visual`) across every G4 screen in mobile/desktop and all 4 themes (SC-008), recording per-screen evidence in `specs/001-comunicacion-equipaciones/quickstart.md`
- [ ] T073 Confirm all release gates from T004-T009 and T069-T072 are resolved and documented before real users, real contact data or production event transport are enabled in `specs/001-comunicacion-equipaciones/plan.md`

---

## Dependencies and Execution Order

### Phase dependencies

- **Setup (Phase 1)**: T001 and T002 create independent project roots; T004-T009
  record decisions that must remain explicit. Real integrations and publication
  are blocked until their relevant decisions are approved.
- **Foundational (Phase 2)**: Depends on project roots and applicable decisions;
  establishes the shared identity, API, persistence and UI boundaries.
- **US1 and US2 (Phases 3-4)**: Depend on Phase 2 and can proceed in parallel
  using mocks after their contract decisions are recorded.
- **US3 (Phase 5)**: Depends on Phase 2; implements unit-level equipment
  inventory and its reusable lifecycle.
- **US4 (Phase 6)**: Depends on Phase 2 and the `Equipacion` model/state policy
  from US3 because an incident references a G4 equipment unit.
- **US5 (Phase 7)**: Depends on the `Noticia` and `SolicitudContacto` models
  from US1.
- **Polish (Phase 8)**: Depends on all desired stories. T066–T070 and T072 all edit
  `quickstart.md` and must be performed sequentially; T073 is the final release
  gate.

### User story dependencies

```text
Phase 1 -> Phase 2
                 ├── US1 (P1) ──┐
                 ├── US2 (P1) ──┤
                 └── US3 (P2) ──> US4 (P2)
                      US1 ───────> US5 (P3)
                 US1/US2/US3/US4/US5 -> Polish
```

### Parallel opportunities

- T001 and T002 can run in parallel because backend and frontend roots are
  independent.
- T018-T021, T029-T031, T039-T040, T049-T050 and T056-T057 can be written in
  parallel within their respective story phases because they use separate test
  files.
- US1, US2 and US3 can be implemented in parallel after Phase 2 if the team has
  capacity; US4 waits for US3's equipment contract/model, and US5 waits for
  US1's news/contact models.
- T066 and T067 are not parallel because they update the same quickstart guide.

## Implementation Strategy

### MVP

1. Complete project scaffolding and the shared foundation.
2. Complete US1 public news, agenda and synthetic contact submission.
3. Validate US1 independently with public endpoints and Playwright.
4. Do not collect real contact data until privacy, retention and abuse controls
   are approved.

### Incremental delivery

1. Deliver US1 and US2 as independent P1 increments with mocks.
2. Deliver US3 unit-level inventory and reusable lifecycle.
3. Deliver US4 incident reporting against the G4 equipment model.
4. Deliver US5 administrator writing and private contact follow-up.
5. Enable each real integration only after its contract and project gates pass.

## Notes

- Every task uses the required checklist format and includes a concrete file
  path.
- `[P]` marks work that can proceed independently without editing the same file.
- Tests precede implementation in each story and map to its independent test.
- Event delivery semantics, database provider, REST versioning, contact-data
  policy and public-channel ownership are not silently assumed.
