# Table: MESMGR.MRASRESDEF

## Purpose

MRASRESDEF stores **equipment/resource definitions** in the MES system.

Each row represents a **tool or equipment resource** used in manufacturing.

The table includes:

- equipment identifiers
- equipment grouping metadata
- equipment state
- processing information
- activity timestamps

---

# Application Usage

The MES Dashboard queries this table to:

- list equipment in the factory
- display equipment status
- group equipment by area
- support equipment utilization dashboards

The application **does not write to this table**.

---

# Primary Key

Composite key:

| Column | Description |
|------|------|
| FACTORY | Factory identifier |
| RES_ID | Equipment ID |

---

# Important Columns

## Identification

| Column | Meaning |
|------|------|
| RES_ID | Equipment identifier |
| RES_DESC | Equipment description |
| RES_SHORT_DESC | Short description |

---

## Classification

| Column | Meaning |
|------|------|
| RES_TYPE | Equipment type |
| AREA_ID | Manufacturing area |
| SUB_AREA_ID | Sub area |
| RES_LOCATION | Equipment location |

These fields are commonly used for dashboard grouping.

---

## Equipment Status

| Column | Meaning |
|------|------|
| RES_UP_DOWN_FLAG | Equipment up/down state |
| RES_PRI_STS | Primary status |
| RES_STS_1 – RES_STS_10 | Additional configured states |

---

## Processing State

| Column | Meaning |
|------|------|
| PROC_COUNT | Current lots processing |
| MAX_PROC_COUNT | Maximum concurrent lots |

---

## Activity Tracking

| Column | Meaning |
|------|------|
| LAST_START_TIME | Last process start |
| LAST_END_TIME | Last process end |
| LAST_DOWN_TIME | Last equipment down time |
| LAST_EVENT_TIME | Last event timestamp |

---

# Example Queries

## List Equipment

SELECT
    RES_ID,
    RES_DESC,
    AREA_ID,
    RES_UP_DOWN_FLAG,
    RES_PRI_STS
FROM MESMGR.MRASRESDEF
WHERE DELETE_FLAG <> 'Y'
ORDER BY RES_ID;

## Equipment Status

SELECT
    RES_ID,
    RES_UP_DOWN_FLAG,
    RES_PRI_STS,
    LAST_EVENT_TIME
FROM MESMGR.MRASRESDEF
WHERE FACTORY = :factory
AND RES_ID = :res_id;


## Relationships

This table is commonly joined with:

Table|Relationship
MRASRESSTS|equipment state history
MWIPLOTSTS|lot processing
CEIS events|equipment events

## Engineering Notes

- Timestamps are stored as VARCHAR2(14)
- Empty values are often ' ' instead of NULL
- Equipment state definitions may vary by factory