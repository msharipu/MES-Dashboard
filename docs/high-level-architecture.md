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

This gives the system an offline-first client architecture with local SQLite state, background synchronization, and a separate server-side synchronization boundary.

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

Current domain scope is focused on task board entities:
- task
- task note
- task attachment
- task activity log

This is the beginning of a proper bounded context split, although not all dashboard domains have been moved yet.

### 3. Application Layer: `MES.Dashboard.Application`
This project defines contracts and application-facing abstractions.

Primary responsibilities:
- repository interfaces
- service interfaces
- sync DTO contracts used between layers
- task-oriented contract objects such as outbox and conflict entries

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
- infrastructure dependency registration

The infrastructure layer is where offline-first behavior is implemented on the client side.

### 5. Server Sync API: `MES.SyncApi`
This is a separate ASP.NET Core application used for client synchronization.

Primary responsibilities:
- authenticated push endpoint for client-originated changes
- delta pull endpoint using cursor/watermark
- attachment upload/download endpoints
- conflict detection and server-side audit logging
- SQL Server persistence for synchronized task state
- health and operational endpoints

## Runtime Composition

### MAUI Client Startup
`MauiProgram.cs` builds the runtime as follows:
- loads app configuration files
- registers Oracle-backed operational services
- registers MAUI platform adapters
- registers infrastructure services via `AddDashboardInfrastructure(...)`
- registers app-layer services such as `TaskService`, `TaskActivityService`, and `ISyncOrchestrator`

`App.xaml.cs` starts background sync at application startup and triggers a manual sync when the app window resumes.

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
- create/edit modal
- search and filter panel
- conflict panel and resolution actions
- activity timeline view
- image preview and local attachment support
- manual sync trigger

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

Purpose of each sync-supporting structure:
- `Outbox`: pending local task mutations to push upstream
- `SyncState`: cursor/watermark checkpoints
- `AttachmentQueue`: upload/download queue for attachments
- `Tombstones`: deleted entity markers
- `ConflictInbox`: unresolved sync conflicts awaiting resolution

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
5. The client advances the cursor checkpoint.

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

## Operational Services
In addition to the task board, the MAUI app still contains Oracle-backed services for operational dashboards.

These services support existing MES data views such as:
- WIP tracking
- tool utilization
- CEIS logs/message logs

This means the current solution is running two major back-end integration styles in parallel:
- direct operational reads from Oracle for dashboard pages
- offline-first synchronized task collaboration through SQLite + Sync API + SQL Server

## Security and API Boundary
The sync API currently uses API-key authentication.

Current API characteristics:
- versioned API routes
- authenticated push/pull endpoints
- health endpoint
- attachment transfer endpoints
- operational summary endpoint

This is adequate for controlled internal deployment, but it is still an early-stage enterprise security model.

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
- transactional local writes using outbox pattern
- explicit conflict handling workflow
- separate attachment transfer pipeline
- dedicated test projects for non-UI layers
- operational documentation already exists for sync runbook and rollout plan

## Current Architectural Constraints
- the MAUI app still contains some orchestration and model-mapping complexity that should move further toward application services
- the system still mixes Oracle-read dashboards and synchronized task collaboration inside one client shell
- database migrations are still lightweight and schema-version handling can be made more explicit
- startup initialization is not yet fully centralized; `DatabaseService.InitializeAsync()` is present but commented out in `MauiProgram.cs`
- `SyncOrchestrator` remains a large coordination class and is still a likely future maintenance hotspot

## Recommendations

### Near-Term
1. Add explicit local schema versioning and deterministic SQLite migrations instead of relying mainly on additive `ALTER TABLE` behavior.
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
2. Replace API-key authentication with an enterprise identity approach such as OAuth2/OpenID Connect or internal token-based service auth.
3. Add a diagnostics page in the MAUI client to expose sync health, queue depth, conflict counts, and last successful sync.
4. Add richer conflict resolution UX that compares local and server field values side by side.

### Longer-Term
1. Introduce formal migration/version governance for both SQLite and SQL Server.
2. Add server health checks for storage and SQL connectivity, not only process liveness.
3. Consider isolating collaboration/task features into a separate bounded context or deployment unit if the dashboard continues to grow.
4. Add observability export to a standard stack such as OpenTelemetry for client and API telemetry correlation.
