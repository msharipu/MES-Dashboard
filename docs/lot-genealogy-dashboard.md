# Lot Genealogy Dashboard

## 1. Feature Overview

### Feature Name
Lot Genealogy Dashboard

### Purpose
Provide upstream lot genealogy traceability from the selected input back to the earliest assembly-related origin in the MES flow.

Phase 1 scope is limited to upstream genealogy reconstruction only. The dashboard must allow the user to enter a `LOT_ID`, `WAFER_ID`, or `BOX_ID`, then trace the selected item backward through split, combine, merge, rework, adapt, quantity-loss, and operation-history events until one of the defined genealogy stop conditions is met.

### Primary Goal
Allow users to understand the full traceability chain of a lot from the current or downstream stage back to the first assembly operation.

### Supported genealogy behaviors in Phase 1
- Search by `LOT_ID`
- Search by `WAFER_ID`
- Search by `BOX_ID`
- Show upstream genealogy only
- Show split history
- Show combine / merge history
- Show quantity changes and stage loss history
- Show operation history timeline per node / branch
- Export results

### Explicitly Out of Scope for Phase 1
- Downstream genealogy as primary traversal mode
- Bidirectional genealogy graph exploration
- Genealogy editing or corrective actions from UI
- Manual data maintenance from the dashboard

---

## 2. Input Entry Points

### Supported search inputs

#### 2.1 LOT_ID
- User may enter a `LOT_ID` from any stage.
- System must resolve the lot and trace genealogy upstream.

#### 2.2 WAFER_ID
- User may enter a value stored in `CWIPLOTWAF.WAFER_ID`.
- In this MES implementation, `WAFER_ID` is also used to store:
  - `PANEL_ID`
  - `SUB_PANEL_ID`
- System must therefore treat `WAFER_ID` search as a generalized wafer / panel / sub-panel identifier lookup.

#### 2.3 BOX_ID
- User may enter a packaging box identifier.
- System must first resolve the corresponding lot from `CWIPLOTPAK`, then start genealogy traversal from the resolved `LOT_ID`.
- Exact box lookup column selection must follow implementation rules defined in backend logic. The current business description confirms that `BOX_ID` is resolved from `CWIPLOTPAK`.

---

## 3. Phase 1 Traversal Direction

### Traversal mode
Phase 1 is **upstream primary only**.

### Required behavior
Given an input (`LOT_ID`, `WAFER_ID`, or `BOX_ID`), the system must:
1. Resolve the starting lot.
2. Build genealogy backward toward earlier production stages.
3. Include all encountered split, combine, merge, rework, adapt, quantity, and loss events relevant to upstream traceability.
4. Stop traversal when the first upstream assembly boundary is found or when no earlier parent relationship exists.

### Stop conditions
Traversal must stop at the first condition met:
- first lot found at operation `11010`
- first lot whose stage is assembly-related
- no more parent relationships exist
- whichever comes first

---

## 4. Process Context

### Current business process context
The broader manufacturing understanding provided for genealogy is:

Assembly Lot (Die Prep) → Panel Lot (RDL) → Sub Panel Lot → Test Lot → Package Lot

### Phase 1 note
Even though the overall business flow extends beyond assembly, Phase 1 only reconstructs genealogy from the selected downstream/current item back to the earliest assembly point.

---

## 5. MES Stage Definitions

These are the stage names currently used in the MES system and must be treated as system-defined values:

- `STAGE1-BE`
- `STAGE1-QA`
- `STAGE1-RDL`
- `STAGE2-DPP`
- `STAGE2-RDL`
- `STAGE2-SD`
- `STAGE3-PACK`
- `STAGE3-RCN`
- `STAGE3-RDL`
- `STAGE4-RCN`
- `STAGE4-RDL`
- `STAGE5-RDL`

The dashboard must preserve these raw stage values and not rename them unless a future enhancement defines a presentation mapping layer.

---

## 6. Functional Requirements

### 6.1 Search
The dashboard must allow the user to search by:
- `LOT_ID`
- `WAFER_ID`
- `BOX_ID`

