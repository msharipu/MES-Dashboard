# Sync Operations Runbook

## Health checks
- API health: `GET /health`
- API metrics summary: `GET /api/v1/ops/summary`
- Client telemetry: inspect `ISyncTelemetryService` snapshot in a debug session, logs, or the `/sync-diagnostics` page.

Current client diagnostics page highlights:
- last successful sync
- last successful push
- last successful pull
- outbox / attachment / conflict queue depth
- pull-apply skip counts
- last run, push, pull, and HTTP timing
- last recorded sync error summary

## Common incidents

### Sync circuit is open on the client
- Symptom: sync calls stop immediately and logs show `Sync circuit is open`.
- Checks:
  - verify API reachability and API key configuration
  - confirm SQL Server and attachment storage are available
  - inspect client telemetry for repeated failures and queue depth
- Recovery:
  - correct the underlying connectivity/auth issue
  - wait for `CircuitBreakerCooldownSeconds`, or restart the client after the fault is resolved

### Outbox growth
- Symptom: pending outbox count grows over time.
- Checks:
  - call `GET /api/v1/ops/summary` and review conflict/rejection counts
  - inspect local `Outbox` rows with status `Conflict` or `Rejected`
  - inspect `ConflictInbox` for unresolved task edits
  - inspect `/sync-diagnostics` for last successful push and latest skip counts
- Recovery:
  - resolve conflicts in the Task Board UI
  - correct rejected payload causes, then requeue or recreate the tasks

### Attachment queue growth
- Symptom: pending downloads/uploads remain in `AttachmentQueue`.
- Checks:
  - validate `AttachmentSyncEnabled=true`
  - verify attachment storage path on the API host is writable
  - inspect `LastError` and `BytesTransferred` columns in `AttachmentQueue`
  - inspect `/sync-diagnostics` for last successful pull and attachment queue depth
- Recovery:
  - resume happens automatically after connectivity returns
  - if checksum mismatch repeats, remove the queued row and recreate the attachment from the source file

### Pull apply skips keep increasing
- Symptom: skipped task or attachment counts remain elevated across multiple sync runs.
- Checks:
  - inspect `/sync-diagnostics` for skipped task delta and skipped tombstone counts
  - inspect local `Outbox` for pending/conflict rows on the same task IDs
  - inspect `ConflictInbox` for items that have not been resolved
- Recovery:
  - resolve or clear the blocking local pending/conflict state
  - trigger a manual sync again after the local state is reconciled

## SQL checks
- Conflict rate by audit table:
```sql
SELECT Outcome, COUNT(*)
FROM SyncAuditLog
WHERE CreatedAt >= DATEADD(hour, -24, SYSUTCDATETIME())
GROUP BY Outcome;
```
- Attachment dedupe efficiency:
```sql
SELECT COUNT(*) AS AttachmentRows, COUNT(DISTINCT BlobId) AS BlobRows
FROM TaskAttachments;
```

## Backup and restore
- Backup SQL Server database before rollout changes.
- Backup API attachment storage root alongside the database.
- Restore order: SQL Server first, then attachment storage, then restart API nodes.
