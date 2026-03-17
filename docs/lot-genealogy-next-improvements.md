# Lot Genealogy Next Improvements

## Purpose
This document defines the design and implementation plan for the next genealogy improvements requested after the first end-to-end version was delivered.

This scope covers:
1. hiding temporary MES system lots like `{LOT_ID}#S(n)` from the tree
2. showing `COMBINE`, `SPLIT`, and `MERGE` events clearly in the tree
3. fixing duplicate/self-referential branch structure
4. defaulting max depth to `6` while still allowing manual increase

Primary evidence source for the current behavior:
- [DEBUG_LOGS_GENEOLOGY.txt](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/docs/DEBUG_LOGS_GENEOLOGY.txt)

## Current Problem Summary

### 1. System lot noise at DPL and combine-back stages
Temporary lots such as `P260600004.02#S1` are appearing as normal nodes in the tree.

Business expectation:
- these are MES system lots
- the user should see the mother lot and child lot relationship directly
- the temporary split/combine system lots should not clutter the branch

### 2. Transaction type is not obvious in the tree view
Although the backend already carries event metadata, the tree does not yet communicate the relationship event strongly enough for users to scan branch history quickly.

Business expectation:
- each depth should show whether the branch came from `SPLIT`, `COMBINE`, or `MERGE`

### 3. Duplicate/self-referential branches
Observed example:

```text
P260600004.04
-> P260400029.05
   -> P260600004.04
      -> P260600004.05
         -> P260600004.04
```

This makes the genealogy difficult to trust and suggests the traversal is revisiting logically equivalent branches under different candidate interpretations.

### 4. Depth defaults are unsafe
The current UI allows an empty max depth, which means traversal can expand too far.
The reported hang was caused by depth growing beyond `300`, eventually timing out.

Business expectation:
- default max depth should be `6`
- user can manually increase it if needed

## Root-Cause Findings From Debug Logs

The debug log shows two major technical causes for the strange structure.

### Finding A: traversal is using bidirectional relationship interpretation too broadly
The current Phase 2 traversal maps split/combine/history pairs in both directions when a lot matches either `LOT_ID` or `FROM_TO_LOT_ID`.

That produces loops such as:
- `P260600004.04 -> P260400029.05`
- then later `P260400029.05 -> P260600004.04`

This is the main reason the same resolved lot reappears under its own branch.

### Finding B: snapshot loading collapses different operational contexts back to the current lot state
The debug log contains entries like:

```text
entering node. LotId=P260600004.04 OperId=41170
snapshot loaded. LotId=P260600004.04 OperId=61020
```

That means the traversal enters a historical branch node for `41170`, but snapshot lookup returns the current lot state at `61020`.

Impact:
- node identity becomes unstable
- different historical nodes collapse back into the same current node
- the same lot appears repeatedly under different parents

### Finding C: system lots create noisy intermediate nodes
The log shows nodes such as:
- `P260600004.02#S1`
- `P260400029.01#S4`

These occur heavily around `41010` and nearby history operations, which aligns with the DPL split/combine system-lot behavior described by business.

### Finding D: enrichment amplifies the cost of duplicate traversal
Once duplicate branches exist, enrichment repeats for the same logical lot many times.
The debug log shows repeated enrichment for:
- `P260600004.04`
- `P260400029.05`
- `P260600004.02#S1`

So the structural duplication is both a correctness problem and a performance problem.

## Design Changes

## Change 1: Introduce system-lot elision in the logical tree

### Rule
If a lot id matches the system-lot pattern:
- `^.+#S\d+$`

it must not appear as a visible tree node.

### Business intent
Instead of:

```text
MOTHER LOT -> SYSTEM LOT -> CHILD LOT
```

the tree should show:

```text
MOTHER LOT -> CHILD LOT
```

### Design approach
Add a tree-normalization pass after raw traversal but before enrichment/UI mapping:

1. detect whether a node is a system lot
2. if yes:
   - do not render the node
   - reconnect its parent directly to its visible child or children
3. preserve the underlying relationship evidence in edge metadata

### Edge behavior
If:
- parent -> system lot is `COMBINE`
- system lot -> child is `SPLIT`

the normalized edge must preserve enough metadata for the UI to show what happened.

Recommended metadata additions:
- `relationshipDisplayType`
- `suppressedSystemLotIds`
- `suppressedEventChain`