### 6.2 Genealogy Tree Display
The dashboard must render genealogy in **tree view**.

### 6.3 Upstream Resolution
The system must identify parent relationships using MES genealogy and history tables until the stop condition is reached.

### 6.4 Relationship Event Visibility
The tree must represent, where applicable:
- split relationships
- combine relationships
- merge relationships
- rework branches
- adapt history context
- quantity / loss events
- inferred relationships when history is incomplete

### 6.5 Operation Timeline
For each node or for the selected branch, the system must provide operation history timeline details using historical transaction data.

### 6.6 Export
The page must support export of the genealogy result set.

### 6.7 Incomplete Data Handling
If history is missing, the UI must still show partial genealogy where possible and display:
- `relationship inferred from current tables`

---

## 7. Tree Node Data Contract

Each genealogy node must contain the following fields.

### Required node fields
- `LOT_ID`
- `LOT_TYPE`
  - display raw value from `MWIPLOTSTS.LOT_TYPE`
- `PRODUCT`
- `QTY`
- `START_QTY`
  - sourced from `MWIPLOTSTS.START_QTY_2`
- `LOSS_QTY`
  - node loss must represent current-stage loss only
- `OPER_ID`
- `OPER_NAME`
  - display value from `MWIPOPRDEF.OPER_DESC`
- `PANEL_ID / SUB_PANEL_ID`
- `REEL_ID`
  - retrieved from `CWIPRLLHIS`
- `BOX_ID`

### Quantity interpretation notes
- `assembly lot`: `QTY_1 = WAFER`, `QTY_2 = DIE`
- `panel lot`: `QTY_1 = PANEL`, `QTY_2 = DIE`
- `sub panel lot`: `QTY_1 = SUB_PANEL`, `QTY_2 = DIE`
- `after TNR`: `QTY_1 = TR (Tray or Reel)`, `QTY_2 = DIE`

### Quantity display rules
The dashboard must show both:
- original quantity
- current quantity

The dashboard must show loss only for stages where loss was taken.

---

## 8. Database Source of Truth

### Core lot tables
- `MWIPLOTSTS` → current lot status
- `MWIPLOTHIS` → lot transaction history
- `MWIPLOTSPL` → split parent-child relationship
- `MWIPLOTCMB` → combine / merge relationship
- `MWIPLOTLOS` → lot loss / scrap history
- `MWIPOPRDEF` → operation master / operation name
- `MWIPFLWOPR` → route / flow operation definition
- `MWIPLOTRWK` → lot rework record
- `MWIPRWKDEF` → rework configuration definition

### Mapping / wafer tables
- `SB_WIP_LOT_PNP` → wafer-to-panel / die-to-panel mapping
- `CWIPLOTWAF` → current panel/sub-panel under `WAFER_ID`
- `CWIPLOTWFH` → history for `CWIPLOTWAF`

### Packing / reel tables
- `CWIPLOTPAK` → packaging box / pack records
- `CWIPRLLHIS` → reel history
- `CWIPLOSHIS` → reel loss history

---

## 9. Key Table Usage Rules

This section defines how the backend should interpret each table for genealogy purposes.

### 9.1 MWIPLOTSTS
Purpose:
- current lot master for the starting point and current-node snapshot
- source of current operation, current quantity, lot type, and last transaction metadata

Important fields:
- `LOT_ID`
- `MAT_ID`
- `FLOW`
- `FLOW_SEQ_NUM`
- `OPER`
- `QTY_1`, `QTY_2`, `QTY_3`
- `START_QTY_1`, `START_QTY_2`, `START_QTY_3`
- `LOT_TYPE`
- `LAST_TRAN_CODE`
- `LAST_TRAN_TIME`
- `GOOD_QTY`
- `RWK_FLAG`
- `RWK_CODE`
- `RWK_COUNT`
- `FROM_TO_FLAG`
- `FROM_TO_LOT_ID`

### 9.2 MWIPLOTHIS
Purpose:
- authoritative lot transaction history
- operation timeline source
- adapt / move / release / hold / ship / create / rework / split / combine event history

