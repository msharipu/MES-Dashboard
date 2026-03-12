# Database Map — MES Dashboard

## Purpose

This document is the entry point for understanding how the MES Dashboard interacts with databases.

The system interacts with **three separate database environments**.

| System | Database | Purpose |
|------|------|------|
| MES Operational DB | Oracle | Manufacturing system data |
| Dashboard Sync DB | SQL Server | Collaboration/task data |
| Client Offline DB | SQLite | Local client cache |

Important rule:

Oracle MES tables are **read-only for this application**.

---

# Database Interaction Architecture

MAUI Client Runtime:
MAUI Client
|
|-- SQLite (offline client state)
|
|-- Sync API
|
|-- SQL Server (task collaboration database)

MAUI Client
|
|-- Oracle (read-only MES operational data)


---

# Feature → Database Mapping

| Feature | Database | Tables |
|------|------|------|
| Tool Utilization | Oracle | MRASRESDEF,MRASPOTDEF |
| Equipment Status | Oracle | MRASRESDEF |
| WIP Tracking | Oracle | MWIPLOTSTS |
| CEIS Logs | Oracle | CEIS event tables |
| Task Board | SQL Server / SQLite | Tasks |
| Task Notes | SQL Server / SQLite | TaskNotes |
| Task Attachments | SQL Server / SQLite | TaskAttachments |
| Sync Engine | SQL Server / SQLite | Outbox, SyncState |

---

# Database Documentation Index

## Oracle MES Database
oracle-mes-overview.md
oracle-mes/mrasresdef.md
oracle-mes/mraspotdef.md
oracle-mes/mwiplotsts.md


These tables are **owned by the MES platform**.

The dashboard **must not write to these tables**.

---

## Dashboard Sync Database (SQL Server)
dashboard-sync-overview.md

These tables store **collaboration data**.

The Sync API writes to this database.

---

## Client SQLite Database


sqlite-client-overview.md


This database supports **offline-first client behavior**.

---

# Important Engineering Rules

1. Oracle tables are read-only.
2. Task collaboration data never writes into Oracle.
3. All client mutations go to SQLite first.
4. Sync API pushes SQLite changes to SQL Server.
5. SQL Server acts as the shared collaboration database.

---

# Why This Map Exists

This file allows engineers and AI systems to quickly answer:

- What database does this feature use?
- Which tables are involved?
- Which database owns the data?
- Which parts are read-only vs writable?