# Lot Genealogy Technical Design

## Purpose
This document translates the business requirements in [lot-genealogy-dashboard.md](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/docs/lot-genealogy-dashboard.md) into an implementation-oriented technical design for Phase 1.

The design goal is to deliver a read-only, explainable, and reusable genealogy platform:
- reusable by the MAUI dashboard and future pages
- safe for long-running MES genealogy queries
- explicit about evidence quality and incomplete data
- aligned with the existing layered architecture of this repository

## Phase 1 Scope
Phase 1 covers:
- upstream genealogy only
- search by `LOT_ID`, `WAFER_ID`, or `BOX_ID`
- tree rendering
- branch-level grouped timeline
- split / combine / merge / rework / adapt / loss visibility
- export as flattened edge rows
- partial response behavior when data is incomplete

Phase 1 excludes:
- downstream traversal
- bidirectional graph exploration
- write/update actions
- caching optimization before correctness is verified
- timeline export

## Confirmed Design Decisions

### API boundary
Genealogy must be implemented as a server-side API so the UI remains thin and the service can be reused by future pages.

### `BOX_ID` resolution
Current `BOX_ID` lookup uses `CWIPLOTPAK.LPN_BOX`.

Future `BOX_ID` behavior must support customer-specific resolution rules.
Customer context will be derived from `MWIPLOTSTS.LOT_CMF_4`.

### Stop conditions
Traversal must stop at the first upstream lot found at operation `11010`.

`21040` (`PNP`) is a panel-to-assembly linkage point, not the terminal stop if an assembly parent branch continues to `11010`.

If both panel linkage and assembly stop logic are encountered, `11010` wins.

### Lot disambiguation
Lot disambiguation must use `OPER`.
This is required because one operation can contain multiple transactions from `START` until `END`.

### Inferred relationship definition
An inferred relationship exists only when explicit genealogy records are missing and the parent-child link is reconstructed from current structures such as:
- `CWIPLOTWAF`
- `CWIPLOTPAK`

### Timeline format
Timeline will be returned as grouped-by-node sections within the selected branch.

### Export format
Export will use flattened CSV-style rows with one row per genealogy edge.
Timeline data is excluded from Phase 1 export.

## Architecture

## Layering goals
The feature should preserve the current repository direction:
- `MES.Dashboard.Application` defines contracts and client abstractions
- `MES.SyncApi` hosts reusable server-side endpoints
- server-side services isolate genealogy orchestration from controller code
- MAUI consumes an API client abstraction and remains a presentation layer

## Target solution shape

### 1. `MES.Dashboard.Application`
Add a genealogy contract area for request/response DTOs and client-facing abstractions.

Recommended additions:
- `Operations/Genealogy/Contracts/`
- `Interfaces/Services/ILotGenealogyApiClient.cs`

Suggested DTOs:
- `LotGenealogySearchRequest`
- `LotGenealogyTreeResponse`
- `LotGenealogyNodeDto`
- `LotGenealogyEdgeDto`
- `LotGenealogyTimelineSectionDto`
- `LotGenealogyTimelineEntryDto`
- `LotGenealogyWarningDto`
- `LotGenealogyExportRequest`
- `LotGenealogyExportRowDto`

Suggested enums:
- `GenealogySearchType`
- `GenealogyRelationshipSource`
- `GenealogyEventType`
- `GenealogyWarningCode`

### 2. `MES.SyncApi`
Add the reusable genealogy API and the orchestration services that back it.

Recommended additions:
- `Controllers/LotGenealogyController.cs`
- `Services/Genealogy/`

Suggested services:
- `IGenealogyInputResolutionService`
- `IGenealogyQueryService`
- `IGenealogyTraversalService`
- `IGenealogyEnrichmentService`
- `IGenealogyExportService`

### 3. Oracle genealogy query access
Genealogy queries should run on the server side against Oracle through a dedicated read-only data access abstraction.

Recommended additions:
- a small Oracle repository abstraction local to `MES.SyncApi`, or
- a shared operational Oracle project if the team wants reuse later

Phase 1 recommendation:
- keep the first implementation inside `MES.SyncApi` to reduce project churn
- extract to a shared project only after the query layer stabilizes

### 4. `MauiApp1`
Add a new genealogy page and a custom expandable tree component that consumes the API abstraction.