Important fields:
- `LOT_ID`
- `HIST_SEQ`
- `TRAN_TIME`
- `TRAN_CODE`
- `OPER`
- `QTY_1`, `QTY_2`, `QTY_3`
- `FROM_TO_LOT_ID`
- `FROM_TO_OPER`
- `FROM_TO_HIST_SEQ`
- `TRAN_COMMENT`
- `RWK_FLAG`
- `RWK_CODE`

### 9.3 MWIPLOTSPL
Purpose:
- upstream split genealogy link resolution

Interpretation:
- `LOT_ID` and `FROM_TO_LOT_ID` must be interpreted as the genealogy pair for split reconstruction according to transaction direction rules in service logic.

Important fields:
- `LOT_ID`
- `HIST_SEQ`
- `TRAN_TIME`
- `OPER`
- `FROM_TO_FLAG`
- `FROM_TO_LOT_ID`
- `FROM_TO_QTY_1`, `FROM_TO_QTY_2`, `FROM_TO_QTY_3`
- `FROM_TO_HIST_SEQ`

### 9.4 MWIPLOTCMB
Purpose:
- combine and merge genealogy link resolution

Business rule:
- `MERGE` and `COMBINE` transactions both use `MWIPLOTCMB`

Important fields:
- `LOT_ID`
- `HIST_SEQ`
- `TRAN_TIME`
- `OPER`
- `FROM_TO_FLAG`
- `FROM_TO_LOT_ID`
- `FROM_TO_QTY_1`, `FROM_TO_QTY_2`, `FROM_TO_QTY_3`
- `FROM_TO_HIST_SEQ`

### 9.5 MWIPLOTLOS
Purpose:
- current-stage lot loss data

Important fields:
- `LOT_ID`
- `HIST_SEQ`
- `TRAN_TIME`
- `OPER`
- `OLD_QTY`
- `NEW_QTY`
- `TOTAL_LOSS_QTY`
- `LOSS_QTY_1` to `LOSS_QTY_10`
- `CAUSE_FLOW`
- `CAUSE_OPER`

### 9.6 MWIPOPRDEF
Purpose:
- operation name lookup

Display rule:
- `OPER_NAME = MWIPOPRDEF.OPER_DESC`

### 9.7 SB_WIP_LOT_PNP
Purpose:
- assembly / wafer to panel relationship mapping

Important fields:
- `SB_P_LOTID`
- `PANEL_ID`
- `SB_WAFER_LOTID`
- `WAFER_ID`
- `CONSUME_WAFER_QTY`

### 9.8 CWIPLOTWAF
Purpose:
- current wafer/panel/sub-panel mapping under `WAFER_ID`
- cross-reference source when the search input is panel id or sub-panel id stored as `WAFER_ID`

Important fields:
- `LOT_ID`
- `WAFER_ID`
- `QTY_2`
- `LAST_TRAN_CODE`
- `LAST_TRAN_TIME`
- `FROM_TO_WAFER_1` to `FROM_TO_WAFER_20`
- `FROM_TO_WAFER_1_LOT` to `FROM_TO_WAFER_20_LOT`

### 9.9 CWIPLOTWFH
Purpose:
- historical wafer/panel/sub-panel lineage context
- supplementary history when current mapping is not enough

Important fields:
- `LOT_ID`
- `WAFER_ID`
- `HIST_SEQ`
- `WAF_HIST_SEQ`
- `TRAN_CODE`
- `TRAN_TIME`
- `LOSS_QTY`
- `FROM_TO_WAFER_1` to `FROM_TO_WAFER_20`
- `FROM_TO_WAFER_1_LOT` to `FROM_TO_WAFER_20_LOT`

### 9.10 CWIPLOTPAK
Purpose:
- packing record lookup
- box-based lot resolution
- box information display in genealogy nodes

Important fields:
- `LOT_ID`
- `SNR_NO`
- `MBB_NO`
- `IN_BOX_NO`
- `OUT_BOX_NO`
- `PACK_NO`
- `LOT_QTY`
- `TRAN_TIME`

