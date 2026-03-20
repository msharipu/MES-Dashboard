# MES Dashboard High-Level Architecture

## Overview
The solution is a manufacturing dashboard platform centered on a .NET MAUI Blazor Hybrid client, supported by a layered application stack and a separate ASP.NET Core sync API.

The current architecture is split into these major areas:
- `MauiApp1`: MAUI Blazor Hybrid UI, platform adapters, and app-level orchestration
- `MES.Dashboard.Domain`: pure task-domain models
- `MES.Dashboard.Application`: interfaces and application contracts
- `MES.Dashboard.Infrastructure`: SQLite persistence, sync transport, telemetry, and infrastructure implementations
- `MES.SyncApi`: ASP.NET Core API for push/pull synchronization and attachment transfer
- `*.Tests`: application, infrastructure, and sync API test projects

This gives the system an offline-first client architecture with local SQLite state, background synchronization, and a separate server-side API boundary that now serves both synchronization and selected operational features.

## Solution Structure

### 1. Client Application: `MauiApp1`
The MAUI application hosts the Blazor UI and is the user-facing runtime.

Primary responsibilities:
- render dashboards and task board UI
- host Blazor components inside `BlazorWebView`
- provide MAUI platform services such as file picker and app-data paths
- compose dependency injection for the full client runtime
- start and trigger synchronization lifecycle events

Key technical characteristics:
- .NET MAUI Blazor Hybrid
- WebView-based UI shell
- Bootstrap/Tabler styling and local JavaScript helpers
- startup configuration loaded from `appsettings.json`

### 2. Domain Layer: `MES.Dashboard.Domain`
This project holds domain concepts that should remain independent from UI, MAUI, SQLite, HTTP, or Oracle concerns.

Current domain scope is primarily focused on the task collaboration bounded context:
- task
- task note
- task attachment
- task activity log

The broader solution is beginning to separate into explicit bounded contexts:
- task collaboration
- synchronization
- attachment transfer
- operational dashboard reads
- genealogy
- identity and access

These contexts still share solution boundaries, but they should not all share one generic business model.

The first concrete bounded-context primitives now exist in code through `MES.Dashboard.Domain.Contexts.BoundedContexts` and shared workflow/status helpers for task collaboration, synchronization, and attachment transfer.

Operational dashboard and genealogy contracts now also expose explicit context names through their application-layer contract namespaces, so those read-heavy areas are no longer only implied by page or service names.

The server-side genealogy services also now expose explicit sub-context names through `MES.SyncApi.Services.Genealogy.GenealogyServiceContexts`, which makes the traversal, query, input-resolution, enrichment, and export responsibilities easier to reason about independently.

The sync push and pull processors now also consume the shared sync contract vocabulary for entity types, outcomes, and queue states, which keeps the offline-first sync boundary more consistent end-to-end.

The operational dashboard read boundary now has explicit context markers for WIP and tool-utilization services in both the contract layer and the Oracle service layer, while the CEIS query files are intentionally deferred for a later pass because they are not the current priority.

### 3. Application Layer: `MES.Dashboard.Application`
This project defines contracts and application-facing abstractions.

Primary responsibilities:
- repository interfaces
- service interfaces
- sync DTO contracts used between layers
- task-oriented contract objects such as outbox and conflict entries
- Oracle operational contracts and query-service abstractions for:
  - tool utilization
  - WIP tracking
  - CEIS logs/message logs

This layer provides the seam between UI/application logic and infrastructure implementations.

### 4. Infrastructure Layer: `MES.Dashboard.Infrastructure`
This project contains concrete implementations for persistence and sync-related infrastructure.

Primary responsibilities:
- SQLite database initialization and schema management
- task repository implementation
- outbox and conflict inbox services
- attachment synchronization service
- sync API client transport
- sync telemetry and resilience helpers
- Oracle repository and query-service implementations
- infrastructure dependency registration

The infrastructure layer is where offline-first behavior is implemented on the client side.

### 5. Server API: `MES.SyncApi`
This is a separate ASP.NET Core application used for client synchronization and for server-side operational endpoints where the MAUI client should not execute the heavy data-access logic directly.

Primary responsibilities:
- authenticated push endpoint for client-originated changes
- delta pull endpoint using cursor/watermark
- attachment upload/download endpoints
- conflict detection and server-side audit logging
- server-side lot genealogy endpoints and traversal/export orchestration
- SQL Server persistence for synchronized task state
- health and operational endpoints

## Runtime Composition

### MAUI Client Startup
`MauiProgram.cs` builds the runtime as follows:
- loads app configuration files
- registers MAUI platform adapters
- registers infrastructure services via `AddDashboardInfrastructure(...)`
- registers app-layer services such as `TaskService`, `TaskActivityService`, and `ISyncOrchestrator`
- registers startup coordination services for:
  - local SQLite initialization
  - sync bootstrap

Oracle-backed operational services are now also composed through `AddDashboardInfrastructure(...)`, so the UI consumes the same application/infrastructure seam used by the task and sync stack.

