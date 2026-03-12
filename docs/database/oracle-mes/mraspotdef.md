# MRASPOTDEF.md

## Table Overview

- **Schema:** `MESMGR`
- **Table:** `MRASPOTDEF`
- **Business Name:** Resource Port Definition
- **Primary Key:** (`FACTORY`, `RES_ID`, `SUBRES_ID`, `PORT_ID`)
- **Main Purpose:** Defines equipment ports for a resource and stores selected operational port-state fields used by MES and automation-facing logic.

## Intended Usage

`MRASPOTDEF` is primarily a **port definition table**.

When a new port is created for a resource, a row is inserted into this table. In this environment, the table behaves closest to a **static configuration table**, but some columns also carry runtime or near-runtime operational values such as reservation, association, port transfer state, lot, and carrier tracking.

This means Codex or any engineer should treat this table as:

- **authoritative for port master setup**
- **partially stateful for current port condition**
- **not a pure historical table**
- **not a transaction log**

## Functional Role in MES

This table represents the port-level definition for a machine or resource. A resource can have multiple ports such as `P1`, `P2`, `P3`.

Typical examples:

- `RES_ID = DAWBONDER01`, `PORT_ID = P1`
- `RES_ID = OVEN02`, `PORT_ID = P2`

In this MES environment:

- `RES_ID` = equipment / main resource
- `SUBRES_ID` = sub equipment ID, but **currently not used in practice**
- `PORT_ID` = actual physical or logical port identifier under the resource

## Important Semantic Notes

### 1. `SUBRES_ID` is part of the PK but not currently used
Although `SUBRES_ID` exists as part of the primary key and represents a child resource under `RES_ID`, the current environment does **not actively use it**.

Practical guidance:

- expect it to be populated with blank/default-style values in many cases
- do not build business logic that assumes sub-resource segmentation is active
- preserve it in joins and updates because it is part of the primary key

### 2. Table is definition-first, not history-first
Do not use `MRASPOTDEF` to reconstruct historical port events. It contains current or latest-known port-related values, not a time-series event history.

### 3. Runtime fields exist inside a definition table
Even though this is a definition table, fields like below are operational:

- `TRS_STATE`
- `ASC_STATE`
- `ASC_OBJ_ID`
- `RSV_STATE`
- `RSV_OBJ_ID`
- `LOT_ID`
- `CRR_ID`

These fields may change as reservation, docking, loading, or unloading progresses.

---

## Table DDL Summary

```sql
CREATE TABLE MESMGR.MRASPOTDEF (
    FACTORY         VARCHAR2(10)   NOT NULL,
    RES_ID          VARCHAR2(20)   NOT NULL,
    SUBRES_ID       VARCHAR2(20)   NOT NULL,
    PORT_ID         VARCHAR2(10)   NOT NULL,
    PORT_SEQ        NUMBER(6,0)    NOT NULL,
    PORT_DESC       VARCHAR2(200)  NOT NULL,
    TRS_STATE       VARCHAR2(10)   NOT NULL,
    ASC_STATE       CHAR(1)        NOT NULL,
    ASC_OBJ_ID      VARCHAR2(30)   NOT NULL,
    ACC_STATE       CHAR(1)        NOT NULL,
    RSV_STATE       CHAR(1)        NOT NULL,
    RSV_OBJ_ID      VARCHAR2(30)   NOT NULL,
    LOT_ID          VARCHAR2(25)   NOT NULL,
    CRR_ID          VARCHAR2(20)   NOT NULL,
    BCR_STATUS_FLAG CHAR(1)        NOT NULL,
    PORT_TYPE       CHAR(1)        NOT NULL,
    PORT_BATCH_FLAG CHAR(1)        NOT NULL,
    ADD_PORT_TYPE   CHAR(1)        NOT NULL,
    PORT_LEVEL      CHAR(1)        NOT NULL,
    PORT_CMF_1      VARCHAR2(30)   NOT NULL,
    PORT_CMF_2      VARCHAR2(30)   NOT NULL,
    PORT_CMF_3      VARCHAR2(30)   NOT NULL,
    PORT_CMF_4      VARCHAR2(30)   NOT NULL,
    PORT_CMF_5      VARCHAR2(30)   NOT NULL,
    PORT_CMF_6      VARCHAR2(30)   NOT NULL,
    PORT_CMF_7      VARCHAR2(30)   NOT NULL,
    PORT_CMF_8      VARCHAR2(30)   NOT NULL,
    PORT_CMF_9      VARCHAR2(30)   NOT NULL,
    PORT_CMF_10     VARCHAR2(30)   NOT NULL,
    PORT_CMF_11     VARCHAR2(30)   NOT NULL,
    PORT_CMF_12     VARCHAR2(30)   NOT NULL,
    PORT_CMF_13     VARCHAR2(30)   NOT NULL,
    PORT_CMF_14     VARCHAR2(30)   NOT NULL,
    PORT_CMF_15     VARCHAR2(30)   NOT NULL,
    PORT_CMF_16     VARCHAR2(30)   NOT NULL,
    PORT_CMF_17     VARCHAR2(30)   NOT NULL,
    PORT_CMF_18     VARCHAR2(30)   NOT NULL,
    PORT_CMF_19     VARCHAR2(30)   NOT NULL,
    PORT_CMF_20     VARCHAR2(30)   NOT NULL,
    LAST_HIST_SEQ   NUMBER(10,0)   NOT NULL,
    CREATE_USER_ID  VARCHAR2(20)   NOT NULL,
    CREATE_TIME     VARCHAR2(14)   NOT NULL,
    UPDATE_USER_ID  VARCHAR2(20)   NOT NULL,
    UPDATE_TIME     VARCHAR2(14)   NOT NULL
);
```

