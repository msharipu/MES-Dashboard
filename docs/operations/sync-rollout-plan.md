# Sync Rollout Plan

## Phase 0: Readiness
- Enable API in a non-production environment.
- Run `dotnet test MES.SyncApi.Tests/MES.SyncApi.Tests.csproj`.
- Validate attachment storage capacity and backup coverage.

## Phase 1: Pilot
- Enable `SyncEnabled=true` for one engineering cell or pilot toolset only.
- Keep `AttachmentSyncEnabled=false` for the first 24 hours if task sync is the immediate priority.
- Monitor:
  - push/pull latency
  - conflict count
  - outbox depth
  - attachment queue depth

## Phase 2: Pilot with attachments
- Enable `AttachmentSyncEnabled=true` for the same pilot group.
- Watch checksum failures, chunk retry behavior, and storage growth.
- Confirm recovery from network interruption by pausing and resuming the client.

## Phase 3: Area rollout
- Expand to one fab area at a time.
- Roll out in business hours with engineering support available.
- Hold each area for at least one shift before enabling the next area.

## Phase 4: Full production
- Enable across all targeted tools/areas.
- Keep heightened monitoring for one week.
- Review conflict patterns and adjust operator guidance if specific fields are frequently contested.

## Rollback
- Set `SyncEnabled=false` and `AttachmentSyncEnabled=false` in client config.
- Leave local SQLite intact; queued items remain preserved.
- If API rollback is required, restore SQL Server + attachment storage from the most recent consistent backup set.
