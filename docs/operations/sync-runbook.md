# Sync Operations Runbook

## Health checks
- API health: `GET /health`
- API metrics summary: `GET /api/v1/ops/summary`
- Client telemetry: inspect `ISyncTelemetryService` snapshot in a debug session or logs.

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
- Recovery:
  - resolve conflicts in the Task Board UI
  - correct rejected payload causes, then requeue or recreate the tasks

### Attachment queue growth
- Symptom: pending downloads/uploads remain in `AttachmentQueue`.
- Checks:
  - validate `AttachmentSyncEnabled=true`
  - verify attachment storage path on the API host is writable
  - inspect `LastError` and `BytesTransferred` columns in `AttachmentQueue`
- Recovery:
  - resume happens automatically after connectivity returns
  - if checksum mismatch repeats, remove the queued row and recreate the attachment from the source file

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