### 9.11 CWIPRLLHIS
Purpose:
- reel id resolution for node display

Important fields:
- `LOT_ID`
- `REEL_ID`
- `PANEL_ID`
- `REEL_QTY`
- `CREATE_DATE`

### 9.12 CWIPLOSHIS
Purpose:
- reel-level loss information

Important fields:
- `LOT_ID`
- `REEL_ID`
- `PANEL_ID`
- `QTY`
- `LOSS`
- `LOSS_DESCRIPTION`

### 9.13 MWIPFLWOPR
Purpose:
- route understanding and operation sequencing
- optional support for determining upstream logical order and assembly boundary

### 9.14 MWIPLOTRWK
Purpose:
- rework branch detection
- rework metadata for genealogy branch labeling

### 9.15 MWIPRWKDEF
Purpose:
- rework configuration lookup
- enrich rework branch interpretation

---

## 10. Transaction Codes and Event Semantics

### MWIPLOTHIS.TRAN_CODE known values
Available transaction codes provided by business:
- `START`
- `MERGE`
- `WAFER_SCRAP`
- `UNRESERVE`
- `CREATE`
- `REWORK`
- `ADAPT`
- `Split`
- `END`
- `RESERVE`
- `TERMINATE`
- `SHIP_BACK`
- `CV`
- `RELEASE`
- `REGENERATE`
- `SHIP`
- `COMBINE`
- `HOLD`
- `LOSS`
- `MOVE`
- `SPLIT`
- `ABORT_START`
- `SKIP`

### Event handling requirements
- `MERGE` and `COMBINE` must be treated as combine-type upstream genealogy events.
- `SPLIT` must be treated as a split genealogy event.
- `ADAPT` has no dedicated relationship table and must be interpreted from lot history changes only.
- `REWORK` must be surfaced as a genealogy branch condition.
- `LOSS` must contribute to current-stage node loss display.

---

## 11. Operation Mapping

The following operations are business-critical for genealogy interpretation.

- `11010` = `WAFER_IN`
  - wafer lot creation in system

- `21010` = `Carrier Cleaning`
  - panel lot creation in system

- `21040` = `PNP`
  - panel lot quantity injection

- `3Z980` = `AOI F`
  - inspection operation involving loss

- `41010` = `DPL`
  - lasermark and cut process
  - involves split and combine

- `41115` = `QAM BA`
  - QA gating
  - involves split and combine

- `54010` = `Sub-panel Probe`
  - test operation
  - involves split and loss

- `41170` = `TNR`
  - pre-packing operation
  - involves split, combine, and loss

- `61020` = `Packing and label`
  - packing operation

---

## 12. Relationship Rules by Stage

### STAGE1-BE
Panel lot to sub-panel splitting is linked by:
- `MWIPLOTSPL`
- `MWIPLOTCMB`
- `CWIPLOTWAF`
- `CWIPLOTWFH`

This stage also includes reeling sub-panel lot into reel, linked by:
- `MWIPLOTSPL`
- `MWIPLOTCMB`
- `MWIPLOTLOS`
- `CWIPRLLHIS`
- `CWIPLOSHIS`
- `CWIPLOTPAK`

### STAGE1-QA
Linked by lot history:
- `MWIPLOTHIS`

### STAGE1-RDL
Panel lot linked by:
- `MWIPLOTHIS`

### STAGE2-DPP
Panel lot linked by:
- `MWIPLOTHIS`

### STAGE2-RDL
Panel lot linked by:
- `MWIPLOTHIS`

### STAGE2-SD
Panel lot linked by:
- `MWIPLOTHIS`

### STAGE3-PACK
Sub-panel packed lot linked by:
- `CWIPLOTPAK`

### STAGE3-RCN
Panel lot linked by:
- `SB_WIP_LOT_PNP`

### STAGE3-RDL
Panel lot linked by:
- `MWIPLOTHIS`

### STAGE4-RCN
Panel lot linked by:
- `MWIPLOTHIS`

### STAGE4-RDL
Panel lot linked by:
- `MWIPLOTHIS`

