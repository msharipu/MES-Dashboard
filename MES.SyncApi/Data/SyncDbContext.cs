using MES.SyncApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace MES.SyncApi.Data;

public sealed class SyncDbContext(DbContextOptions<SyncDbContext> options) : DbContext(options)
{
    public DbSet<SyncTaskEntity> Tasks => Set<SyncTaskEntity>();
    public DbSet<SyncAttachmentEntity> Attachments => Set<SyncAttachmentEntity>();
    public DbSet<SyncAttachmentBlobEntity> AttachmentBlobs => Set<SyncAttachmentBlobEntity>();
    public DbSet<SyncAttachmentUploadSessionEntity> AttachmentUploadSessions => Set<SyncAttachmentUploadSessionEntity>();
    public DbSet<SyncAuditLogEntity> AuditLogs => Set<SyncAuditLogEntity>();
    public DbSet<SyncTombstoneEntity> Tombstones => Set<SyncTombstoneEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var task = modelBuilder.Entity<SyncTaskEntity>();
        task.ToTable("Tasks");
        task.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        task.HasIndex(x => x.UpdatedAt);

        var audit = modelBuilder.Entity<SyncAuditLogEntity>();
        audit.ToTable("SyncAuditLog");
        audit.HasIndex(x => x.BatchId);
        audit.HasIndex(x => x.CreatedAt);

        var attachment = modelBuilder.Entity<SyncAttachmentEntity>();
        attachment.ToTable("TaskAttachments");
        attachment.HasIndex(x => x.TaskId);
        attachment.HasIndex(x => x.UpdatedAt);
        attachment.HasIndex(x => x.ContentHashSha256);

        var blob = modelBuilder.Entity<SyncAttachmentBlobEntity>();
        blob.ToTable("AttachmentBlobs");
        blob.HasIndex(x => x.ContentHashSha256).IsUnique();

        var session = modelBuilder.Entity<SyncAttachmentUploadSessionEntity>();
        session.ToTable("AttachmentUploadSessions");
        session.HasIndex(x => x.UpdatedAt);

        var tombstone = modelBuilder.Entity<SyncTombstoneEntity>();
        tombstone.ToTable("SyncTombstones");
        tombstone.HasIndex(x => new { x.EntityType, x.EntityId });
        tombstone.HasIndex(x => x.DeletedAt);
    }
}