`MauiProgram.cs` now only builds the app container. `App.xaml.cs` triggers one-time startup coordination after the first window is created, awaiting local initialization before starting sync bootstrap in the background. The shell subscribes to a startup state service so initialization progress and failures are visible in the UI instead of only in logs. Startup-state notifications are marshaled back to the UI thread so shell listeners do not receive cross-thread updates.

### Dependency Injection Shape
The current DI composition is layered correctly at a high level:
- UI depends on services and abstractions
- application contracts are defined outside the UI project
- infrastructure implementations are registered centrally
- the sync API has its own independent DI container on the server

This is materially better than the original single-assembly design, although the final cleanup is not complete yet.

## UI Architecture
The UI is component-based and organized around a shell layout and feature pages.

### Shell
Main shell responsibilities:
- left sidebar navigation
- top header and contextual page title
- theme toggle
- signed-in user indicator
- startup status banner for initialization progress and failure visibility

### Pages
Current primary pages:
- Home
- Tool Utilization
- WIP Tracking
- CEIS Message Logs
- Task Board

### Task Board UI Composition
The Task Board is the most feature-rich area of the system.
It is built from modular Blazor components and code-behind orchestration.

Major UI behaviors:
- Kanban columns by workflow state
- quick-add task flow and separate full-detail editor flow
- compact toolbar plus advanced-filter panel
- role-based board presets for common operational personas
- workflow templates for common task types
- summary cards for board-level workload and cycle-time visibility
- conflict inbox panel and resolution actions
- activity timeline view
- image preview and local attachment support
- manual sync trigger
- JS-managed kanban drag/drop calling back into .NET for final task moves
- dedicated sync diagnostics page backed by telemetry snapshot services

The taskboard page is now being decomposed into feature components rather than keeping all board chrome in one Razor file. Current shared components include:
- `TaskBoardToolbar`
- `TaskBoardConflictInbox`
- `TaskActivityTimeline`

UI components do not directly execute SQL; they go through services.

## Data Architecture

### Local Client Persistence
The client uses SQLite as the source of truth for offline operation.

Current local persistence includes:
- `Tasks`
- `TaskNotes`
- `TaskAttachments`
- `TaskActivityLog`
- `Outbox`
- `SyncState`
- `AttachmentQueue`
- `Tombstones`
- `ConflictInbox`
- `SchemaVersion`

Purpose of each sync-supporting structure:
- `Outbox`: pending local task mutations to push upstream
- `SyncState`: cursor/watermark checkpoints
- `AttachmentQueue`: upload/download queue for attachments
- `Tombstones`: deleted entity markers
- `ConflictInbox`: unresolved sync conflicts awaiting resolution
- `SchemaVersion`: deterministic local schema version tracking and ordered migration state

### Server Persistence
The sync API uses SQL Server as the central synchronized store.

Server-side persistence supports:
- synchronized task state
- row-version concurrency control
- tombstones for deletions
- attachment metadata and upload sessions
- audit logging

## Offline-First Sync Architecture
The current sync design is explicitly offline-first.

### Push Flow
1. User changes are written to SQLite immediately.
2. Task mutations are written transactionally with an outbox record.
3. The client sync orchestrator batches pending outbox items.
4. The client sends `/sync/push` to the server API.
5. The server applies changes using optimistic concurrency based on row version.
6. Results are returned as `Applied`, `Conflict`, or `Rejected`.
7. Local outbox/conflict state is updated accordingly.

### Pull Flow
1. The client reads the current cursor from `SyncState`.
2. The client requests `/sync/pull` with the current cursor.
3. The server returns task deltas, attachment deltas, and tombstones.
4. The client applies deltas idempotently to SQLite.
5. Pull-apply skips are counted when local pending/conflict state blocks overwrite, and those counts are exposed through client telemetry and the diagnostics page.
6. The client advances the cursor checkpoint.

### Conflict Handling
Conflict handling is implemented end-to-end.

Current behavior:
- server performs conflict detection using base row version and base-task snapshot
- non-overlapping field changes can be auto-merged
- same-field concurrent edits are returned as manual conflicts
- the client stores open conflicts in `ConflictInbox`
- the Task Board exposes minimal conflict resolution actions:
  - keep mine
  - accept server

### Attachment Sync
Attachment synchronization is implemented separately from task metadata sync.

Current design:
- files are stored locally under app data
- metadata is tracked in SQLite and the server database
- uploads use chunk-based transfer
- downloads support resume behavior
- checksums are used for integrity validation
- content hashes are used for server-side dedupe

The sync orchestrator now emits phase-level client logs and telemetry for:
- push duration
- pull duration
- total run duration
- queue depth refreshes
- pull-apply skip counts

## Operational Services
The operational dashboard modules now follow the same high-level layering shape as the task stack.

These services support existing MES data views such as:
- WIP tracking
- tool utilization
- CEIS logs/message logs