### STAGE5-RDL
Panel lot linked by:
- `MWIPLOTHIS`

---

## 13. Business Rules

### General lot creation and quantity rules
- one assembly lot can create many panel lots
- one assembly lot can contain maximum 25 wafer ids
- assembly lot `QTY_1` is wafer and `QTY_2` is die
- one panel lot can split into maximum 3 sub-panel lots
- panel lot `QTY_1` is panel and `QTY_2` is die
- one sub-panel lot may contain up to 12 sub-panel ids
- sub-panel lot `QTY_1` is sub-panel and `QTY_2` is die
- after `TNR`, lot `QTY_1` is `TR` (Tray or Reel) and `QTY_2` is die

### History behavior
- `MWIPLOTSTS` is current lot status
- every transaction is recorded in `MWIPLOTHIS`
- current last transaction is stored in `MWIPLOTSTS.LAST_TRAN_CODE`
- `MWIPLOTHIS.TRAN_CODE` shows the sequence of transaction history prior to the current lot state

### Combine / merge / adapt / rework behavior
- merge can happen at any stage
- merge and combine both use `MWIPLOTCMB`
- rework can create genealogy branches
- adapt can happen at any stage
- there is no dedicated table for adapt
- adapt must be inferred from lot history showing changed lot information / columns

---

## 14. Abnormal and Edge Cases

The dashboard must support and correctly visualize the following abnormal or complex cases:

- split more than once
- combine after split
- rework lots
- merged test lots
- partial shipment
- lot id reuse
- missing history records

### Missing history behavior
When history records are unavailable but a relationship can still be inferred from current or auxiliary tables, the UI must display:
- `relationship inferred from current tables`

### Branch continuity rule
If one branch is incomplete, the system must continue rendering other valid branches.

---

## 15. Genealogy Traversal Algorithm

### 15.1 High-level algorithm
1. Resolve input to starting `LOT_ID`.
2. Load current lot snapshot from `MWIPLOTSTS`.
3. Resolve node metadata.
4. Identify upstream relationship candidates from relationship tables and history tables.
5. Select valid parent links according to stage rules, transaction codes, and operation sequence.
6. Recursively continue traversal upstream.
7. Stop when a stop condition is met.
8. Build tree structure.
9. Enrich nodes with quantity, operation, wafer/panel/sub-panel, reel, box, and loss data.
10. Return tree plus optional timeline payload.

### 15.2 Input resolution rules

#### Input type: LOT_ID
- Directly resolve from `MWIPLOTSTS`
- If not found in current table, fallback to `MWIPLOTHIS`

#### Input type: WAFER_ID
- Resolve from `CWIPLOTWAF.WAFER_ID`
- Treat `WAFER_ID` input as possible panel id or sub-panel id
- If needed, fallback to `CWIPLOTWFH`

#### Input type: BOX_ID
- Resolve lot from `CWIPLOTPAK`
- Use resolved `LOT_ID` as genealogy start point

### 15.3 Parent resolution priority
The backend should attempt upstream resolution in the following conceptual order, subject to actual stage and transaction context:
1. `MWIPLOTSPL`
2. `MWIPLOTCMB`
3. `SB_WIP_LOT_PNP`
4. `CWIPLOTWAF`
5. `CWIPLOTWFH`
6. `MWIPLOTHIS`
7. `MWIPLOTRWK`
8. `MWIPFLWOPR` for route-order support

### 15.4 Rework handling
If a lot is reworked:
- mark the node as rework-related
- include rework branch information
- use `MWIPLOTRWK` and `MWIPRWKDEF` to enrich interpretation
- continue upstream traversal according to rework genealogy evidence

### 15.5 Adapt handling
If `ADAPT` is encountered:
- do not create a synthetic parent-child relationship unless actual upstream linkage exists
- record the event in the timeline and node metadata
- treat it as a lot-state mutation event from history

### 15.6 Loss handling
For each node:
- load current-stage loss only
- use `MWIPLOTLOS` for lot loss
- use `CWIPLOSHIS` when reel-level loss context is relevant

