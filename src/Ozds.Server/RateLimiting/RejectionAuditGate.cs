using System.Threading.RateLimiting;

namespace Ozds.Server.RateLimiting;

public sealed class RejectionAuditGate(TimeSpan window) : IDisposable
{
  private readonly PartitionedRateLimiter<string> limiter =
    PartitionedRateLimiter.Create<string, string>(key =>
      RateLimitPartition.GetFixedWindowLimiter(
        key,
        _ => new FixedWindowRateLimiterOptions
        {
          PermitLimit = 1,
          QueueLimit = 0,
          Window = window,
        }
      )
    );

  public bool TryEnter(string partitionKey)
  {
    using var lease = limiter.AttemptAcquire(partitionKey);
    return lease.IsAcquired;
  }

  public void Dispose()
  {
    limiter.Dispose();
  }
}

public static class RateLimitPartitionKeys
{
  public static string RemoteIp(HttpContext httpContext)
  {
    return httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
  }
}
