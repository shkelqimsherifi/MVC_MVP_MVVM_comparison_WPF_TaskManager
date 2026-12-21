namespace PatternComparison.Core.Domain;

/// <summary>Minimal domain entity shared by all three presentation-pattern variants.</summary>
public sealed record TaskItem(
    Guid Id,
    string Title,
    string Notes,
    bool IsCompleted,
    DateTime CreatedUtc);

/// <summary>Read-only application representation consumed by the presentation layer.</summary>
public sealed record TaskDto(
    Guid Id,
    string Title,
    string Notes,
    bool IsCompleted,
    DateTime CreatedUtc)
{
    public string Status => IsCompleted ? "Completed" : "Active";
}

public enum TaskFilter
{
    All,
    Active,
    Completed
}

public sealed record TaskFilterOption(string Label, TaskFilter Value);
