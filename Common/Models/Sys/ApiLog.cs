namespace Common.Models.Sys;

public class ApiLog
{
    public string Id { get; set; } = string.Empty;
    public DateTime DateTimeUtc { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? Query { get; set; }
    public string? IpService { get; set; }
    public string? Service { get; set; }
    public string? Ip { get; set; }
    public string? User { get; set; }
    public string? Request { get; set; }
    public string? Response { get; set; }
    public int Status { get; set; }
    public decimal Duration { get; set; }
    public string? Exception { get; set; }
}