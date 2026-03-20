# Rich Domain Model Plan

## Goal

Move task behavior out of UI and orchestration code and into the `MES.Dashboard.Domain` aggregate so the system has one place for task rules, normalization, and common state transitions.

## Why this matters

Right now the app still spreads task rules across:

- `Services/TaskService.cs`
- `Services/TaskActivityService.cs`
- `Components/Pages/TaskBoard.razor.cs`
- mapping helpers and persistence adapters

That works, but it is still an anemic model. The domain layer should own the behavior that defines what a task is and how it changes.

## What was added first

The first implementation pass now includes:

- `Task.PrepareForSave(...)`
- workflow helpers like `MoveToStatus(...)`, `AssignTo(...)`, and `ChangePriority(...)`
- attachment management helpers
- factories for `TaskNote` and `TaskActivityLog`

This keeps the design evolutionary instead of forcing a full rewrite of the task board or sync contracts.

## Follow-up phases

### Phase 1: Complete aggregate behavior

Add richer task lifecycle methods where they help the application layer:

- promote from backlog to active work
- mark the task complete
- capture field changes as structured domain changes
- add note and attachment convenience methods if the aggregate grows further

### Phase 2: Reduce orchestration duplication

Move repeated create/update comparison logic out of `TaskService` and into the aggregate or a small domain helper so services only coordinate persistence and side effects.

### Phase 3: Add domain tests as a guardrail

Keep the domain project covered with direct unit tests for:

- normalization
- workflow transitions
- attachment binding
- note and activity factories

### Phase 4: Promote richer read models carefully

If the UI starts needing more semantic task information, add read-only computed properties or lightweight view helpers instead of reintroducing business logic in Razor components.

## Implementation rule

New task behavior should land in the domain layer first, then be consumed by services and UI projections. If a rule is duplicated in multiple layers, the domain model is the source of truth.
