# MES Dashboard System Features

## Purpose
The system is a manufacturing operations dashboard used by MES engineers and operators.
It combines operational data views with a task collaboration capability designed to work offline and synchronize later.

## Current Feature Inventory

### 1. Application Shell and Navigation
Implemented features:
- sidebar navigation for major modules
- global page header with contextual title/subtitle
- signed-in user indicator
- theme toggle
- responsive Blazor-based shell inside MAUI
- startup initialization banner for progress and failure visibility

Current navigation targets:
- Home
- Tool Utilization
- WIP Tracking
- CEIS Message Logs
- Lot Genealogy
- Task Board

### 2. Operational Dashboard Features
The app includes MES-facing operational pages backed by Oracle reads through the layered application/infrastructure boundary.

Current functional areas:
- tool utilization views
- WIP tracking views
- CEIS message/log views
- lot genealogy tracing and export

Implementation shape:
- `MES.Dashboard.Application` defines the contracts used by these pages
- `MES.Dashboard.Infrastructure` implements the Oracle repository and query services
- `MauiApp1` pages consume service abstractions rather than direct Oracle access

These pages remain read-oriented operational screens rather than collaborative work surfaces.

Current lot genealogy UX includes:
- search by `LOT_ID`, `WAFER_ID`, and `BOX_ID`
- upstream genealogy retrieval through the server-side API
- expandable genealogy tree for parent-branch exploration
- node detail panel with quantity, identifier, and relationship evidence summary
- grouped timeline sections per node
- warning chips for inferred, incomplete, or rework-related branches
- CSV export saved locally by the MAUI client

Current tool utilization UX includes:
- KPI summary cards for visible tools, critical tools, attention tools, healthy tools, blocked ports, and active lots
- current-view refresh metadata with manual reload support
- fleet-level insight cards for:
  - top area
  - top tool type
  - lot load percentage
  - blocked-port pressure
- quick filters for:
  - tool search
  - critical-only toggle
  - has-lots toggle
  - blocked-ports toggle
- active-filter chips summarizing the current filter state
- advanced refinement collapsed behind a secondary action for:
  - area
  - type
  - port state
  - control state
  - only-with-ports
  - only-problem-tools
- state-grouped tool sections:
  - Critical
  - Attention
  - Healthy
  - Unknown
- section-level summary metrics inside each severity group for:
  - tool count
  - blocked count
  - tools with lots
  - dominant area
  - dominant tool type
- redesigned equipment cards with:
  - strong severity accent
  - prominent equipment ID and control state
  - compact operational counters for ports, lots, blocked ports, and process mode
  - structured port state pills instead of flat badge lists
- upgraded equipment detail modal with:
  - equipment summary band
  - severity-aware status chips
  - equipment timeline cards
  - port-state summary chips
- redesigned port diagnostics cards with:
  - stronger transfer-state emphasis
  - lot and carrier visibility
  - grouped operational fields instead of flat field dumps
- hardened visual system with:
  - shared severity color tokens across summary, cards, and modal states
  - stronger card and modal surfaces with consistent elevation and spacing
  - mobile-safe grid fallbacks for KPI, section, and diagnostics layouts

### 3. Task Board Features
The Task Board is currently the most complete business feature in the solution.

#### Board and Workflow
Implemented:
- Kanban board layout
- workflow columns:
  - Backlog
  - In Progress
  - Waiting
  - Done
- JS-managed kanban drag/drop with .NET-backed status update
- manual move fallback path
- assign-to-me action
- delete task action

#### Task Data
Current task data captured in the system includes:
- title
- status
- priority
- owner
- tool ID
- lot ID
- due date
- short remark
- category
- team
- shift
- type
- created timestamp

#### Task Editing
Implemented:
- floating new-task action
- quick-add task flow for fast entry
- full task detail editor for richer note/attachment work
- load existing task details
- save changes and persist them locally
- modal safety guard with `Esc` handling and unsaved-change prompt

#### Filtering and Search
Implemented:
- text search
- compact top toolbar for common filters:
  - search
  - owner
  - priority
  - view preset
- advanced filters behind a secondary "more filters" section for:
  - category
  - team
  - shift
  - type
  - due-in-hours
- overdue filter
- unassigned filter
- role-based board presets for:
  - Operator
  - Engineer
  - Lead
  - My Queue