---

## Primary Key

```sql
(FACTORY, RES_ID, SUBRES_ID, PORT_ID)
```

### Primary Key Meaning

A port is uniquely identified by:

- factory
- resource
- sub-resource
- port ID

Even though `SUBRES_ID` is currently not used functionally, it must still be treated as part of the unique identifier.

---

## Access / Grants

The DDL shows read access granted to:

- `B2B_ADMIN`
- `MESMGR_RO`

This suggests the table is expected to be queried by downstream systems and read-only consumers.

---

## Column Dictionary

## Identity and Structure

### `FACTORY`
- **Type:** `VARCHAR2(10)`
- **Meaning:** Factory identifier
- **Usage:** Partitioning/business scope column; always include in filters and joins where possible

### `RES_ID`
- **Type:** `VARCHAR2(20)`
- **Meaning:** Equipment ID / main resource ID
- **Usage:** Main parent resource for the port

### `SUBRES_ID`
- **Type:** `VARCHAR2(20)`
- **Meaning:** Sub equipment ID
- **Environment note:** Currently not used in practice
- **Usage guidance:** Preserve in PK joins, but do not assume meaningful business segmentation today

### `PORT_ID`
- **Type:** `VARCHAR2(10)`
- **Meaning:** Port ID such as `P1`, `P2`, `P3`
- **Usage:** Identifies the port available under the resource

### `PORT_SEQ`
- **Type:** `NUMBER(6,0)`
- **Meaning:** Display sequence on UI
- **Usage:** Sort order for operator screen or dashboard display

### `PORT_DESC`
- **Type:** `VARCHAR2(200)`
- **Meaning:** Port description
- **Usage:** Human-readable label

---

## Port Transfer / Automation State

### `TRS_STATE`
- **Type:** `VARCHAR2(10)`
- **Meaning:** Port transfer status
- **Source semantics:** Represents **automation/equipment-facing transfer state**
- **Known values:**
  - `LDRQ` = Load Request
  - `LDCM` = Load Complete
  - `UDRQ` = Unload Request
  - `UDCM` = Unload Complete
  - `RTL` = Ready To Load
  - `RTU` = Ready To Unload
  - `DOWN` = Down
  - `TB` = Transfer Blocked

### Guidance for AI / developers
Treat `TRS_STATE` as the main indicator of current port transfer readiness or execution stage. This is closer to automation state than to a pure MES user state.

---

## Association / Access / Reservation