### Scope note
This normalization should be tree-view only for now.
The raw export and debug paths may still retain original nodes if needed later, but the visible operator tree should suppress them.

## Change 2: Make relationship events explicit in the tree

### Rule
Each visible edge or parent-row relation must display the transaction type:
- `SPLIT`
- `COMBINE`
- `MERGE`

Additional values can still exist:
- `REWORK`
- `INFERRED`

### Design approach
Use the existing `LotGenealogyEdgeDto.EventType` as the canonical source.

UI improvements:
1. show an event badge adjacent to the parent link
2. color-code event types consistently
3. if a system lot was suppressed, show the normalized event summary on the visible edge

Example:

```text
P260400029.05 [COMBINE]
P260600004.05 [SPLIT]
```

### Data contract adjustment
Add optional display fields to `LotGenealogyEdgeDto`:
- `DisplayEventType`
- `DisplayLabel`

This keeps normalization logic out of the Razor component.

## Change 3: Replace bidirectional candidate interpretation with rule-driven direction

### Rule source
Use `MWIPLOTHIS` rules exactly as provided:

#### `SPLIT`
- `TRAN_CODE = SPLIT` and `FROM_TO_FLAG = T`
  - `FROM_TO_LOT_ID` is the mother lot of current `LOT_ID`
- `TRAN_CODE = SPLIT` and `FROM_TO_FLAG = F`
  - `FROM_TO_LOT_ID` is the child lot created from current `LOT_ID`

#### `COMBINE` / `MERGE`
- `TRAN_CODE = COMBINE|MERGE` and `FROM_TO_FLAG = T`
  - `FROM_TO_LOT_ID` is the lot combined or merged into current `LOT_ID`
- `TRAN_CODE = COMBINE|MERGE` and `FROM_TO_FLAG = F`
  - `FROM_TO_LOT_ID` is the lot that current `LOT_ID` was combined or merged into

### Design approach
Stop treating relationship rows as symmetric.

Instead:
1. carry `FROM_TO_FLAG` into candidate query models
2. interpret parent-vs-child direction using transaction code plus flag
3. only emit upstream candidates consistent with the business rule

### Expected effect
This should eliminate the artificial:
- child -> parent -> same child

patterns that currently appear in the debug log.

## Change 4: Make node identity include historical context

### Current problem
The traversal enters:
- `LotId=P260600004.04 OperId=41170`

but snapshot lookup collapses it back to:
- `OperId=61020`

### Design approach
Introduce an internal genealogy node key:
- `LotId`
- `RequestedOperId`
- optionally `HistSeq` or evidence time when available

Recommended internal type:
- `GenealogyNodeKey`

```text
LotId + RequestedOperId + EvidenceSource + EvidenceHistSeq
```

### Snapshot loading behavior
`GetLotSnapshotAsync(...)` should prefer:
1. the current row only when the requested operation matches the current lot state
2. otherwise a history-aligned snapshot matching the requested operation
3. if no exact historical snapshot is available, keep the requested operation on the node rather than collapsing silently to the current state

### Expected effect
This prevents:
- historical node `41170`
from being materialized as
- current node `61020`

which is one of the main duplication drivers.

## Change 5: Tighten repeated-node and repeated-edge protection

### Current issue
The current repeated-edge check is not enough because logically equivalent nodes can still appear with different candidate paths.

### Design approach
Track both:
- visited edges
- visited node keys within the current branch path

Recommended safeguards:
1. branch-local `HashSet<GenealogyNodeKey>`
2. global repeated-edge detection
3. if a candidate would re-enter the same node key already on the active path:
   - do not recurse
   - add a warning or debug log

This should prevent self-referential chains even when history is noisy.

## Change 6: Default max depth to 6 in UI and API flow

### Rule
If the user does not specify max depth:
- use `6`

### Design approach

#### MAUI page
In `LotGenealogy.razor`:
- initialize `maxDepthText = "6"`
- preserve the ability to increase manually

#### API request handling
If `MaxDepth` is null:
- normalize to `6` before traversal

This ensures:
- UI default is safe
- API remains protected even if a future client forgets to send the field

### Optional follow-up
Add preset depth buttons:
- `6`
- `12`
- `24`

but this is optional for the first fix pass.

## Proposed Implementation Plan

## Workstream A: Correct traversal direction
Objective:
Fix the upstream candidate logic so the tree no longer loops through the same lots incorrectly.

