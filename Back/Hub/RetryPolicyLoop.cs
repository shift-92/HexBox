using Microsoft.AspNetCore.SignalR.Client;

namespace Back.Hub;

public class RetryPolicyLoop : IRetryPolicy
{
    public TimeSpan? NextRetryDelay(RetryContext retryContext) => TimeSpan.FromSeconds(10);
}