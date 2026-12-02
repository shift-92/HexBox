namespace Common.Models.Sys;

public class WorkerState
{
    public string Name { get; set; } = string.Empty;

    public DateTime DateTimeUtc { get; set; }

    public int State { get; set; }

    public string? DisplayName { get; set; }

    public string? Description { get; set; }

    public string? Setting { get; set; }
}