#### Collaboration Workflow Enhancements
Implemented:
- task templates for common manufacturing workflows
- board summary cards for:
  - visible workload
  - backlog aging
  - overdue count
  - unassigned count
  - personal queue count
  - average completion cycle time for completed tasks with local history
- template-driven task draft prefills for common work patterns such as hold disposition, tool recovery, data recovery, and shift handoff
- compact card hierarchy with stronger due-state emphasis and handoff-note preview
- collapsible sync-conflict inbox moved below the board so the kanban remains the primary surface

### 4. Task Activity and Audit Features
Implemented:
- automatic task activity logging
- activity timeline display in the task modal
- activity records for events such as:
  - task created
  - status changed
  - owner changed
  - note added
  - attachment added

This gives the task board an internal audit/history trail at the task level.

### 5. Notes and Remarks
Implemented:
- short task remark storage
- note creation as part of task updates
- note-related activity logging

The current UX appears to treat the short remark as both a task field and a note source when changed.

### 6. Attachment Features
Implemented:
- local file attachments through MAUI file picker
- clipboard image paste support
- local attachment storage under app data
- image preview viewer
- attachment metadata persistence

The system supports both normal file attachments and pasted screenshots/images, which is useful for manufacturing issue tracking and evidence capture.

### 7. Local Persistence Features
Implemented through SQLite:
- tasks persist across app restarts
- task notes persist locally
- task attachments metadata persists locally
- task activity log persists locally
- local outbox persists pending sync actions
- sync cursor/checkpoint persists locally
- attachment transfer queue persists locally
- tombstones persist deletion state
- conflict inbox persists unresolved conflicts
- deterministic SQLite schema versioning and ordered migrations protect local upgrades

This is the core of the offline-first design.

### 8. Offline-First Sync Features
Implemented client capabilities:
- local-first writes
- transactional write + outbox recording for task mutations
- background sync orchestrator coordinating dedicated push, pull, cursor, and queue-metrics services
- startup-triggered initialization and sync
- startup state reporting for initialization progress and failure visibility
- resume-triggered sync
- periodic sync timer
- manual sync trigger from the task board
- controlled push batching
- cursor-based pull
- idempotent local apply behavior

Implemented server capabilities:
- sync push endpoint
- sync pull endpoint
- row-version-based optimistic concurrency
- delta feed behavior
- tombstone propagation for deletes
- audit logging on the server side

### 9. Conflict Handling Features
Implemented:
- server-side conflict detection
- conflict response types:
  - Applied
  - Conflict
  - Rejected
- local conflict inbox storage
- minimal conflict UI on the task board
- manual resolution paths:
  - keep mine
  - accept server
- auto-merge behavior for safe non-overlapping updates

This is a significant capability because it makes concurrent editing explicit rather than silently losing updates.

### 10. Attachment Sync Features
Implemented:
- hash-based attachment metadata
- upload/download queueing
- chunked upload API
- resumable transfer behavior
- checksum validation
- server dedupe by content hash
- attachment delta pull behavior

This gives the system a practical way to synchronize screenshots and evidence files in low-connectivity scenarios.

### 11. Security and API Features
Implemented in the sync API:
- JWT bearer authentication
- scope-based authorization for sync, attachment, and operations endpoints
- API versioning
- health endpoint
- operations summary endpoint
- attachment endpoints
- push/pull synchronization endpoints

Implemented in the MAUI client:
- dedicated access-token provider abstraction
- bearer-token transport for sync and attachment calls
- SecureStorage-backed client-secret lookup with configuration fallback for development only

### 12. Observability and Operations Features
Implemented:
- client sync telemetry collection
- queue depth tracking
- sync latency tracking
- separate push and pull timing capture
- skipped pull-apply item diagnostics for tasks, attachments, and tombstones
- conflict/rejection metrics
- server telemetry collection
- sync runbook documentation
- rollout plan documentation
- load/failure scripts for sync scenarios

Current diagnostics UX includes:
- last successful sync
- last successful push
- last successful pull
- outbox, attachment queue, and conflict depth
- pull-apply skip counts
- last run, push, pull, and HTTP latency values
- last recorded sync failure summary

