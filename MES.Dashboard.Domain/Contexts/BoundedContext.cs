namespace MES.Dashboard.Domain.Contexts;

public sealed record BoundedContext(string Name, string Purpose, IReadOnlyList<string> OwnedConcepts);