Recommended additions:
- `Components/Pages/LotGenealogy.razor`
- `Components/Pages/LotGenealogy.razor.css`
- `Components/Genealogy/GenealogyTree.razor`
- `Components/Genealogy/GenealogyTreeNode.razor`
- `Components/Genealogy/GenealogyDetailPanel.razor`

## API Design

### Endpoints
Recommended Phase 1 endpoints:
- `POST /api/v1/genealogy/resolve`
- `POST /api/v1/genealogy/tree`
- `POST /api/v1/genealogy/export`

Operational note:
- the MAUI page may call only `tree` and `export` in the first implementation
- `resolve` is still useful for future pages and diagnostics

### `tree` request
Suggested request shape:

```json
{
  "searchType": "LOT_ID",
  "searchValue": "string",
  "includeTimeline": true,
  "includeLoss": true,
  "includeRework": true,
  "maxDepth": null
}
```

### `tree` response
Suggested response shape:

```json
{
  "searchType": "LOT_ID",
  "searchValue": "string",
  "resolvedLotId": "string",
  "resolvedCustomerId": "A03",
  "warnings": [],
  "tree": {
    "nodeId": "string",
    "lotId": "string",
    "lotType": "string",
    "product": "string",
    "stage": "string",
    "operId": "string",
    "operName": "string",
    "qty": {
      "qty1": 0,
      "qty2": 0,
      "qty3": 0,
      "startQty2": 0,
      "lossQty": 0
    },
    "panelOrSubPanelIds": [],
    "reelIds": [],
    "boxIds": [],
    "relationshipToParent": null,
    "children": []
  },
  "timelineSections": []
}
```

### `export` response
Recommended export format:
- `text/csv`

Recommended one-row-per-edge columns:
- `SearchType`
- `SearchValue`
- `ResolvedLotId`
- `ParentLotId`
- `ChildLotId`
- `ParentOper`
- `ChildOper`
- `ParentOperName`
- `ChildOperName`
- `RelationshipEventType`
- `RelationshipSource`
- `IsInferred`
- `IsRework`
- `IsRepeatedLot`
- `ParentQty1`
- `ParentQty2`
- `ParentStartQty2`
- `ParentLossQty`
- `ChildQty1`
- `ChildQty2`
- `ChildStartQty2`
- `ChildLossQty`
- `PanelOrSubPanelIds`
- `ReelIds`
- `BoxIds`
- `Warnings`

## Traversal and Query Design

## High-level flow
1. Resolve the starting lot and customer context.
2. Load the root lot snapshot.
3. Resolve parent relationship candidates.
4. Rank candidates by evidence strength.
5. Construct edges and recurse upstream.
6. Enrich node metadata.
7. Aggregate grouped timeline sections for the selected branch.
8. Return full or partial response with warnings.

## Input resolution rules

### `LOT_ID`
- first attempt `MWIPLOTSTS`
- if not found, fallback to `MWIPLOTHIS`

### `WAFER_ID`
- first attempt `CWIPLOTWAF.WAFER_ID`
- fallback to `CWIPLOTWFH`

### `BOX_ID`
- resolve from `CWIPLOTPAK.LPN_BOX`
- derive `CUSTOMER_ID` from `MWIPLOTSTS.LOT_CMF_4` after the lot is resolved

## Parent resolution priority
The service should resolve upstream candidates in this order:
1. `MWIPLOTSPL`
2. `MWIPLOTCMB`
3. `SB_WIP_LOT_PNP`
4. `CWIPLOTWAF`
5. `CWIPLOTWFH`
6. `MWIPLOTHIS`
7. `MWIPLOTRWK`
8. `MWIPFLWOPR` for route-order support when needed

## Candidate selection rules
- prefer direct genealogy tables over history-derived relationships
- prefer history-derived relationships over inferred current-table relationships
- use `OPER` to distinguish repeated use of the same lot id
- order records by `TRAN_TIME`, then `HIST_SEQ`
- do not invent a parent-child edge without supporting evidence

## Stop rules
- stop immediately when the first upstream `11010` lot is found
- include the `21040` panel-to-assembly linkage when present
- if no valid upstream parent exists, stop and return partial genealogy

## Relationship source annotation
Each edge must be labeled with one of:
- `DIRECT`
- `HISTORY`
- `INFERRED`