### 15.7 Relationship confidence annotation
Each branch or node relationship should be labeled as one of:
- direct relationship from genealogy table
- history-derived relationship
- inferred relationship from current tables

---

## 16. Tree Rendering Rules

### 16.1 Tree structure
The UI must render a hierarchical upstream tree from selected node to earliest available parent.

### 16.2 Node labels
Each node must visibly display:
- `LOT_ID`
- `LOT_TYPE`
- `PRODUCT`
- `QTY`
- `START_QTY`
- `LOSS_QTY`
- `OPER_ID`
- `OPER_NAME`
- `PANEL_ID / SUB_PANEL_ID`
- `REEL_ID`
- `BOX_ID`

### 16.3 Branch labels
Where applicable, tree edges or branch metadata should indicate:
- split
- combine
- merge
- rework
- inferred relationship

### 16.4 Timeline visibility
The UI may show operation timeline as:
- branch-level detail panel, or
- selected-node history panel

### 16.5 Export output
Export should preserve hierarchy as much as possible or provide flattened lineage rows with parent-child relationship metadata.

---

## 17. API Specification

Backend API must be newly created for this page and aligned with existing API rules defined in `@AGENT.md`.

### 17.1 API Purpose
Provide genealogy retrieval and enrichment services for the Lot Genealogy Dashboard.

### 17.2 Suggested endpoint responsibilities

#### Search / resolve endpoint
Purpose:
- resolve search input into genealogy start context

Suggested responsibility:
- detect search type (`LOT_ID`, `WAFER_ID`, `BOX_ID`)
- resolve normalized start lot

#### Genealogy tree endpoint
Purpose:
- return complete upstream genealogy tree

Suggested responsibility:
- build full tree payload
- include node metadata
- include relationship metadata
- include warnings / inferred-relationship flags

#### Timeline endpoint
Purpose:
- return operation history timeline for a selected node or full branch

#### Export endpoint
Purpose:
- export genealogy result

### 17.3 Suggested request model
```json
{
  "searchType": "LOT_ID | WAFER_ID | BOX_ID",
  "searchValue": "string",
  "includeTimeline": true,
  "includeLoss": true,
  "includeRework": true,
  "maxDepth": null
}
```

### 17.4 Suggested response model
```json
{
  "searchType": "LOT_ID",
  "searchValue": "example",
  "resolvedLotId": "example",
  "warnings": [],
  "tree": {
    "nodeId": "string",
    "lotId": "string",
    "lotType": "string",
    "product": "string",
    "qty": {
      "qty1": 0,
      "qty2": 0,
      "qty3": 0,
      "startQty2": 0,
      "lossQty": 0
    },
    "operId": "string",
    "operName": "string",
    "panelOrSubPanelId": "string",
    "reelId": "string",
    "boxId": "string",
    "relationshipType": "DIRECT | HISTORY | INFERRED",
    "eventType": "ROOT | SPLIT | COMBINE | MERGE | REWORK | ADAPT | PACK",
    "children": []
  },
  "timeline": []
}
```

### 17.5 API implementation rules
- follow backend conventions from `@AGENT.md`
- use service layer access pattern
- keep dashboard read-only
- do not allow write/update behavior
- support long-running query handling due to target query time near 1 minute

---

## 18. Backend Service Design

### Service responsibilities

#### 18.1 InputResolutionService
- normalize search type
- resolve `LOT_ID` from direct or indirect input

#### 18.2 GenealogyQueryService
- query current tables
- query history tables
- query relationship tables
- combine results into traversal candidates

#### 18.3 GenealogyTraversalService
- perform recursive upstream traversal
- prevent infinite loops
- handle repeated lot ids and reused lot ids carefully
- annotate branch confidence

#### 18.4 GenealogyEnrichmentService
- load operation descriptions
- load panel/sub-panel ids
- load reel ids
- load box ids
- load loss and rework information

#### 18.5 GenealogyExportService
- convert result tree into export payload

### Technical constraints
- database access must go through service layer
- API should support caching to reduce repeated load time

