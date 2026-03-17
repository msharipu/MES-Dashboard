# Taskboard Revamp Design And Implementation Plan

## Why this revamp is needed

The current `/taskboard` page has grown feature-by-feature and now mixes several different jobs in one surface:

- board overview
- filtering
- conflict handling
- task creation and editing
- attachments and image paste
- manual status movement

This makes the page feel crowded, and the current interaction model is fighting the user in a few places.

## Current issues observed in the code

### 1. Task modal closes too easily

In `Components/Pages/TaskBoard.razor`, the task dialog is rendered as:

- outer modal container with `@onclick="CloseModal"`
- inner dialog with `@onclick:stopPropagation="true"`

This means any click that lands outside the dialog body closes the modal immediately. When a user is selecting text near the edge, dragging the mouse, or releasing outside the dialog bounds, it can close unexpectedly.

### 2. Drag and drop looks supported, but is not actually wired

There is a helper in `wwwroot/js/kanban-dnd.js`, and the CSS suggests draggable cards:

- `.kanban-card { cursor: grab; }`
- `.kanban-col.drop-hover { ... }`

But the board is still using a manual "Move mode" with buttons. The actual cards and columns are not wired with real drag/drop handlers in `TaskBoard.razor`, so the UI promises drag behavior without delivering it.

### 3. The create/edit flow is too dense

The current dialog contains many fields in one long vertical form:

- title
- template
- owner
- status
- tool / lot
- due date
- category / team / shift
- attachments
- notes
- activity timeline

This is powerful, but it is heavy for quick entry.

### 4. The board is trying to be both a dashboard and a workbench

The page currently renders:

- a full filter card
- preset chips
- summary cards
- sync conflict area
- move mode banner
- the board
- large task modal

That makes the main board less scannable than it should be.

## Existing backend and platform constraints

The good news is that most of the backend pieces already exist and are reusable:

- `TaskService` already supports create, update, delete, note logging, attachment queueing, and activity history
- sync already flows through local outbox/inbox plus `MES.SyncApi` `sync/push` and `sync/pull`
- conflict handling already exists in the UI and local services
- no immediate API contract change is required for a UI revamp

This means we should treat the first revamp as a front-end architecture cleanup, not a backend rewrite.

## Recommended product direction

### Core design principle

Make the board fast for the 80% case:

- scan tasks quickly
- move tasks quickly
- create a task quickly
- open details only when needed

Instead of putting all fields in the board at once, split the experience into 3 layers:

1. **Board layer**
   - optimized for scan and drag
   - compact cards
   - status movement should be direct

2. **Quick add / quick edit layer**
   - only essential fields
   - designed for fast creation and small updates

3. **Full detail workspace**
   - richer editor for notes, attachments, activity timeline, and conflict context

## Recommended UX redesign

### A. Replace the current task modal with a right-sized task workspace

Use two task entry modes:

#### Mode 1: Quick Add

Small centered modal or slide-over with only:

- title
- priority
- owner
- status
- lot id
- tool id
- due date

Optional defaults:

- category/team/shift from active preset or template

This should be the default for new tasks from the FAB.

#### Mode 2: Full Details

Open a larger drawer or modal only when the user clicks `Details`.

This surface contains:

- full note editor
- attachments
- image preview
- task activity timeline
- advanced metadata

This keeps the main create flow lightweight while preserving power features.

### B. Make drag and drop the primary move action

The board should support:

- drag a card to a column
- column highlights on hover
- drop to update task status
- optimistic UI update with local save

The current button-based move mode can remain as a fallback for accessibility, but it should stop being the primary workflow.

Recommended behavior:

- desktop: drag and drop
- touch / fallback: "Move to..." action in card menu

### C. Simplify the card design

Current cards expose too many badges at once. Keep the card compact and structured:

Top row:

- title
- priority

Second row:

- owner
- due / overdue state

Third row:

- only the most useful chips:
  - lot
  - tool
  - team or category, but not all at once

Collapsed note preview:

- 1 to 2 lines max

Secondary details should move to the detail workspace.

### D. Rebalance the page layout

Recommended layout:

1. Header bar
   - board title
   - sync button
   - quick add button
   - maybe "My queue" toggle

2. Compact filter strip
   - search
   - owner
   - priority
   - preset
   - "More filters" drawer

3. Board summary chips
   - overdue
   - unassigned
   - my queue
   - backlog aging

4. Kanban board

5. Conflict inbox
   - move below the board or behind a separate expandable panel

The board should remain the visual priority.

### E. Make modal behavior safer

The task dialog should not close accidentally when the user is selecting text or dragging beyond the dialog edge.

Recommended modal rules:

- close on explicit close button
- close on `Esc`
- optional close on backdrop click only when there are no unsaved changes
- if there are unsaved changes, show confirm-close

This is especially important because task notes and attachments are high-effort inputs.

## Suggested technical design

### Frontend component split

