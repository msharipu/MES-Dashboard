# Oracle MES Database Overview

## Purpose

The Oracle MES database stores **manufacturing system data**.

The MES Dashboard reads this data to display operational dashboards such as:

- Tool Utilization
- WIP Tracking
- Equipment Status
- CEIS Message Logs

The dashboard **does not modify these tables**.

---

# Ownership

These tables are owned by the MES platform.

The dashboard must treat them as **external system dependencies**.

Changes to schema may occur during MES upgrades.

---

# Key MES Table Categories

| Category | Example Tables |
|------|------|
| Equipment | MRASRESDEF |
| Equipment Status History | MRASRESSTS |
| Lot Status | MWIPLOTSTS |
| Wafer Status | CWIPLOTWAF |
| Equipment Events | CEIS_EVENT |

---

# Data Characteristics

Developers must understand these common MES database patterns.

### 1. Space instead of NULL

Many columns default to:


' '


instead of NULL.

Application logic must handle this correctly.

---

### 2. Timestamps stored as VARCHAR

Time fields often use:


VARCHAR2(14)


Format:


YYYYMMDDHHMMSS


Application code must convert this to DateTime.

---

### 3. Logical deletion

MES tables often use:


DELETE_FLAG = 'Y'


instead of physical deletion.

---

# Access Pattern

Dashboard services typically run queries like:


SELECT ... FROM MESMGR.<TABLE>
WHERE DELETE_FLAG <> 'Y'


---

# Security

The dashboard connects using a read-only account.

Example roles:


MESMGR_RO
B2B_ADMIN


---

# Table Documentation

See individual table documentation in:


/docs/database/oracle-mes/