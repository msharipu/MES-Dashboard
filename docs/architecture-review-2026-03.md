# Architecture Review - 2026-03

## Scope

This review reflects the current codebase after:

- layered task/sync architecture
- server-side lot genealogy API
- taskboard quick-add/full-detail split
- JS-managed taskboard interaction work

The review focuses on:

- architectural problems
- threading issues
- MAUI best practices
- potential sync bugs
- performance issues

## Current architecture summary

The solution is now a hybrid of three patterns:

1. `MauiApp1` as a MAUI Blazor Hybrid client shell
2. `MES.Dashboard.Infrastructure` for local SQLite persistence, sync transport, and Oracle access
3. `MES.SyncApi` for sync endpoints and server-side genealogy processing

That architecture is workable, but it is no longer a single clean pattern. The app now mixes:

- client-side Oracle reads
- server-side API-backed genealogy
- offline-first collaborative task sync

This is the main architectural tension in the current system.

## Findings

## Mitigations already implemented

The following risks from the earlier pass are now mitigated in the codebase:

- startup-state notifications are marshaled onto the UI thread before notifying shell listeners
- resume-triggered sync now runs through a safe logged wrapper instead of a raw fire-and-forget call
- attachment file deletion is separated from the SQLite tombstone transaction path
- client sync diagnostics now expose last successful push/pull and pull-apply skip counts
- taskboard chrome has started moving into dedicated components instead of one monolithic page surface

### 1. Architectural problems

#### 1.1 Mixed backend integration styles

The app uses:

- direct Oracle reads on the client for several operational pages
- server-side API processing for genealogy
- sync API + SQL Server for tasks

Impact:

- more than one trust boundary
- more than one performance model
- duplicated operational logic patterns
- harder onboarding and troubleshooting

Recommendation:

- choose a long-term direction for operational pages:
  - either move more operational logic server-side
  - or keep the client-side Oracle approach only for lightweight read pages
- document the decision as an explicit architectural rule

#### 1.2 UI orchestration is still too heavy in `MauiApp1`

Large page-level orchestration remains inside the MAUI project, especially in:

- `TaskBoard.razor`
- `TaskBoard.razor.cs`

Impact:

- harder testing
- slower feature changes
- more UI/service coupling

Recommendation:

- move more taskboard orchestration into smaller application-facing services or page coordinators
- continue splitting large page components into feature components

#### 1.3 No formal SQL Server migration governance

SQLite has explicit versioned migrations. SQL Server governance is less explicit in the documentation and runtime story.

Impact:

- rollout risk
- harder environment drift detection

Recommendation:

- formalize SQL Server schema versioning and release migration flow

### 2. Threading issues

#### 2.1 Singleton services carry mutable state

Several orchestration services are singleton and hold mutable fields guarded by `SemaphoreSlim`.

This is acceptable today, but it increases sensitivity to:

- lifecycle bugs
- background event ordering
- future multi-window behavior

Recommendation:

- document single-window assumptions explicitly
- keep stateful singleton responsibilities small

### 3. MAUI best-practice concerns

#### 3.1 Too much global JS for interaction behavior

The app now relies on multiple global scripts under `wwwroot/js`.

Risk:

- harder lifecycle management
- easier for event listeners to leak or stack unexpectedly

Recommendation:

- keep JS helpers small and feature-local
- ensure every registration has a corresponding dispose path

#### 3.2 Heavy page logic inside Razor/code-behind

This is common in early MAUI Blazor apps, but it gets expensive over time.

Recommendation:

- move toward smaller components plus thin orchestration classes

#### 3.3 Startup path is non-blocking but loosely coordinated

The current startup avoids blocking the shell, which is good, but the lifecycle still depends on:

- `Task.Run(...)`
- event callbacks
- mutable startup state

Recommendation:

- add dedicated tests around startup ordering and failure behavior

### 4. Potential sync bugs

#### 4.1 Pull loop can keep paging without adaptive back-pressure

`SyncPullProcessor` loops until `HasMore` is false.

Risk:

- long-running sync cycles on large delta sets
- UI-triggered sync feeling stalled

Recommendation:

- add telemetry around page counts and duration
- consider per-run cap or resumable continuation if payloads grow

#### 4.2 Conflict and pending-state rules may cause prolonged staleness

Pull apply skips rows with local pending/conflict state.

Risk:

- tasks can remain stale for extended periods if conflicts are not resolved promptly

Recommendation:

- surface stale/conflicted task indicators more clearly in the UI
- add diagnostics for how many items are being skipped during pull apply

### 5. Performance issues

#### 5.1 Taskboard cycle-time calculation is N+1

`LoadCompletedCycleTimesAsync(...)` loads activity per done task individually.

Impact:

- poor scaling when done-task count grows

Recommendation:

- batch-load activity or add a repository/API path for completed-task metrics

#### 5.2 Frequent repeated enumeration in Razor pages

`FilteredTasks.Count()` and similar expressions are used repeatedly in rendering paths.

Impact:

- unnecessary recomputation during rerender

Recommendation:

- materialize filtered lists once per render cycle when pages become larger

#### 5.3 Taskboard drag JS refreshes every render

The JS-managed drag behavior refreshes on rerender.

Impact:

- probably acceptable now
- could become noisy if the board starts rerendering heavily

Recommendation:

- keep it under observation
- avoid unnecessary rerenders while dragging

## Improvement priorities

### Priority 1

- continue splitting taskboard orchestration out of the MAUI page
- reduce N+1 board metrics work
- add adaptive guardrails around long-running pull loops

### Priority 2

- materialize expensive board projections once per render cycle
- expose pull page-count / continuation telemetry if delta volume starts growing
- document single-window assumptions for stateful singleton services

### Priority 3

- decide long-term operational architecture direction:
  - more server-side API orchestration
  - or keep client-side Oracle reads intentionally limited
- formalize SQL Server migration/version governance

## Suggested next docs to keep current

- `high-level-architecture.md`
- `system-features.md`
- taskboard revamp notes if the JS drag path becomes the permanent interaction model
