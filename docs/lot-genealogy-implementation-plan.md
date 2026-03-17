# Lot Genealogy Implementation Plan

## Purpose
This plan breaks the genealogy dashboard into delivery phases that fit the current repository architecture and reduce implementation risk.

It is intentionally biased toward:
- correctness before optimization
- reusable server-side services
- thin UI orchestration
- visible evidence and warnings instead of hidden assumptions

Primary design reference:
- [lot-genealogy-technical-design.md](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/docs/lot-genealogy-technical-design.md)

Business requirements source:
- [lot-genealogy-dashboard.md](/c:/Users/SBOAAAPP09T2/source/repos/MauiApp1/docs/lot-genealogy-dashboard.md)

## Current Status
Implemented:
- Phase 0 foundation and contracts
- Phase 1 input resolution and root context
- Phase 2 core traversal engine
- Phase 3 enrichment and grouped timeline
- Phase 4 CSV export
- Phase 5 MAUI page and UI composition
- Phase 6 logging, validation, and documentation hardening

Remaining follow-up work is now operational polish and test depth rather than missing core functionality.

## Delivery Principles
- keep the feature read-only
- implement the reusable API before the page UX
- prefer small vertical slices over a single large merge
- add tests as each slice stabilizes
- defer caching until baseline genealogy correctness is trusted

## Phase 0: Foundation and Contracts
Objective:
Create the minimum shared contracts and dependency seams needed for server-side genealogy work.

Deliverables:
- genealogy DTOs in `MES.Dashboard.Application`
- genealogy client abstraction for MAUI
- controller/service interface skeletons in `MES.SyncApi`
- DI registration for genealogy services

Suggested files:
- `MES.Dashboard.Application/Operations/Genealogy/Contracts/*.cs`
- `MES.Dashboard.Application/Interfaces/Services/ILotGenealogyApiClient.cs`
- `MES.SyncApi/Controllers/LotGenealogyController.cs`
- `MES.SyncApi/Services/Genealogy/*.cs`

Acceptance criteria:
- solution compiles with genealogy contracts and empty service wiring
- controller routes exist and validate request shape
- MAUI can depend on the API abstraction without direct HTTP calls in components

## Phase 1: Input Resolution and Root Context
Objective:
Resolve search input safely and return the normalized genealogy start context.

Deliverables:
- `LOT_ID` direct resolution
- `WAFER_ID` resolution through current and history wafer tables
- `BOX_ID` resolution through `CWIPLOTPAK.LPN_BOX`
- customer derivation from `MWIPLOTSTS.LOT_CMF_4`
- root warnings for not-found and ambiguous cases

Core implementation tasks:
1. add Oracle resolution queries for:
   - `MWIPLOTSTS`
   - `MWIPLOTHIS`
   - `CWIPLOTWAF`
   - `CWIPLOTWFH`
   - `CWIPLOTPAK`
2. implement `GenealogyInputResolutionService`
3. expose `resolve` and reuse it inside `tree`
4. add tests around each input path

Acceptance criteria:
- all three search types resolve correctly
- response includes `resolvedLotId`
- response includes `resolvedCustomerId` when available
- not-found behavior returns clear warnings

## Phase 2: Core Traversal Engine
Objective:
Build the upstream tree correctly before adding full enrichment.

Deliverables:
- recursive traversal engine
- visited-node and visited-edge protection
- evidence ranking and edge labeling
- `21040` linkage handling
- terminal stop at first `11010`
- partial-branch continuation on incomplete history

Core implementation tasks:
1. implement candidate queries for:
   - `MWIPLOTSPL`
   - `MWIPLOTCMB`
   - `SB_WIP_LOT_PNP`
   - `CWIPLOTWAF`
   - `CWIPLOTWFH`
   - `MWIPLOTHIS`
   - `MWIPLOTRWK`
2. implement `GenealogyTraversalService`
3. add candidate ranking:
   - direct
   - history
   - inferred
4. use `OPER` for same-lot disambiguation
5. add traversal tests for split, combine, merge, rework, inferred branches, and repeated lots

Acceptance criteria:
- tree builds from root to earliest valid upstream point
- `21040` panel-to-assembly linkage is included where present
- traversal stops at first upstream `11010`
- repeated lot id logic does not create loops
- edges always carry evidence source metadata

## Phase 3: Enrichment and Timeline
Objective:
Make the tree explainable and useful for operations users.

Deliverables:
- operation name enrichment from `MWIPOPRDEF`
- quantity and loss enrichment
- panel/sub-panel, reel, and box enrichment
- grouped-by-node branch timeline
- warnings for inferred relationships and incomplete history

