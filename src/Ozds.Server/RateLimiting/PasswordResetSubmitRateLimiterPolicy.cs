using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Server.Controllers.App;
using Ozds.Server.Extensions;

namespace Ozds.Server.RateLimiting;

public class PasswordResetSubmitRateLimiterPolicy(
  IAccountPublisher accountPublisher
) : IRateLimiterPolicy<string>
{
  public const string Name = "password-reset-submit";

  private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

  private static readonly RejectionAuditGate AuditGate = new(Window);

  public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected =>
    (context, cancellationToken) =>
    {
      context.HttpContext.Response.Headers.RetryAfter = "900";

      if (
        AuditGate.TryEnter(RateLimitPartitionKeys.RemoteIp(context.HttpContext))
      )
      {
        accountPublisher.Publish(
          new AccountEventArgs
          {
            Kind = AccountEventKind.PasswordResetSubmitThrottled,
            RemoteIpAddress =
              context.HttpContext.Connection.RemoteIpAddress?.ToString(),
          }
        );
      }

      context.RedirectWithTempData(
        AppAuthRoutes.LoginPath,
        AppAuthRoutes.ResetErrorTempDataKey,
        context.HttpContext.Translate("-auth-password-reset-submit-throttled-")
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
