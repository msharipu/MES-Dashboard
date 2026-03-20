# AGENTS.md

Project Name: MES Dashboard
Primary Language: C#
Framework: .NET MAUI Blazor Hybrid
Workspace Dir: C:\Users\SBOAAAPP09T2\source\repos\MauiApp1

## Purpose

This repository contains the MES Dashboard platform.

It includes:

- a .NET MAUI Blazor Hybrid client
- layered domain/application/infrastructure projects
- a separate ASP.NET Core Sync API
- offline-first task collaboration using local SQLite and server synchronization
- Oracle-backed operational dashboard reads for MES pages

The goal of any code change is to improve the system without breaking the current layered architecture, offline-first behavior, or operational stability.

---

## System Overview

Main solution areas:

- `MauiApp1`
  - MAUI Blazor Hybrid UI
  - Blazor pages/components
  - platform adapters
  - app startup/orchestration

- `MES.Dashboard.Domain`
  - pure domain entities
  - no UI, SQLite, MAUI, HTTP, or Oracle dependencies

- `MES.Dashboard.Application`
  - interfaces, contracts, sync DTOs, repository abstractions, service abstractions

- `MES.Dashboard.Infrastructure`
  - SQLite persistence
  - sync transport
  - attachment sync
  - telemetry/resilience
  - infrastructure implementations

- `MES.SyncApi`
  - ASP.NET Core synchronization API
  - push/pull sync endpoints
  - attachment transfer
  - SQL Server persistence
  - conflict detection and audit

- `*.Tests`
  - unit/integration tests for application, infrastructure, and sync API behavior

Read `/docs` documentation before making significant architectural changes.

Important docs may include:

- `/docs/system-features.md`
- `/docs/high-level-architecture.md`
- `/docs/roadmap-recommendations.md`
- `/docs/operations/sync-rollout-plan.md`
- `/docs/operations/sync-runbook.md`

If a requested feature overlaps with one of these docs, align implementation to the documented architecture unless the user explicitly asks to revise the design.

Keep the system overview and architecture docs current as the codebase changes.
When adding a new feature, changing existing behavior, or fixing a bug, update the relevant documentation alongside the code.
If the change affects architecture, boundaries, workflows, sync, storage, or operational behavior, also revise the system overview and the relevant architecture docs so they reflect the implemented reality.

---

## Core Architectural Rules

These are hard rules.

### Layering

- UI components must not directly execute SQL.
- UI components must not directly call SQLite repositories.
- UI components must not directly call Sync API HTTP endpoints.
- UI must go through application/service abstractions.

- Domain project must remain infrastructure-agnostic.
- Application project defines contracts and abstractions, not infrastructure implementations.
- Infrastructure implements persistence, transport, and platform-specific behavior.
- Sync API is a separate boundary and must not depend on MAUI client code.

### Offline-First Rules

- The MAUI client is offline-first for task collaboration.
- Local SQLite is the client’s operational source of truth for offline task work.
- User task changes must be written locally first.
- Sync must happen through the outbox/sync pipeline, not by bypassing local persistence.
- Do not introduce any feature that makes task editing depend on immediate server availability.

### Sync Rules

- Preserve outbox-based synchronization semantics.
- Preserve cursor/watermark-based pull semantics.
- Preserve optimistic concurrency and conflict handling.
- Do not silently drop conflict states.
- Do not remove or bypass tombstone handling.
- Attachment transfer must remain separate from task metadata sync when appropriate.

### Oracle / Operational Data Rules

- Oracle-backed operational dashboards are read-oriented.
- Do not mix Oracle operational read concerns into the task sync pipeline.
- Keep operational dashboard services separate from synchronized collaboration logic.
- Prefer moving code toward the existing layered architecture, not away from it.

---

## Coding Standards

### General

- Prefer small, focused, reviewable changes.
- Avoid broad rewrites unless explicitly requested.
- Preserve working behavior unless the task requires changing it.
- Favor maintainability and clarity over clever abstractions.
- Use async/await consistently for IO-bound operations.
- Propagate `CancellationToken` where appropriate.
- Add logging around sync, persistence, conflict, and attachment flows where valuable.

### C#

- Use clear names.
- Keep methods small where practical.
- Avoid large god classes.
- Avoid hidden side effects.
- Prefer explicit DTOs/contracts across boundaries.
- Do not introduce unnecessary static state.
- Do not introduce service locators.
- Use dependency injection.

### Blazor / MAUI

- Keep code-behind and page orchestration thin.
- Move business logic out of Razor components.
- Keep platform-specific behavior behind abstractions.
- Do not add browser-only assumptions that are fragile in Blazor Hybrid / WebView.
- Preserve compatibility with MAUI Blazor Hybrid usage patterns.

### UI / Design System

- Treat the app as a single responsive design system, not a collection of unrelated page styles.
- Prefer shared UI primitives such as page heroes, section shells, stat grids, chips, and shared surface tokens before inventing page-specific structures.
- Use page-level headers through shared components such as `AppPageHero` instead of duplicating shell-level headers and page-level headers.
- Keep shell chrome minimal. Do not duplicate signed-in user, theme toggle, or page context in multiple places unless there is a clear platform-specific reason.
- Primary polished navigation should focus on complete modules. Incomplete or legacy pages should be omitted from primary navigation until redesigned.
- New UI work must support both light and dark tone from the start. Do not hardcode light-only or dark-only colors when semantic tokens can be used instead.
- Prefer semantic design tokens such as `--app-surface`, `--app-surface-strong`, `--app-text`, `--app-text-soft`, `--app-border`, and `--app-primary` over direct color literals.
- When page-specific accents are needed, layer them on top of the shared token system rather than bypassing it.
- Optimize layouts for both desktop web and Android-sized screens:
  - desktop may use rails and multi-column layouts
  - mobile should favor drawers, stacked content, large touch targets, and reduced chrome
