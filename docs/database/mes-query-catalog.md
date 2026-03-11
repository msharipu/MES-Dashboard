# MES Query Catalog

## Purpose

This document catalogs SQL queries used by the MES Dashboard application.

Goals:
- Map application features to database queries
- Provide query intent and usage context
- Help engineers and AI tools understand how MES data is accessed
- Reduce risk of writing incorrect queries against complex MES schemas

This catalog focuses on **Oracle MES queries used for operational dashboards**.

All queries listed here are **read-only**.

---

# Query Usage Overview

| Feature | Query Group |
|-------|-------------|
| Tool Utilization Dashboard | Equipment Queries |
| Equipment Status View | Equipment Queries |
| WIP Tracking | Lot Queries |
| CEIS Message Logs | Event Queries |

---

# Equipment Queries

These queries retrieve equipment information from the MES system.

Primary table:


MESMGR.MRASRESDEF


---

## Query: Equipment List

### Purpose

Returns the list of all active equipment resources.

Used by:

- Tool Utilization dashboard
- Equipment selection dropdowns
- Tool monitoring pages

### SQL
SELECT
    FACTORY,
    RES_ID,
    RES_DESC,
    RES_TYPE,
    AREA_ID,
    SUB_AREA_ID,
    RES_UP_DOWN_FLAG,
    RES_PRI_STS
FROM MESMGR.MRASRESDEF
WHERE DELETE_FLAG <> 'Y'
ORDER BY RES_ID;

Key Columns
Column	Meaning
RES_ID	Equipment identifier
RES_DESC	Equipment description
RES_TYPE	Equipment type
AREA_ID	Equipment area
RES_UP_DOWN_FLAG	Up/Down state
RES_PRI_STS	Current status

Notes

- DELETE_FLAG indicates logical deletion
- Many unused configuration fields exist in the table
- Dashboard uses only a subset of columns


# Query: Equipment Status
## Purpose

Retrieve current operational state of a specific tool.

Used by:
- Tool monitoring UI
- Equipment detail pages

## SQL
SELECT
    RES_ID,
    RES_UP_DOWN_FLAG,
    RES_PRI_STS,
    PROC_COUNT,
    LAST_EVENT_TIME
FROM MESMGR.MRASRESDEF
WHERE FACTORY = :factory
AND RES_ID = :res_id;

### Output Meaning
Field->Meaning
RES_UP_DOWN_FLAG->Tool Up/Down
RES_PRI_STS->Primary state
PROC_COUNT->Current lot count
LAST_EVENT_TIME->Last equipment event


# Query: Equipment by Area
## Purpose
Filter equipment by manufacturing area.

Used by:
- Area-based dashboards
- Factory floor grouping views

### SQL
SELECT
    RES_ID,
    RES_DESC,
    AREA_ID,
    RES_UP_DOWN_FLAG
FROM MESMGR.MRASRESDEF
WHERE FACTORY = :factory
AND AREA_ID = :area
AND DELETE_FLAG <> 'Y';

---

# Lot Queries

Lot queries retrieve manufacturing lot state.

Primary tables:
- MWIPLOTSTS
- CWIPLOTWAF

---

# Query: Active Lots
## Purpose

Retrieve currently active lots in the factory.

Used by:
- WIP Tracking dashboard
- Production monitoring

### Example SQL
SELECT
    LOT_ID,
    DEVICE_ID,
    RES_ID,
    LOT_STS,
    QTY
FROM MESMGR.MWIPLOTSTS
WHERE LOT_STS NOT IN ('COMPLETE','SCRAP');
Key Columns
Column	Meaning
LOT_ID	Lot identifier
DEVICE_ID	Product device
RES_ID	Equipment processing lot
LOT_STS	Lot state
QTY	Quantity

---

# CEIS Event Queries

CEIS queries retrieve equipment event logs.

Typical tables:

CEISMSGLOG

## Query: Equipment Events
### Purpose
Retrieve recent equipment events.

Used by:
- CEIS Message Logs page
- Equipment troubleshooting dashboards

### Example SQL
SELECT 
	RES_ID,
	TRAN_TIME,
	SERVICE_NAME,
	MSG_ID,
	ERROR_MSG,
	DB_ERROR_MSG,
	ERROR_MSG_DETAIL,
	IN_MSG,
	MSG_CMF_4
FROM CEISMSGLOG

---

# Query Design Rules

Engineers and AI tools should follow these rules when writing MES queries.

Always filter logical deletes

Many MES tables use:
DELETE_FLAG <> 'Y'

## Convert timestamps

Time fields stored as:
VARCHAR2(14)

Format:
YYYYMMDDHHMMSS

Application code must convert to DateTime.

## Avoid SELECT *
Only retrieve fields required by the dashboard.

## Prefer indexed fields

Common indexed fields:

Field->Table
RES_ID->MRASRESDEF
LOT_ID->MWIPLOTSTS
EVENT_TIME->CEIS_EVENT

---
# Query Ownership
Query Category|Owner
Equipment Queries|Tool Monitoring
Lot Queries|WIP Dashboard
Event Queries|CEIS Logs