---

## 19. UI / Blazor Hybrid Design

### Page purpose
A read-only visualization page for genealogy tracing.

### Suggested page layout

#### Search panel
- input type selector: `LOT_ID`, `WAFER_ID`, `BOX_ID`
- search value textbox
- search button
- export button

#### Result summary panel
- resolved input
- root lot id
- warning badges
- incomplete history flag if applicable

#### Genealogy tree panel
- tree view
- expandable/collapsible nodes
- relationship badges

#### Detail panel
When a node is selected, show:
- node fields
- quantity details
- loss details
- rework / adapt notes
- timeline entries

### Loading behavior
Because expected query time target is around 1 minute, the UI must show a loading screen / loading indicator for long-running genealogy retrieval.

---

## 20. Performance and Caching Requirements

### Expected usage
- concurrent users: 5

### Depth and branching
- average genealogy depth: maximum based on available data
- max child nodes from one parent: show all child lots until the end of each branch
- example: if one parent lot continues splitting until 12 sub-panel lots, all must be shown

### Query time target
- target around 1 minute
- if longer, loading screen is required

### Caching
- cache is required to decrease loading time
- cache must be used for repeated genealogy retrieval where possible
- cache invalidation policy should consider recent transaction freshness requirements

---

## 21. Error Handling and Warning Rules

The API and UI should surface these warnings where relevant:
- lot not found
- wafer/panel/sub-panel id not found
- box id not found
- genealogy incomplete due to missing history
- relationship inferred from current tables
- rework branch detected
- repeated lot id detected
- possible lot id reuse detected

The system must prefer partial response over total failure whenever a valid partial genealogy can still be built.

---

## 22. Implementation Notes for Codex

### Primary implementation objective
Build a read-only genealogy feature that is safe, traceable, and explainable.

### Important constraints
- do not invent genealogy links that are not supported by data
- if history is missing, mark branch as inferred instead of silently guessing
- preserve raw MES values such as `LOT_TYPE`, stage names, and operation ids
- use `MWIPOPRDEF.OPER_DESC` for operation display name
- use `MWIPLOTSTS.START_QTY_2` for node `START_QTY`
- use current-stage loss only for `LOSS_QTY`
- resolve `REEL_ID` from `CWIPRLLHIS`
- `MERGE` and `COMBINE` both map to `MWIPLOTCMB`
- `ADAPT` is history-only and has no dedicated relationship table
- stop traversal at earliest assembly boundary or when no more parents exist

### Recommended traversal safeguards
- maintain visited-node / visited-edge tracking
- detect cyclic or repeated genealogy paths
- keep history ordering by `TRAN_TIME`, then `HIST_SEQ`
- prefer direct genealogy tables over inferred history-only relationships when both are available
- preserve branch evidence source in result model

### Recommended response philosophy
- return complete tree when possible
- return partial tree with warnings when not possible
- always expose why a relationship exists: direct, history-derived, or inferred

---

## 23. Future Enhancements (Not Phase 1)

Potential future enhancements:
- downstream genealogy mode
- bidirectional tree mode
- graph/network visualization
- genealogy diff between lots
- operation-stage filters
- genealogy snapshot printing
- stronger box / reel / pack search normalization
- explicit adapt-diff viewer
- stage-based color coding
- lazy-load tree branches for performance

---

## 24. Acceptance Criteria

The feature is considered complete for Phase 1 when:

1. user can search by `LOT_ID`, `WAFER_ID`, or `BOX_ID`
2. system can resolve starting lot correctly
3. genealogy tree renders upstream traceability
4. split / combine / merge events are represented
5. rework branches are shown when present
6. adapt history is visible in timeline context
7. quantities and current-stage loss are shown per node
8. operation name is shown using `MWIPOPRDEF.OPER_DESC`
9. reel id and box id are included when available
10. missing-history relationships are explicitly marked as inferred
11. traversal stops correctly at assembly boundary / `11010` / no-parent condition
12. export is supported
13. feature remains read-only
14. implementation follows service-layer architecture and `@AGENT.md` backend conventions