- Avoid fixed desktop assumptions that leave unused space or compress content in MAUI WebView.
- Before redesigning a page, align it with the shared shell and token system first, then refine its feature-specific visuals.

### SQLite / Persistence

- Use deterministic schema management.
- Prefer explicit migrations/versioning over ad hoc schema drift.
- Keep writes transactional when updating local entities plus outbox state.
- Preserve idempotency where sync replay/apply may occur.

### Sync API

- Keep push/pull contracts explicit and version-safe.
- Preserve conflict detection semantics.
- Avoid breaking endpoint contracts without updating both sides.
- Prefer additive API evolution when possible.

---

## What To Avoid

Do not:

- rewrite unrelated files just because they could be improved
- collapse layered projects into a single assembly
- move infrastructure logic into Razor components
- add direct HTTP calls from UI pages to sync endpoints
- add direct database calls from UI pages/components
- bypass the outbox for task mutations
- bypass conflict handling to “make sync easier”
- replace documented architecture with shortcuts unless explicitly asked
- change naming, formatting, or file organization repo-wide without request
- remove tests without replacing coverage
- introduce speculative abstractions with no current use

If you notice architectural debt, mention it in your summary, but do not refactor unrelated parts unless asked.

---

## Expected Workflow For Any Non-Trivial Task

For feature work, bug fixes, or refactors larger than a trivial change:

1. First inspect the relevant projects, files, and docs.
2. Summarize the current relevant architecture briefly.
3. State the implementation approach.
4. Make the smallest correct set of changes.
5. Add or update tests when feasible.
6. Summarize:
   - files changed
   - architectural impact
   - risks / follow-up items

For large requests, work in phases.

Unless the user explicitly asks for a full end-to-end implementation in one pass:

- implement one phase at a time
- stop after finishing the current phase
- report what remains

---

## File and Change Discipline

When editing:

- prefer modifying existing files over creating duplicates
- create new files only when they clearly improve structure
- keep new folders aligned with the current layered architecture
- maintain consistent namespaces and project references

When adding a new service:

- place interface/contract in the appropriate abstraction layer
- place implementation in infrastructure or the correct runtime layer
- register it in DI in the correct composition root
- do not let UI instantiate services directly

When adding a new model:

- decide whether it belongs in domain, application contract, infrastructure persistence, or UI projection
- do not mix persistence-specific annotations into pure domain entities unless that pattern already exists and is intentional

---

## Testing Expectations

Prefer adding or updating tests for:

- repository behavior
- sync behavior
- conflict logic
- outbox processing
- API push/pull behavior
- attachment transfer logic

Do not rely only on manual UI verification if core sync/persistence logic is being changed.

If tests are not added, explain why.

---

## Documentation Expectations

When a change materially affects architecture, synchronization, storage, operational behavior, or any user-visible feature or bug fix:

- update the relevant file in `/docs`
- keep docs aligned with implemented reality
- mark older design docs as implemented/superseded instead of deleting them
- update the system overview / architecture summary docs as part of the same change when the implementation or behavior changed

Do not delete documentation unless explicitly requested.

---

## Preferred Decision Heuristics

When multiple solutions are possible, prefer this order:

1. preserve correctness
2. preserve offline-first behavior
3. preserve architectural boundaries
4. minimize blast radius
5. improve maintainability
6. improve developer ergonomics

If a quick fix conflicts with the architecture, prefer the architectural fix unless the user explicitly asks for a temporary workaround.

---

## Task-Specific Guidance

### Task Board

The Task Board is the most feature-rich collaboration area.

When changing Task Board behavior:

- preserve Kanban workflow semantics
- preserve local-first mutation behavior
- preserve activity logging
- preserve attachment handling
- preserve conflict visibility/resolution flows

### Sync and Conflicts

When changing sync logic:

- think through push flow, pull flow, retries, idempotency, and conflicts
- explicitly identify whether a change affects:
  - outbox generation
  - cursor advancement
  - tombstones
  - attachment queue
  - conflict inbox
- do not assume last-write-wins unless the implementation explicitly uses that strategy

### Attachments

When changing attachment logic:

- preserve local app-data behavior unless intentionally changing it
- preserve metadata/content separation
- preserve checksum/hash integrity behavior if already implemented
- be cautious with file path assumptions across environments

---

## Startup and Initialization

Be careful with startup and initialization paths.

The repo currently has architectural notes around initialization, including database initialization centralization.

When changing startup:

- keep initialization deterministic
- avoid hidden startup side effects
- avoid fragile ordering assumptions
- ensure database/sync initialization paths are explicit and testable where possible

---

## Output Format For Code Changes

After completing work, provide a concise engineering summary with:

1. what changed
2. why it changed
3. files changed
4. any migration/config/test impact
5. risks or follow-up recommendations

For larger changes, also include:

- which architectural boundary was touched
- whether docs should be updated
- what the next safe phase would be

---

## If Requirements Are Ambiguous

Do not guess recklessly.

If the ambiguity is small, choose the option that best preserves:

- offline-first behavior
- layering
- existing contracts
- minimal blast radius

Then state the assumption in the summary.

If the ambiguity is fundamental, ask for clarification before making breaking architectural changes.

---

## Definition of Success

A successful change in this repo:

- works for the requested feature/fix
- preserves or improves the layered architecture
- does not bypass offline-first sync design
- does not create hidden coupling across layers
- is testable and maintainable
- leaves the repo easier, not harder, to evolve