Current boundary:
- `MES.Dashboard.Application` defines Oracle-facing contracts and query-service abstractions
- `MES.Dashboard.Infrastructure` implements Oracle access through `IMesRepository` and concrete query services
- `MauiApp1` pages consume the abstractions rather than direct MAUI-local service implementations

This means the current solution is running three major back-end integration styles in parallel:
- client-side direct operational reads from Oracle for most dashboard pages
- server-side operational orchestration through `MES.SyncApi` for lot genealogy
- offline-first synchronized task collaboration through SQLite + Sync API + SQL Server

Current architectural rule:
- lightweight read-only operational dashboards may remain client-side Oracle reads while they are mostly projection/query pages
- heavy traversal, export, cross-entity aggregation, or long-running operational workloads should move behind `MES.SyncApi`
- when a feature is promoted to server-side orchestration, the MAUI client should consume it through `MES.Dashboard.Application` contracts instead of ad hoc HTTP calls

## Security and API Boundary
The sync API now uses bearer-token authentication and scope-based authorization.

Current API characteristics:
- versioned API routes
- authenticated push/pull endpoints
- health endpoint
- attachment transfer endpoints
- operational summary endpoint
- JWT bearer validation with configurable issuer/audience or authority
- scope-based `SyncAccess` policy applied to sync, attachment, and ops endpoints
- MAUI client token acquisition through a dedicated access-token provider with SecureStorage-backed client-secret lookup

This is materially closer to an enterprise identity model, but final production rollout still depends on wiring it to the target identity provider and operationalizing secret management.

## Schema Governance

### SQLite
Client SQLite already uses explicit schema versioning and ordered migrations through the infrastructure database service.

### SQL Server
SQL Server governance should now follow the same discipline even though the current runtime does not yet expose a formal migration runner.

Current governance rule:
- every SQL Server schema change must be tracked in source control as an ordered migration artifact
- rollout documentation must state the required migration version before deploying a new `MES.SyncApi`
- backward-incompatible schema changes should be avoided unless a coordinated client/API rollout plan exists

## Testing Posture
The solution now has test projects around the new layered architecture.

Current coverage areas:
- application contract tests
- infrastructure database and repository tests
- conflict workflow tests
- sync API push and attachment behavior tests

The presence of dedicated application and infrastructure test projects is a strong architectural improvement because it removes the need to test core logic through the MAUI runtime.

## Current Architectural Strengths
- clear offline-first model for task collaboration
- separation between UI, application contracts, infrastructure, and sync API
- Oracle-backed dashboard reads now use the same application/infrastructure seam as the task subsystem
- transactional local writes using outbox pattern
- explicit conflict handling workflow
- separate attachment transfer pipeline
- explicit SQLite schema versioning with ordered migrations and upgrade coverage
- dedicated test projects for non-UI layers
- operational documentation already exists for sync runbook and rollout plan

## Current Architectural Constraints
- the MAUI app still contains some orchestration and model-mapping complexity that should move further toward application services
- the system still mixes client-side Oracle-read dashboards, server-side genealogy APIs, and synchronized task collaboration inside one client shell
- bounded contexts are not yet fully codified in project and namespace structure, so some cross-context language still leaks through the codebase
- SQLite now uses explicit schema versioning and ordered migrations, but SQL Server schema governance should still be formalized
- startup initialization is now centralized through an explicit startup service in `MauiProgram.cs`, but this path still deserves dedicated tests if startup behavior becomes more complex
- sync orchestration is now split across dedicated push, pull, cursor, and queue-metrics services, although startup initialization is still the next cleanup area

## Recommendations

### Near-Term
1. Define and document the bounded contexts explicitly:
   - task collaboration
   - synchronization
   - attachment transfer
   - operational dashboard
   - genealogy
   - identity and access
1. Extend the same migration/version governance discipline to SQL Server and keep SQLite migrations covered by upgrade tests.
2. Split `SyncOrchestrator` into smaller services:
   - scheduler
   - push processor
   - pull/apply processor
   - tombstone reconciler
   - sync state/cursor manager
3. Re-enable and formalize client database initialization in startup so the initialization path is deterministic.
4. Standardize task models so the UI eventually binds to application/domain shapes instead of parallel UI/persistence variants.

### Mid-Term
1. Move the remaining Oracle dashboard services into the same layered structure used by the task/sync subsystem.
2. Finalize identity-provider integration for the bearer-token flow and remove any development-only fallback token settings.
3. Add a diagnostics page in the MAUI client to expose sync health, queue depth, conflict counts, and last successful sync.
4. Consider partial field-level merge after the new side-by-side comparison workflow is validated in use.

### Longer-Term
1. Introduce formal migration/version governance for SQL Server alongside rollout control for field upgrades.
2. Add server health checks for storage and SQL connectivity, not only process liveness.
3. Consider isolating collaboration/task features into a separate bounded context or deployment unit if the dashboard continues to grow.
4. Add observability export to a standard stack such as OpenTelemetry for client and API telemetry correlation.




