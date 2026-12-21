namespace PatternComparison.Core.Domain;

public static class DemoSeed
{
    /// <summary>Returns the exact same seed values for each pattern's isolated repository.</summary>
    public static IReadOnlyList<TaskItem> Create() =>
    [
        new(
            Guid.Parse("7b83f4e6-4e9c-4b72-9c07-3f4d0be6b101"),
            "Review architecture notes",
            "Summarize the MVC, MVP, and MVVM component responsibilities.",
            false,
            new DateTime(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc)),
        new(
            Guid.Parse("7b83f4e6-4e9c-4b72-9c07-3f4d0be6b102"),
            "Prepare comparison table",
            "Use the same evaluation criteria for all three patterns.",
            false,
            new DateTime(2026, 11, 27, 10, 30, 0, DateTimeKind.Utc)),
        new(
            Guid.Parse("7b83f4e6-4e9c-4b72-9c07-3f4d0be6b103"),
            "Check source metadata",
            "Verify publication details and persistent identifiers.",
            true,
            new DateTime(2026, 11, 26, 14, 15, 0, DateTimeKind.Utc))
    ];

    /// <summary>Creates a deterministic workload for the WPF UI benchmark.</summary>
    public static IReadOnlyList<TaskItem> CreateBenchmark(int count)
    {
        if (count < 3)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "The benchmark dataset must contain at least three tasks.");
        }

        if (count == 3)
        {
            return Create();
        }

        var anchor = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        return Enumerable.Range(0, count)
            .Select(index => new TaskItem(
                new Guid(index + 1, 0, 0, new byte[8]),
                $"Benchmark task {index + 1:D5}",
                $"Deterministic benchmark notes for task {index + 1:D5}.",
                index % 3 == 0,
                anchor.AddSeconds(-index)))
            .ToArray();
    }

}