### `ASC_STATE`
- **Type:** `CHAR(1)`
- **Meaning:** Association status of port and object
- **Known values:**
  - `A` = associated
  - `N` or blank-like value = not associated
- **Environment behavior:** After the lot has docked and port status becomes `LDCM`, this field becomes `A`

### `ASC_OBJ_ID`
- **Type:** `VARCHAR2(30)`
- **Meaning:** Associated object ID
- **Environment behavior:** Stores the **lot ID** after dock/association completes
- **Important note:** Despite original comment text suggesting carrier is generally stored, in this environment the associated object is the **lot ID**

### `ACC_STATE`
- **Type:** `CHAR(1)`
- **Meaning:** Port access mode
- **Known values:**
  - `A` = automatic mode
  - `M` = manual mode
- **Usage:** Indicates whether automation or MES/manual handling controls the port state

### `RSV_STATE`
- **Type:** `CHAR(1)`
- **Meaning:** Reservation state
- **Known values:**
  - `R` = reserved
  - `N` or blank-like value = not reserved
- **Environment behavior:** When user reserves a lot to a port, this becomes `R`

### `RSV_OBJ_ID`
- **Type:** `VARCHAR2(30)`
- **Meaning:** Reservation object ID
- **Environment behavior:** Stores the **lot ID** when reservation is created
- **Important note:** In this environment, reservation starts with a lot reservation, not necessarily a carrier reservation

---

## Lot / Carrier Tracking

### `LOT_ID`
- **Type:** `VARCHAR2(25)`
- **Meaning:** Lot ID
- **Environment usage:** Temporary MES tracking value, not pure source-of-truth history
- **Interpretation:** Represents currently relevant lot at the port

### `CRR_ID`
- **Type:** `VARCHAR2(20)`
- **Meaning:** Carrier ID
- **Environment usage:** Temporary MES tracking value

### `BCR_STATUS_FLAG`
- **Type:** `CHAR(1)`
- **Meaning:** Barcode status
- **Known values:**
  - `U` = Up
  - `D` = Down

---

## Port Capability / Classification

### `PORT_TYPE`
- **Type:** `CHAR(1)`
- **Meaning:** Port type
- **Known values:**
  - `L` = Load
  - `U` = Unload
  - `B` = Both

### `PORT_BATCH_FLAG`
- **Type:** `CHAR(1)`
- **Meaning:** Batch load port flag
- **Known values:** `Y` or blank/space

### `ADD_PORT_TYPE`
- **Type:** `CHAR(1)`
- **Meaning:** Reserved field
- **Usage guidance:** Do not assign business meaning unless your local MES customization explicitly defines one

### `PORT_LEVEL`
- **Type:** `CHAR(1)`
- **Meaning:** Port priority
- **Usage guidance:** Usually safe to treat as priority/ranking indicator, but confirm exact local meaning before using for dispatch logic

---

## Custom / CMF Fields

These are MES-customizable fields. Their meaning is environment-specific and may be referenced by service logic in MES server code.

### `PORT_CMF_1` — `MCS_PROC_TYPE`
- **Configured meaning:** MCS process type / carrier family
- **Known values:**
  - `B` = FOSB
  - `C` = CASSETTE
  - `F` = FOUP

### `PORT_CMF_2` — `SHELF_YN`
- **Configured meaning:** Shelf flag
- **Known values:**
  - `Y`
  - `N`

### `PORT_CMF_3`
- **Configured meaning:** Not documented for current environment

### `PORT_CMF_4`
- **Configured meaning:** Not documented for current environment

### `PORT_CMF_5` — `RSV_OBJ_ID_2`
- **Configured meaning:** Secondary reservation object / second lot ID
- **Current usage:** currently not used

### `PORT_CMF_6` — `USE_CRR_TYPE`
- **Configured meaning:** Allowed carrier type at this port
- **Example:** `METALCST_600`
- **Usage:** Restricts which carrier type may use the port

### `PORT_CMF_7` — `RSV_PAIR_PORT`
- **Configured meaning:** Reserved paired port
- **Example:** `P1` loader paired with `P2` unloader