### 13. Test Coverage Features
Implemented test layers:
- application tests for contracts/serialization shape
- infrastructure tests for SQLite init, repository behavior, and conflict workflow
- sync API tests for push and attachment behavior

This is now materially beyond prototype level because the core collaboration stack has test coverage outside the MAUI runtime.

## High-Level Feature Data Flow

### Local Task Lifecycle
1. User creates or updates a task in the UI.
2. `TaskService` validates/enriches data and maps to domain contracts.
3. Repository writes task data to SQLite.
4. Outbox entry is created in the same local transaction.
5. Activity log and attachment queue entries are recorded.
6. UI reflects updated local state immediately.

### Synchronization Lifecycle
1. Sync orchestrator starts on app launch and app resume.
2. Pending outbox items are pushed to the API in batches.
3. Attachment upload queue is processed.
4. Delta changes are pulled from the API using cursor state.
5. Local SQLite state is updated, except where pending local/conflict state blocks overwrite.
6. Attachment download queue is processed.

### Conflict Lifecycle
1. Concurrent edits are detected on the server using row version and base-task snapshots.
2. Conflict responses are returned to the client.
3. Client stores conflict details in `ConflictInbox`.
4. Task Board shows the open conflict.
5. User resolves by keeping local changes or accepting server changes.

## Current Strengths
- offline-first task collaboration is implemented rather than only planned
- data persistence is local and resilient to restart
- sync architecture includes outbox, cursor, tombstones, conflict inbox, and attachment queueing
- task board already supports evidence capture and history tracking
- task board now includes role-based views, workflow templates, and lead-facing operational metrics without changing sync contracts
- layered architecture now exists across domain, application, infrastructure, and UI
- Oracle-backed operational pages now use application-layer contracts and infrastructure implementations
- separate sync API isolates server sync concerns from the MAUI app
- test coverage exists for core sync and persistence paths

## Current Gaps and Constraints
- task board remains the most mature feature; Oracle-backed modules are now layered, but still have lighter test coverage and fewer shared patterns than the task/sync stack
- sync orchestration is now split into smaller services, and startup initialization is explicit, but broader dashboard layering still needs cleanup
- SQLite migration strategy is now version-driven, but SQL Server and cross-environment rollout governance still need the same discipline
- API security is still internal/basic and should be upgraded for broader deployment
- conflict UI is minimal and may not scale well for larger collaborative usage
- attachment lifecycle management can still be expanded, especially around cleanup and retention governance

## Recommendations

### Product and UX
1. Add a dedicated sync status panel in the client showing:
   - last successful sync
   - queue depth
   - open conflict count
   - current connectivity/sync state
2. Improve conflict resolution UX with field-by-field comparison instead of only keep-mine/accept-server shortcuts.
3. Add richer cross-user collaboration features such as synced comments, mentions, and assignment notifications once task-note synchronization and user identity mapping are in place.
4. Consider separating operator-facing and engineer-facing task views if workflows differ significantly.

### Architecture
1. Continue migrating remaining business logic away from the MAUI project so `MauiApp1` becomes strictly UI and platform integration.
2. Reduce service-class size by splitting orchestration-heavy services into smaller units with narrower responsibilities.
3. Standardize on one canonical task model through the application/domain layers to reduce mapping overhead and drift risk.
4. Add focused tests and common mapper/query patterns for the Oracle-backed modules now that they share the same layered architecture.

### Data and Sync
1. Keep SQLite migrations under automated upgrade tests and add the same explicit migration/version support for SQL Server.
2. Add richer retry policies and poison-message handling for permanently bad sync items.
3. Add attachment retention and orphan cleanup strategy on both client and server.
4. Add server-driven sync throttling or back-pressure handling if device count or attachment volume grows.

### Security and Operations
1. Complete identity-provider integration and remove development-only fallback token settings from deployed environments.
2. Add full health checks for SQL connectivity and attachment storage availability.
3. Export telemetry to a central observability platform for fleet-level monitoring.
4. Expand runbooks with incident examples for conflict spikes, queue backlogs, and storage failures.

### Delivery Plan Suggestions
1. Stabilize the current task/sync subsystem first with migration hardening and diagnostics UX.
2. Move remaining dashboard modules onto the same application/infrastructure split.
3. After that, evaluate whether task collaboration should remain embedded in the dashboard or become its own service boundary.





