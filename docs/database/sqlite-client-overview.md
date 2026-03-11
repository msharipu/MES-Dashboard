# Client SQLite Database

## Purpose

SQLite is the **offline-first client database** used by the MAUI application.

It allows the dashboard to function even without network connectivity.

---

# Tables

| Table | Purpose |
|------|------|
| Tasks | local task data |
| TaskNotes | notes |
| TaskAttachments | attachment metadata |
| Outbox | pending mutations |
| SyncState | last sync cursor |
| Tombstones | deleted entity markers |
| ConflictInbox | unresolved conflicts |

---

# Offline-First Model

User operations write locally first.


User Action
|
SQLite Write
|
Outbox Entry
|
Background Sync


---

# Engineering Rules

1. UI reads and writes SQLite first.
2. Sync API is not called directly from UI components.
3. All task mutations generate Outbox entries.
4. Sync engine processes Outbox items asynchronously.

---

# Why SQLite Exists

SQLite allows:

- offline operation
- fast UI interaction
- retryable synchronization
- conflict resolution workflows