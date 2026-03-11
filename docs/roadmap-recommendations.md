# MES Dashboard Roadmap Recommendations

## Purpose
This document translates the current architecture and feature-state assessment into a pragmatic implementation roadmap.

The goal is not to redesign everything at once.
The goal is to reduce risk, improve maintainability, and make the current offline-first task collaboration stack production-grade while bringing the rest of the dashboard up to the same standard.

## Planning Principles
- protect working features first
- prioritize data safety before feature expansion
- reduce architectural inconsistency incrementally
- prefer small, testable changes over broad rewrites
- keep MAUI focused on UI and platform integration

## Current Strategic Position
The task board and sync subsystem are the most mature parts of the solution.
They already have:
- layered projects
- SQLite local persistence
- sync API integration
- conflict handling
- attachment synchronization
- telemetry and tests

The Oracle-backed dashboard modules are useful, but they are not yet as structurally mature as the task/sync subsystem.

That means the best next move is not more feature sprawl.
The best next move is stabilization and consolidation.

## Roadmap

## Phase A: Stabilize the Current Sync Core
Objective:
Make the existing offline-first task system easier to operate and safer to evolve.

Recommended work:
1. add deterministic schema migration/versioning for SQLite
2. add deterministic migration/versioning strategy for SQL Server sync schema
3. re-enable and formalize client database initialization during startup
4. split `SyncOrchestrator` into smaller units:
   - sync scheduler
   - push processor
   - pull/apply processor
   - cursor state manager
   - tombstone/conflict reconciler
5. add more focused tests around pull/tombstone/conflict edge cases
6. add poison-item handling for outbox and attachment queue failures

Why this phase first:
- this is the highest-value stability work
- the sync subsystem is now business-critical and can cause user-visible data issues if left too centralized

Definition of done:
- schema upgrades are explicit and repeatable
- sync orchestration is easier to test and reason about
- failed sync items are diagnosable and recoverable

## Phase B: Add Diagnostics and Operational Visibility
Objective:
Make sync behavior visible to users and support staff.

Recommended work:
1. add a client diagnostics page or panel showing:
   - last successful sync
   - pending outbox count
   - pending attachment count
   - open conflicts
   - last error summary
2. expose server health checks for:
   - SQL Server connectivity
   - attachment storage availability
   - queue/throughput health indicators
3. export telemetry to a standard observability pipeline such as OpenTelemetry
4. extend runbooks with failure patterns and recovery actions
5. add a lightweight admin or support view for sync backlog and conflict trends

Why this phase matters:
- offline-first systems are difficult to operate if state is invisible
- support teams need fast visibility into whether the system is failing, blocked, or just waiting for connectivity

Definition of done:
- sync health is inspectable without attaching a debugger
- operational incidents can be triaged from telemetry and documented runbooks

## Phase C: Improve User Workflow and Conflict UX
Objective:
Make the collaboration features easier to trust and use in production.

Recommended work:
1. replace the minimal conflict UI with a comparison-driven workflow showing:
   - local values
   - server values
   - conflicted fields
   - chosen resolution
2. add explicit sync state indicators on the Task Board
3. add attachment transfer progress and failure status in the UI
4. refine note and remark behavior so task remark history is clearer and less ambiguous
5. improve task activity formatting for operator and engineer readability

Why this phase matters:
- users can tolerate background sync complexity only if the UI explains what happened
- the current keep-mine/accept-server path is functional but too coarse for broader adoption

Definition of done:
- users can understand and resolve conflicts confidently
- sync and attachment status are visible in the task workflow itself

## Phase D: Bring Oracle Dashboard Modules into the Layered Architecture
Objective:
Remove the current architecture split where task collaboration is layered but other dashboard modules are still less structured.

Recommended work:
1. define application-layer contracts for Oracle-backed modules
2. move Oracle repository implementations behind the same application/infrastructure separation
3. standardize DTO, mapper, and service patterns across dashboard features
4. reduce direct dependency drift inside the MAUI project
5. add unit/integration tests for Oracle service workflows where feasible

Why this phase matters:
- the solution currently has uneven architecture maturity
- maintaining two styles in one app increases long-term complexity and slows onboarding

Definition of done:
- MAUI becomes a thinner host
- business logic across task and operational modules follows one consistent pattern

## Phase E: Security Hardening
Objective:
Move from controlled internal auth assumptions to production-grade service security.

Recommended work:
1. replace API-key auth with token-based authentication aligned to enterprise identity
2. introduce authorization rules for sync operations if role separation is required
3. protect attachment endpoints with stronger access control and auditability
4. review secure storage of client auth material on device
5. review data retention and compliance requirements for local and synced attachments

Why this phase matters:
- API-key auth is acceptable for early internal rollout but weak for broad production use
- attachment data may contain sensitive manufacturing evidence or screenshots

Definition of done:
- the sync API uses enterprise-aligned authentication and authorization
- attachment access is auditable and governed

## Phase F: Expand Collaboration Features Deliberately
Objective:
Add features only after the platform is stable enough to support them well.

Candidate features:
1. richer comments instead of only short remarks/notes
2. mentions and notifications
3. assignment notifications and escalation rules
4. task templates by manufacturing workflow
5. role-based views for operators, engineers, and leads
6. reporting on backlog aging, ownership, and cycle time

Why this phase is later:
- adding collaboration features before stabilizing sync and architecture will multiply support cost
- workflow features should be added on top of a reliable platform, not in parallel with core stabilization

Definition of done:
- new collaboration features can be added without architectural strain or sync regressions

## Recommended Delivery Order

### Next 30 Days
1. implement migration/version strategy
2. refactor `SyncOrchestrator`
3. add diagnostics UI and server health improvements

### Next 60-90 Days
1. improve conflict UX
2. improve attachment status/progress UX
3. standardize Oracle-backed modules behind application/infrastructure contracts

### After Stabilization
1. upgrade authentication model
2. expand collaboration features
3. assess whether task collaboration should remain inside the dashboard or become a more independent service boundary

## Risks to Watch
1. architectural drift between task/sync modules and Oracle dashboard modules
2. growing orchestration complexity in MAUI-side services
3. local database migration failures during field rollout
4. attachment storage growth without lifecycle governance
5. support burden if sync diagnostics remain hidden from users

## Recommended Decision Points
These are the main architectural decisions the team should make explicitly rather than by drift.

1. Should the task board remain embedded in the dashboard, or become a separate bounded context/service over time?
2. What is the target production authentication model for the sync API?
3. What is the attachment retention policy on client and server?
4. Will Oracle-backed modules be migrated into the layered architecture as a funded workstream, or only opportunistically?
5. What level of conflict resolution UX is required for production rollout across multiple teams or shifts?

## Suggested Immediate Next Actions
1. create a technical work item for SQLite and SQL Server migration/version governance
2. create a refactor work item to decompose `SyncOrchestrator`
3. create a UI work item for sync diagnostics and conflict detail view
4. review current API security assumptions with the deployment/security owner
5. define a migration plan for the Oracle-backed modules into the layered structure
