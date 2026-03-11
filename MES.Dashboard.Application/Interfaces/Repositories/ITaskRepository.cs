using MES.Dashboard.Application.Tasks.Contracts;
using DashboardTask = MES.Dashboard.Domain.Tasks.Task;
using DashboardTaskActivityLog = MES.Dashboard.Domain.Tasks.TaskActivityLog;
using DashboardTaskAttachment = MES.Dashboard.Domain.Tasks.TaskAttachment;
using DashboardTaskNote = MES.Dashboard.Domain.Tasks.TaskNote;

namespace MES.Dashboard.Application.Interfaces.Repositories;

public interface ITaskRepository
{
    Task<IReadOnlyList<DashboardTask>> GetAllTasksAsync();
    Task<DashboardTask?> GetTaskByIdAsync(Guid id);
    Task CreateTaskAsync(DashboardTask task, OutboxEntry? outboxEntry = null);
    Task UpdateTaskAsync(DashboardTask task, OutboxEntry? outboxEntry = null);
    Task DeleteTaskAsync(Guid id, OutboxEntry? outboxEntry = null);
    Task<IReadOnlyList<DashboardTaskActivityLog>> GetTaskActivityAsync(Guid taskId);
    Task AddActivityAsync(DashboardTaskActivityLog activity);
    Task AddTaskNoteAsync(DashboardTaskNote note);
    Task AddAttachmentAsync(DashboardTaskAttachment attachment);
}
