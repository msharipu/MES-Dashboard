# Bounded Contexts Plan

## Purpose

The solution has grown beyond a single task-centric model. We now need explicit bounded contexts so the codebase can evolve without mixing task collaboration, synchronization, genealogy, and operational dashboards into one oversized model.

This plan defines the first pass at bounded contexts and the implementation order for separating them safely.

## Why We Need This

The current system already contains multiple distinct problem spaces:

- offline-first task collaboration
- synchronization and conflict handling
- attachment transfer
- operational MES dashboard reads
- lot genealogy traversal and export
- startup and diagnostics orchestration

Those areas currently share solution boundaries, but they do not all belong to the same domain model. Without explicit bounded contexts, the model becomes vague and business rules leak across layers.

## Proposed Bounded Contexts

### 1. Task Collaboration Context

Purpose:
- manage user-facing collaborative work items
- own task lifecycle, notes, attachments, activity, and board workflow semantics

Likely domain concepts:
- task
- task note
- task attachment
- task activity log
- task status transitions
- task priority and ownership rules

Likely boundaries:
- `MES.Dashboard.Domain.Tasks`
- task board UI orchestration
- task repository use cases

### 2. Synchronization Context

Purpose:
- move local changes to and from the server
- preserve offline-first behavior
- handle outbox, cursor, tombstones, conflicts, and replay safety

Likely domain concepts:
- outbox entry
- conflict inbox entry
- sync cursor / watermark
- push and pull payloads
- sync telemetry
- attachment queue state

Likely boundaries:
- `MES.Dashboard.Application.Sync`
- `MES.Dashboard.Infrastructure.Sync`
- `MES.SyncApi` sync endpoints

### 3. Attachment Transfer Context

Purpose:
- manage file transfer, chunking, integrity checks, and attachment lifecycle
- keep binary handling separate from task metadata

Likely domain concepts:
- attachment metadata
- upload session
- blob/checksum state
- transfer progress and completion

Likely boundaries:
- client attachment queue and sync service
- sync API attachment endpoints
- local file storage abstractions

### 4. Operational Dashboard Context

Purpose:
- support read-oriented MES operational screens
- provide tool utilization, WIP, and CEIS log projections

Likely domain concepts:
- WIP rows
- tool utilization rows
- CEIS logs/message logs
- operational filters and projections

Likely boundaries:
- `MES.Dashboard.Application.Operations`
- `MES.Dashboard.Infrastructure.Oracle`
- the corresponding MAUI pages

### 5. Genealogy Context

Purpose:
- trace lot ancestry, enrichment, and export
- isolate heavy traversal and server-side genealogy orchestration

Likely domain concepts:
- lot snapshot
- genealogy node/branch
- parent candidate
- traversal resolution
- export summary

Likely boundaries:
- `MES.SyncApi.Services.Genealogy`
- genealogy application contracts
- genealogy UI page and components

### 6. Identity and Access Context

Purpose:
- represent authentication, authorization, token acquisition, and client-secret handling

Likely domain concepts:
- bearer token acquisition
- client secret source
- scope-based access
- claims-to-role mapping

Likely boundaries:
- sync API auth configuration
- MAUI access-token provider
- secure storage secret provider

This context is mostly cross-cutting, but it should still be named so we do not accidentally bury security rules inside task or sync code.

## Context Map

### Core Context

Task Collaboration is the core business collaboration context for this solution. It owns the domain model most likely to expand over time.

### Supporting Contexts

Synchronization, Attachment Transfer, and Identity/Access support the core collaboration model.

### Separate Read Contexts

Operational Dashboard and Genealogy are separate read-heavy contexts with different performance and orchestration characteristics.

## Implementation Plan

### Phase 1: Draw the boundaries clearly

Deliverables:
- update architecture docs to name the bounded contexts
- identify which namespaces/projects belong to each context
- mark cross-cutting concerns explicitly
- stop treating every task-related type as if it belongs to one single generic dashboard model

Status:
- complete for task collaboration and shared bounded-context catalog
- the codebase now has explicit context primitives in `MES.Dashboard.Domain.Contexts`

### Phase 2: Align code structure to the contexts

Deliverables:
- keep task behavior in the task collaboration domain
- keep sync mechanics in sync services/contracts
- keep attachment transfer separate from task metadata
- keep operational dashboard query logic separated from task collaboration
- keep genealogy orchestration isolated behind its API and contracts

Status:
- complete for task collaboration, sync vocabulary, attachment-transfer vocabulary, sync push/pull processors, and the first operational/genealogy context markers
- operational dashboard contract types and Oracle query services now also carry explicit context names for WIP and tool utilization
- the queue/status names and context names now flow through shared contracts instead of raw string literals in the main call sites

Implementation notes:
- task collaboration now uses shared workflow helpers in `MES.Dashboard.Domain.Tasks.TaskWorkflow`
- synchronization now uses shared status/operation constants in `MES.Dashboard.Application.Sync.Contracts`
- sync push and pull processors now consume the shared sync contract vocabulary for outcomes, entity types, and queue states
- operational dashboard context names are now exposed in `MES.Dashboard.Application.Operations.Contracts` and used by the WIP and tool query services
- operational dashboard contracts now expose their context names in `MES.Dashboard.Application.Operations.Contracts`
- genealogy contracts now expose their context names in `MES.Dashboard.Application.Operations.Genealogy.Contracts`

### Phase 3: Add context-specific tests

Deliverables:
- domain tests for task behavior
- sync workflow tests for outbox/conflict/cursor behavior
- attachment transfer tests
- operational query tests
- genealogy flow tests

Status:
- complete for task behavior, bounded-context naming, sync contract coverage, operational dashboard context coverage, and genealogy sub-context coverage

### Phase 4: Reduce cross-context leakage

Deliverables:
- remove duplicated status/ownership/priority logic from UI and services
- avoid reusing sync DTOs as general-purpose domain models
- avoid leaking operational read models into task collaboration code

Status:
- in progress for operational dashboard service context markers
- CEIS normalization remains deferred until it becomes a real priority

## Suggested Ownership Map

- Task Collaboration: `MES.Dashboard.Domain.Tasks`, task board services, task repository paths
- Synchronization: sync contracts, sync processors, outbox/conflict services, sync API sync endpoints
- Attachment Transfer: attachment queue and transfer pipeline
- Operational Dashboard: Oracle query services and dashboard pages
- Genealogy: genealogy API services and genealogy UI
- Identity and Access: auth configuration, token provider, secure secret storage

## Risks

- drawing boundaries too early can create ceremony without real separation
- leaving boundaries implicit will keep the current drift and duplication
- over-sharding the solution can make development slower without improving clarity

## Recommended Principle

Use bounded contexts to clarify ownership and language first. Split projects and namespaces only where they reduce ambiguity, prevent rule duplication, or lower the risk of cross-domain coupling.
