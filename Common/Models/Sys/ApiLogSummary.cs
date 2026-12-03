namespace Common.Models.Sys;

public sealed record ApiLogSummary(long SequenceId, Guid Id, DateTime DateTimeUtc, string Method, string Path,
    int Status, decimal Duration, string? Service, string? User);