### `PORT_CMF_8` — `RSV_PAIR_OBJ`
- **Configured meaning:** Reserved pairing object
- **Environment usage:** Stores carrier ID used for the reservation pair

### `PORT_CMF_9` — `ASC_PAIR_PORT`
- **Configured meaning:** Associated paired port
- **Environment usage:** After docking, value is updated from `PORT_CMF_7`

### `PORT_CMF_10` — `ASC_PAIR_OBJ`
- **Configured meaning:** Associated pairing object
- **Environment usage:** After docking, value is updated from `PORT_CMF_8`

### `PORT_CMF_11` to `PORT_CMF_20`
- **Configured meaning:** Not documented in current environment
- **Usage guidance:** Treat as reserved/custom extension fields until local logic defines them

---

## Audit / Metadata

### `LAST_HIST_SEQ`
- **Type:** `NUMBER(10,0)`
- **Meaning:** Last transaction sequence
- **Usage:** Potential reference to latest history sequence in related history logic

### `CREATE_USER_ID`
- **Type:** `VARCHAR2(20)`
- **Meaning:** User who created the row

### `CREATE_TIME`
- **Type:** `VARCHAR2(14)`
- **Meaning:** Creation timestamp
- **Format:** `YYYYMMDDHH24MISS`

### `UPDATE_USER_ID`
- **Type:** `VARCHAR2(20)`
- **Meaning:** Last updating user

### `UPDATE_TIME`
- **Type:** `VARCHAR2(14)`
- **Meaning:** Last update timestamp
- **Format:** `YYYYMMDDHH24MISS`

---

## Business Lifecycle in This Environment

## Reservation Flow

Typical reservation flow based on local MES behavior:

1. User reserves a lot to a port
2. `RSV_STATE = 'R'`
3. `RSV_OBJ_ID = <LOT_ID>`

At this stage:

- the port is reserved
- the reservation target is the lot
- association has not yet completed

## Dock / Association Flow

After the lot docks and port status reaches `LDCM`:

1. `ASC_STATE = 'A'`
2. `ASC_OBJ_ID = <LOT_ID>`
3. paired association fields may be copied:
   - `PORT_CMF_9 <- PORT_CMF_7`
   - `PORT_CMF_10 <- PORT_CMF_8`

This implies:

- reservation is a pre-dock intent state
- association is a post-dock actual attached/loaded state

---

## State Interpretation Rules

Use these practical rules when generating code or analysis:

### Port available for reservation
A port is more likely available when all or most of the following are true:

- `RSV_STATE` is not `R`
- `ASC_STATE` is not `A`
- `TRS_STATE` is a ready state such as `RTL`
- port is not `DOWN`
- carrier type restrictions in `PORT_CMF_6` are satisfied

### Port reserved but not yet docked
Likely state combination:

- `RSV_STATE = 'R'`
- `RSV_OBJ_ID` populated with lot ID
- `ASC_STATE != 'A'`

### Port docked / associated
Likely state combination:

- `TRS_STATE = 'LDCM'`
- `ASC_STATE = 'A'`
- `ASC_OBJ_ID` populated with lot ID

### Port blocked or unavailable
Possible indicators:

- `TRS_STATE IN ('DOWN', 'TB')`
- incompatible `PORT_TYPE`
- incompatible `PORT_CMF_6` carrier type restriction
- already reserved or associated

---

## AI / Codex Usage Guidance

## What this table is good for

Use `MRASPOTDEF` when you need to answer:

- what ports exist for a resource
- which ports are load vs unload vs both
- what order ports should appear on UI
- whether a port is currently reserved
- whether a port is currently associated after docking
- what carrier type restrictions exist for a port
- how paired loader/unloader port relationships are configured

## What this table is not good for

Do not use `MRASPOTDEF` alone to answer:

- full historical movement trace
- who changed a port at a specific moment in the past
- event-by-event port lifecycle reconstruction
- complete source-of-truth lot movement chronology

For those, use history or transaction tables instead.

---

## Query Patterns for Codex

## 1. Get all ports for a resource