Break the current `TaskBoard.razor` into smaller components:

- `TaskBoardPage`
  - orchestration only
- `TaskBoardHeader`
  - title, sync, quick add, presets
- `TaskBoardFilters`
  - compact filters + advanced filter sheet
- `TaskBoardColumn`
  - one column
- `TaskBoardCard`
  - one task card
- `TaskQuickAddModal`
  - fast create form
- `TaskDetailDrawer` or `TaskDetailModal`
  - full edit/details surface
- `TaskConflictPanel`
  - sync conflicts

This will make the page much easier to evolve.

### Existing backend usage

We can keep using the existing services in Phase 1:

- `TaskService.GetAllTasksAsync()`
- `TaskService.GetTaskByIdAsync()`
- `TaskService.CreateTaskAsync()`
- `TaskService.UpdateTaskAsync()`
- `TaskService.DeleteTaskAsync()`
- `TaskService.GetTaskActivityAsync()`
- `ISyncOrchestrator.TriggerManualSyncAsync()`
- conflict services already present in the page

No backend endpoint changes are required for:

- drag to change status
- compact cards
- quick-add modal
- safer modal behavior
- board layout changes

### Recommended future API improvements

These are optional, not required for the first revamp:

1. Add a lightweight task summary endpoint for remote-first board loading
2. Add server-backed board metrics instead of calculating everything client-side
3. Add patch-style task updates for status-only changes
4. Add assignment shortcuts if identity/user context becomes real

## Proposed implementation phases

### Phase 0: UX stabilization

Goal: fix the most frustrating interactions without changing the whole design.

Scope:

- stop accidental modal close
- add `Esc` handling
- add unsaved-change guard
- make the current dialog scroll safely
- reduce the card visual density slightly

Files likely touched:

- `Components/Pages/TaskBoard.razor`
- `Components/Pages/TaskBoard.razor.cs`
- `Components/Pages/TaskBoard.razor.css`
- a small JS helper in `wwwroot/js`

### Phase 1: Real drag and drop

Goal: make movement feel like a real kanban board.

Scope:

- wire draggable cards
- wire column drop zones
- remove or demote "Move mode"
- update status through `TaskService.UpdateTaskAsync()`
- show optimistic feedback and hover states

Files likely touched:

- `Components/Pages/TaskBoard.razor`
- `Components/Pages/TaskBoard.razor.cs`
- `Components/Pages/TaskBoard.razor.css`
- `wwwroot/js/kanban-dnd.js`

### Phase 2: Split quick add from full details

Goal: make task creation fast and task editing powerful without forcing both at once.

Scope:

- create `TaskQuickAddModal`
- create `TaskDetailDrawer` or `TaskDetailModal`
- move attachments and activity timeline out of quick add
- keep templates, but make them light-touch

Files likely touched:

- new components under `Components/TaskBoard/`
- `TaskBoard.razor`
- `TaskBoard.razor.cs`

### Phase 3: Board layout refresh

Goal: make the page easier to scan.

Scope:

- compress filters into a lean toolbar
- keep advanced filters in expandable section or sheet
- move conflict inbox lower or into a dedicated panel
- streamline summary cards
- simplify card metadata

### Phase 4: Backend-aligned enhancements

Goal: improve performance and prepare for broader adoption.

Scope:

- optional task summary query model
- optional server metrics
- optional status-only sync optimization

## Implementation order I recommend

1. **Phase 0 first**
   - immediate pain relief
   - lowest risk

2. **Phase 1 second**
   - delivers the biggest perception upgrade
   - makes the board finally behave like a kanban board

3. **Phase 2 third**
   - reduces form fatigue

4. **Phase 3 fourth**
   - polish and clarity

5. **Phase 4 only if needed**
   - backend work after UI direction is validated

## Concrete recommendations for this repo

### Recommendation 1

Do **not** rewrite the backend first.

The current local-task + outbox/sync architecture is enough for the first revamp. We should validate the interaction model before changing sync contracts.

### Recommendation 2

Replace the current click-to-close modal behavior immediately.

This is a correctness and trust issue, not just polish.

### Recommendation 3

Bring back true drag and drop before adding more taskboard features.

Right now the board visually signals drag behavior, but the workflow is still manual. That mismatch is hurting usability.

### Recommendation 4

Split creation from editing.

Quick add should be quick. Full details should be powerful. Trying to make one form satisfy both is what is making the page feel complicated.

## Success criteria

The revamp is successful if:

- users can create a task in under 10 seconds for common cases
- moving a task between columns takes one direct gesture
- the task dialog never closes unexpectedly
- the board is readable without opening every card
- conflict handling remains available but does not dominate the page

## Proposed next build sequence

If we start implementation, I recommend this sequence:

1. modal safety pass
2. real drag/drop pass
3. quick add modal
4. full detail drawer
5. filter + board layout cleanup

That gives us value early and avoids a risky big-bang rewrite.
