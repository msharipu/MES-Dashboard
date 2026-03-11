# Dashboard Sync Database (SQL Server)

## Purpose

The SQL Server database stores **collaboration data** for the dashboard.

This includes the task board and synchronization state.

The Sync API writes to this database.

---

# Core Tables

| Table | Purpose |
|------|------|
| Tasks | task metadata |
| TaskNotes | task comments |
| TaskAttachments | attachment metadata |
| Outbox | pending sync operations |
| SyncState | sync cursor tracking |
| Tombstones | delete markers |
| ConflictInbox | unresolved conflicts |

---

# Data Ownership

SQL Server is the **source of truth for task collaboration data**.

Client SQLite databases replicate this data.

---

# Sync Model
MAUI Client
|
| SQLite
|
Sync API
|
SQL Server

Client mutations flow:
UI → SQLite → Outbox → Sync API → SQL Server

Server changes flow:
SQL Server → Sync API → Client Pull → SQLite