Tasks:
1. extend history candidate query models to include `FROM_TO_FLAG`
2. interpret `SPLIT`, `COMBINE`, and `MERGE` using the provided rule table
3. remove the current bidirectional mapping logic for these event types
4. add branch-local visited node key tracking

Files likely affected:
- `MES.SyncApi/Services/Genealogy/GenealogyQueryService.cs`
- `MES.SyncApi/Services/Genealogy/GenealogyTraversalService.cs`

Definition of done:
- duplicate self-branch patterns no longer appear for the representative debug lot

## Workstream B: Preserve historical node identity
Objective:
Keep historical branches from collapsing back to the current lot state.

Tasks:
1. add `GenealogyNodeKey`
2. revise snapshot loading to prefer requested `OPER`
3. if current-state snapshot does not match requested context, use history-aligned values instead
4. update repeat detection to use node key instead of lot id alone

Files likely affected:
- `MES.SyncApi/Services/Genealogy/GenealogyTraversalService.cs`
- `MES.SyncApi/Services/Genealogy/GenealogyQueryService.cs`
- possibly internal helper models

Definition of done:
- a node entered as `LOT_ID + OPER = 41170` is not materialized as `61020` unless explicitly intended

## Workstream C: Suppress system lots in the visible tree
Objective:
Hide `#S` system lots while preserving the logical genealogy path.

Tasks:
1. add system-lot detector
2. add normalization pass to collapse system-lot nodes
3. preserve suppressed event chain metadata for visible edges
4. add warning/debug annotations as needed

Files likely affected:
- `MES.SyncApi/Services/Genealogy/GenealogyTraversalService.cs`
- possibly a new tree normalizer service/helper
- `MES.Dashboard.Application/Operations/Genealogy/Contracts/*.cs`

Definition of done:
- no `#S` node is shown in the MAUI tree
- mother-to-child relationship remains visible

## Workstream D: Tree UX event visibility
Objective:
Make split/combine/merge obvious at a glance.

Tasks:
1. add display metadata to edge DTO
2. update `GenealogyTreeNode.razor` to render event badges near the parent relation
3. add distinct styling for `SPLIT`, `COMBINE`, and `MERGE`

Files likely affected:
- `MES.Dashboard.Application/Operations/Genealogy/Contracts/LotGenealogyDtos.cs`
- `Components/Genealogy/GenealogyTreeNode.razor`
- `Components/Genealogy/GenealogyTreeNode.razor.css`

Definition of done:
- each branch shows the relationship type clearly

## Workstream E: Safe depth defaults
Objective:
Prevent unbounded searches unless explicitly requested.

Tasks:
1. set MAUI default to `6`
2. normalize null API `MaxDepth` to `6`
3. keep manual user override support
4. add a warning when recursion hits the depth limit

Files likely affected:
- `Components/Pages/LotGenealogy.razor`
- `MES.SyncApi/Services/Genealogy/GenealogyTraversalService.cs`
- `MES.SyncApi/Services/Genealogy/GenealogyInputResolutionService.cs`

Definition of done:
- a blank search uses max depth `6`
- deep runaway traversal no longer happens by default

## Recommended Delivery Order
Implement in this order:

1. traversal direction fix
2. historical node identity fix
3. system-lot suppression
4. event badges in the tree
5. safe depth default

Reason:
- the UI problems are mostly consequences of incorrect traversal shape
- tree cosmetics should come after structural correctness

## Testing Plan

### Primary regression lot
Use the lot shown in the debug evidence:
- `P260600004.04`

Expected validation points:
- no repeated `P260600004.04` loop under the same branch
- `#S` lots are not visible
- `COMBINE` and `SPLIT` are visible on the branch edges
- default max depth is `6`

### Additional test cases
1. DPL system-lot scenario
   - verify mother -> child display without visible `#S` lots
2. split-only scenario
   - verify mother and child direction is correct
3. combine-only scenario
   - verify combine target direction is correct
4. merge scenario
   - verify merge target direction is correct
5. deep genealogy
   - verify default depth stops expansion safely

## Open Questions
These are the only remaining design questions I would want confirmed before coding:

1. When a system lot is suppressed, do you want the visible edge label to show:
   - only the final dominant event, or
   - a combined label such as `SPLIT -> COMBINE`?

2. For `MERGE`, should the tree badge show:
   - `MERGE`
   - or treat it visually the same as `COMBINE` while preserving raw event metadata in the detail panel?

Everything else in this improvement set is sufficiently defined to implement safely.
