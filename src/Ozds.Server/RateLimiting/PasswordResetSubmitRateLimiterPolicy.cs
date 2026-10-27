using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;

namespace Ozds.Server.RateLimiting;

public class PasswordResetSubmitRateLimiterPolicy(
  IAccountPublisher accountPublisher
) : IRateLimiterPolicy<string>
{
  public const string Name = "password-reset-submit";

  public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected =>
    (context, cancellationToken) =>
    {
      context.HttpContext.Response.Headers.RetryAfter = "900";

      accountPublisher.Publish(
        new AccountEventArgs
        {
          Kind = AccountEventKind.PasswordResetSubmitThrottled,
          RemoteIpAddress =
            context.HttpContext.Connection.RemoteIpAddress?.ToString(),
        }
      );

      return ValueTask.CompletedTask;
    };

  public RateLimitPartition<string> GetPartition(HttpContext httpContext)
  {
    return RateLimitPartition.GetFixedWindowLimiter(
      httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
      _ => new FixedWindowRateLimiterOptions
      {
        PermitLimit = 10,
        Window = TimeSpan.FromMinutes(15),
        QueueLimit = 0,
      }
    );
  }
}