Each warning must explain why the annotation exists.

## Event semantics
- `MERGE` and `COMBINE` both resolve through `MWIPLOTCMB`
- `SPLIT` resolves through `MWIPLOTSPL`
- `REWORK` becomes a branch condition and warning
- `ADAPT` remains timeline-only unless another source proves a true parent-child edge
- `LOSS` contributes only to current-stage loss display

## Incomplete data behavior
If a relationship is reconstructed from current-state structures because explicit genealogy history is missing:
- preserve the branch
- label the edge `INFERRED`
- add a warning that the relationship was inferred from current tables

If one branch cannot continue:
- continue rendering other valid branches

## Data Access Design

## Query layering
Do not use one large genealogy query.
Use purpose-specific query methods grouped by concern.

Suggested query groups:

### Start context queries
- lot snapshot by `LOT_ID`
- lot history fallback by `LOT_ID`
- wafer lookup by `WAFER_ID`
- wafer history fallback by `WAFER_ID`
- pack lookup by `LPN_BOX`

### Relationship queries
- split parents
- combine / merge parents
- panel-to-assembly mappings
- current wafer/panel inferred links
- historical wafer inferred links
- history-derived parent candidates
- rework links

### Enrichment queries
- operation description lookup
- current-stage loss lookup
- reel lookup
- box lookup
- panel / sub-panel enrichment

### Timeline queries
- node history events
- branch section grouping materialization

## SQL rules
- Oracle queries remain read-only
- fetch only required columns
- preserve raw MES values
- keep table-specific mapping logic isolated
- pass `CancellationToken` through all IO-bound service methods where possible

## UI Design

## Primary page layout

### Search panel
- search type selector
- search value input
- search button
- export button

### Result summary panel
- resolved input
- resolved lot id
- resolved customer id
- warning badges
- incomplete history badges

### Main content
- left or center genealogy tree
- right detail panel

### Detail panel
- selected node fields
- quantity details
- loss details
- relationship evidence summary
- grouped branch timeline

### Loading and error states
- full-page loading indicator for long-running searches
- partial-response warnings
- explicit empty-state and not-found-state messages

## Tree UX rules
- nodes must be expandable/collapsible
- edge or node badges must show split / combine / merge / rework / inferred
- repeated lot id must be visibly flagged
- the initial view should emphasize readability over dense graph behavior
- Phase 1 should use a nested tree rather than a canvas graph

## Visual direction
The page should feel more intentional than the existing basic pages:
- stronger hierarchy between search, tree, and detail areas
- warning colors reserved for evidence quality and branch problems
- long values truncated safely with hover/selection support
- desktop-first tree readability with mobile-safe stacking

## Testing Strategy

## Unit test priorities
- search type resolution
- `BOX_ID` resolution through `LPN_BOX`
- customer derivation from `LOT_CMF_4`
- `21040` linkage behavior
- stop at first `11010`
- repeated lot id handling with `OPER`
- inferred relationship labeling
- branch continuity when one branch is incomplete
- export flattening one row per edge

## API test priorities
- success responses
- partial responses with warnings
- not-found handling
- validation handling
- CSV export content type and row generation

## UI test priorities
- loading state
- warning rendering
- expand/collapse behavior
- node selection changes detail panel
- export trigger behavior

## Risks and Mitigations

## Risk: query complexity and latency
Mitigation:
- keep queries granular
- instrument timings in server logs
- defer caching until correctness is validated

## Risk: ambiguous genealogy reconstruction
Mitigation:
- preserve relationship source labeling
- surface warnings instead of hiding uncertainty
- avoid synthetic edge creation without evidence

## Risk: same lot id reused across operations
Mitigation:
- use `OPER` as part of disambiguation
- track visited edges, not only visited lot ids

## Risk: overloading the MAUI page
Mitigation:
- keep genealogy orchestration on the API
- return a ready-to-render tree payload

## Phase 1 Definition of Done
- reusable server-side genealogy API exists
- MAUI page can search by `LOT_ID`, `WAFER_ID`, and `BOX_ID`
- genealogy tree renders upstream traceability
- `21040` linkage and `11010` stop are correctly handled
- direct / history / inferred relationship evidence is exposed
- grouped branch timeline is visible
- flattened CSV export works one row per edge
- page remains read-only
- tests cover core traversal and export behavior