```sql
SELECT
    FACTORY,
    RES_ID,
    SUBRES_ID,
    PORT_ID,
    PORT_SEQ,
    PORT_DESC,
    PORT_TYPE,
    TRS_STATE,
    RSV_STATE,
    RSV_OBJ_ID,
    ASC_STATE,
    ASC_OBJ_ID
FROM MESMGR.MRASPOTDEF
WHERE FACTORY = :factory
  AND RES_ID = :res_id
ORDER BY PORT_SEQ, PORT_ID;
```

## 2. Get only active load-capable ports

```sql
SELECT
    FACTORY,
    RES_ID,
    PORT_ID,
    PORT_TYPE,
    TRS_STATE,
    RSV_STATE,
    ASC_STATE
FROM MESMGR.MRASPOTDEF
WHERE FACTORY = :factory
  AND RES_ID = :res_id
  AND PORT_TYPE IN ('L', 'B')
  AND TRS_STATE NOT IN ('DOWN', 'TB')
ORDER BY PORT_SEQ, PORT_ID;
```

## 3. Find reserved ports

```sql
SELECT
    FACTORY,
    RES_ID,
    PORT_ID,
    RSV_STATE,
    RSV_OBJ_ID,
    LOT_ID,
    CRR_ID
FROM MESMGR.MRASPOTDEF
WHERE FACTORY = :factory
  AND RSV_STATE = 'R';
```

## 4. Find docked / associated ports

```sql
SELECT
    FACTORY,
    RES_ID,
    PORT_ID,
    TRS_STATE,
    ASC_STATE,
    ASC_OBJ_ID,
    LOT_ID,
    CRR_ID
FROM MESMGR.MRASPOTDEF
WHERE FACTORY = :factory
  AND ASC_STATE = 'A';
```

## 5. Find port pairing configuration

```sql
SELECT
    FACTORY,
    RES_ID,
    PORT_ID,
    PORT_TYPE,
    PORT_CMF_7  AS RSV_PAIR_PORT,
    PORT_CMF_8  AS RSV_PAIR_OBJ,
    PORT_CMF_9  AS ASC_PAIR_PORT,
    PORT_CMF_10 AS ASC_PAIR_OBJ
FROM MESMGR.MRASPOTDEF
WHERE FACTORY = :factory
  AND RES_ID = :res_id
ORDER BY PORT_SEQ, PORT_ID;
```

## 6. Filter by allowed carrier type

```sql
SELECT
    FACTORY,
    RES_ID,
    PORT_ID,
    PORT_CMF_6 AS USE_CRR_TYPE
FROM MESMGR.MRASPOTDEF
WHERE FACTORY = :factory
  AND RES_ID = :res_id
  AND PORT_CMF_6 = :carrier_type;
```

---

## Safe Update Guidance

Because this is not a pure config-only table, updates should be split conceptually into two categories.

## Static/setup updates
These usually change only during engineering or setup activity:

- `PORT_DESC`
- `PORT_SEQ`
- `PORT_TYPE`
- `PORT_BATCH_FLAG`
- `PORT_LEVEL`
- `PORT_CMF_*`

## Operational/runtime updates
These change during MES execution or automation interaction:

- `TRS_STATE`
- `ASC_STATE`
- `ASC_OBJ_ID`
- `RSV_STATE`
- `RSV_OBJ_ID`
- `LOT_ID`
- `CRR_ID`
- `PORT_CMF_8`
- `PORT_CMF_9`
- `PORT_CMF_10`

### Important rule for generated code
Codex should avoid generating broad full-row updates. Prefer targeted updates by business purpose.

Bad example:
- updating every column in one statement without checking current state

Good example:
- reservation update only touches reservation fields and audit columns
- association update only touches association and related pairing fields

---

## Suggested Update Patterns

## Reserve a port for a lot

```sql
UPDATE MESMGR.MRASPOTDEF
SET
    RSV_STATE      = 'R',
    RSV_OBJ_ID     = :lot_id,
    UPDATE_USER_ID = :user_id,
    UPDATE_TIME    = :update_time
WHERE FACTORY      = :factory
  AND RES_ID       = :res_id
  AND SUBRES_ID    = :subres_id
  AND PORT_ID      = :port_id;
```

## Mark port associated after dock

