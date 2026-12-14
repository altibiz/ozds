using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Server.Controllers.App;
using Ozds.Server.Extensions;

namespace Ozds.Server.RateLimiting;

public class LoginRateLimiterPolicy(IAccountPublisher accountPublisher)
  : IRateLimiterPolicy<string>
{
  public const string Name = "login";

  private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

  private static readonly RejectionAuditGate AuditGate = new(Window);

  public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected =>
    (context, cancellationToken) =>
    {
      context.HttpContext.Response.Headers.RetryAfter = "60";

      if (
        AuditGate.TryEnter(RateLimitPartitionKeys.RemoteIp(context.HttpContext))
      )
      {
        accountPublisher.Publish(
          new AccountEventArgs
          {
            Kind = AccountEventKind.SignInThrottled,
            RemoteIpAddress =
              context.HttpContext.Connection.RemoteIpAddress?.ToString(),
          }
        );
      }

      context.RedirectWithTempData(
        AppAuthRoutes.LoginPath,
        AppAuthRoutes.ErrorTempDataKey,
        context.HttpContext.Translate("-auth-sign-in-throttled-")
      );

      return ValueTask.CompletedTask;
    };

  public RateLimitPartition<string> GetPartition(HttpContext httpContext)
  {
    return RateLimitPartition.GetFixedWindowLimiter(
      RateLimitPartitionKeys.RemoteIp(httpContext),
      _ => new FixedWindowRateLimiterOptions
      {
        PermitLimit = 10,
        Window = Window,
        QueueLimit = 0,
      }
    );
  }
}