Core implementation tasks:
1. implement enrichment queries for:
   - `MWIPOPRDEF`
   - `MWIPLOTLOS`
   - `CWIPRLLHIS`
   - `CWIPLOTPAK`
2. implement grouped node timeline sections from `MWIPLOTHIS`
3. attach relationship and warning metadata to the response
4. add tests for loss visibility, adapt timeline entries, and grouped timeline structure

Acceptance criteria:
- nodes show required business fields
- current-stage loss is shown correctly
- grouped branch timeline renders with node sections
- inferred and incomplete-history warnings are explicit

## Phase 4: Export
Objective:
Provide corporate-friendly genealogy export without changing the read-only behavior.

Deliverables:
- CSV export endpoint
- edge-row flattener
- warning columns in export

Core implementation tasks:
1. implement `GenealogyExportService`
2. flatten the tree into one row per parent-child edge
3. emit CSV with deterministic column order
4. add tests around edge count and warning columns

Acceptance criteria:
- export returns CSV
- every rendered edge becomes one export row
- timeline is excluded from export

## Phase 5: MAUI Page and UX
Objective:
Deliver a strong operator-facing genealogy dashboard without moving business logic into the UI.

Deliverables:
- new page route
- custom expandable tree component
- detail panel
- warning presentation
- loading state for long-running calls
- export action

Suggested files:
- `Components/Pages/LotGenealogy.razor`
- `Components/Pages/LotGenealogy.razor.css`
- `Components/Genealogy/GenealogyTree.razor`
- `Components/Genealogy/GenealogyTreeNode.razor`
- `Components/Genealogy/GenealogyDetailPanel.razor`

Core implementation tasks:
1. add MAUI API client implementation
2. build search panel with type selector and textbox
3. build nested expandable tree
4. build node detail + grouped timeline panel
5. wire export trigger
6. add loading, empty, error, and partial-warning states

Acceptance criteria:
- page can search by all supported input types
- tree is expandable and selectable
- detail panel updates from selected node
- grouped timeline is readable
- long-running queries show loading feedback

## Phase 6: Hardening and Operational Readiness
Objective:
Reduce rollout risk before optimization work.

Deliverables:
- logging and timing around genealogy execution
- API validation improvements
- better failure messaging
- documentation updates

Core implementation tasks:
1. add structured logging for:
   - input resolution time
   - traversal time
   - enrichment time
   - export generation time
2. refine validation and warning codes
3. document known limitations and rollout checks
4. update system feature documentation after implementation is complete

Acceptance criteria:
- failures are diagnosable from logs
- warnings are understandable in API and UI
- implementation docs match the delivered behavior

## Work Breakdown by Layer

## `MES.Dashboard.Application`
- add contracts
- add API client abstraction
- keep DTOs explicit and version-safe

## `MES.SyncApi`
- add controller endpoints
- add genealogy orchestration services
- add Oracle read access for genealogy data
- add logging and tests

## `MauiApp1`
- add page
- add reusable tree/detail components
- keep page logic limited to state, selection, and API calls

## Test Strategy by Phase

### Early phases
- service unit tests
- controller contract tests
- request validation tests

### Mid phases
- traversal edge-case tests
- export tests
- warning behavior tests

### Final phases
- UI interaction tests where feasible
- manual verification checklist against representative lots

## Suggested Pull Request Slices
To keep review size manageable, implement in these PR-sized slices:

1. contracts + empty controller/service wiring
2. input resolution + tests
3. traversal engine + tests
4. enrichment + grouped timeline
5. export CSV
6. MAUI page shell + API client
7. tree/detail UX polish
8. logging, docs, and cleanup

## Open Follow-up Items
These are intentionally deferred until after baseline correctness:
- server-side caching strategy
- customer-specific `BOX_ID` resolution strategy table
- Excel-native export format
- lazy-loading large tree branches
- alternate timeline views
- additional search normalization

## Definition of Ready for Coding
Implementation can start when:
- DTO names and endpoint paths are approved
- server-side Oracle access approach for genealogy is chosen
- representative test lots are available for verification
- query ownership for MES tables is confirmed

## Definition of Done
The feature is ready for rollout when:
- the API is reusable and documented
- the MAUI page renders a correct upstream genealogy tree
- warnings explain incomplete or inferred relationships
- export works one row per edge
- tests cover core resolution and traversal behavior
- the feature remains read-only and architecture-aligned