```sql
UPDATE MESMGR.MRASPOTDEF
SET
    TRS_STATE      = 'LDCM',
    ASC_STATE      = 'A',
    ASC_OBJ_ID     = :lot_id,
    PORT_CMF_9     = PORT_CMF_7,
    PORT_CMF_10    = PORT_CMF_8,
    UPDATE_USER_ID = :user_id,
    UPDATE_TIME    = :update_time
WHERE FACTORY      = :factory
  AND RES_ID       = :res_id
  AND SUBRES_ID    = :subres_id
  AND PORT_ID      = :port_id;
```

> Note: Actual production update logic should still follow MES service rules and not bypass server-side validations.

---

## Join Guidance

Potential common joins may include:

- resource master tables by `FACTORY + RES_ID`
- lot tables by `FACTORY + LOT_ID`
- carrier tables by `FACTORY + CRR_ID`
- history tables by `LAST_HIST_SEQ`

Because your current schema map for surrounding tables is not included here, Codex should treat these joins as likely but not guaranteed until confirmed.

---

## Data Quality / Parsing Notes

## Blank-string defaults
Many columns default to a single blank space `' '` rather than `NULL`.

This is important.

Generated queries should consider that:

- empty values may be `' '` instead of `NULL`
- comparisons like `= ' '` may be required in legacy logic
- `TRIM(column)` may be useful for read-side normalization
- write-side code should follow existing system convention unless a migration standard is defined

Example read-safe normalization:

```sql
NULLIF(TRIM(RSV_OBJ_ID), '')
```

## Time parsing
`CREATE_TIME` and `UPDATE_TIME` are stored as strings, so reporting logic may need conversion.

Oracle example:

```sql
TO_DATE(UPDATE_TIME, 'YYYYMMDDHH24MISS')
```

---

## Known Local Customization Map

| Column | Local Name | Meaning | Example Values |
|---|---|---|---|
| `PORT_CMF_1` | `MCS_PROC_TYPE` | carrier/process family | `B`, `C`, `F` |
| `PORT_CMF_2` | `SHELF_YN` | shelf flag | `Y`, `N` |
| `PORT_CMF_5` | `RSV_OBJ_ID_2` | second reserved lot | currently unused |
| `PORT_CMF_6` | `USE_CRR_TYPE` | allowed carrier type | `METALCST_600` |
| `PORT_CMF_7` | `RSV_PAIR_PORT` | reserved paired port | `P2` |
| `PORT_CMF_8` | `RSV_PAIR_OBJ` | reserved pairing object | carrier ID |
| `PORT_CMF_9` | `ASC_PAIR_PORT` | associated paired port | copied from CMF7 |
| `PORT_CMF_10` | `ASC_PAIR_OBJ` | associated pairing object | copied from CMF8 |

---

## Recommended Codex Summary

When reasoning about `MESMGR.MRASPOTDEF`, Codex should assume:

1. this is the master table for resource port definitions
2. `SUBRES_ID` exists in PK but is not currently business-active
3. `TRS_STATE` is automation-facing port transfer state
4. `RSV_STATE` + `RSV_OBJ_ID` represent pre-dock reservation, usually by lot
5. `ASC_STATE` + `ASC_OBJ_ID` represent post-dock association, usually by lot
6. `LOT_ID` and `CRR_ID` are temporary operational tracking values
7. `PORT_CMF_*` fields are environment-specific extension fields and must not be generalized without local mapping
8. blank-space defaults are significant in this schema
9. this table should be queried for current definition/state, not historical reconstruction

---

## Open Notes / Future Improvement

The following items would strengthen this document further if added later:

- confirmed foreign-key relationships to resource, lot, and carrier tables
- exact server functions/services that update `TRS_STATE`, reservation, and association
- operator UI actions mapped to table field updates
- full meaning of `PORT_LEVEL`
- definitions for `PORT_CMF_3`, `PORT_CMF_4`, and `PORT_CMF_11` to `PORT_CMF_20`

---

## Source Basis

This document is based on:

- provided Oracle DDL
- Oracle column comments
- local MES environment behavior provided by the system owner
- local CMF field mapping supplied for current deployment
