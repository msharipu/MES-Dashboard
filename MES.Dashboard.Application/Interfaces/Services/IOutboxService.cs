using MES.Dashboard.Application.Tasks.Contracts;
using DashboardTask = MES.Dashboard.Domain.Tasks.Task;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface IOutboxService
{
    OutboxEntry BuildTaskUpsert(DashboardTask task, string operationType, string actor, DashboardTask? baseTask = null);
    OutboxEntry BuildTaskDelete(Guid taskId, string actor, string? baseRowVersion);
}
