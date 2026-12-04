namespace Common.Interfaces.Models;

public interface IAuditable
{
    public DateTime PeriodStart { get; }
    public DateTime PeriodEnd { get; }
    public Guid UserBy { get; set; }
    public Guid? ServiceBy { get; set; }

    public const string USER = "user_by";
    public const string SERVICE = "service_by";
    public const string START = "period_start";
    public const string END = "period_end";
}