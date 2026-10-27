using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.RateLimiting;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;

namespace Ozds.Server.RateLimiting;

public class LoginRateLimiterPolicy(IAccountPublisher accountPublisher)
  : IRateLimiterPolicy<string>
{
  public const string Name = "login";

  public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected =>
    (context, cancellationToken) =>
    {
      context.HttpContext.Response.Headers.RetryAfter = "60";

      accountPublisher.Publish(
        new AccountEventArgs
        {
          Kind = AccountEventKind.SignInThrottled,
          RemoteIpAddress =
            context.HttpContext.Connection.RemoteIpAddress?.ToString(),
        }
      );

      if (context.HttpContext.Response.HasStarted)
      {
        return ValueTask.CompletedTask;
      }

      var tempData = context
        .HttpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>()
        .GetTempData(context.HttpContext);
      tempData["Error"] =
        "Too many sign-in attempts. Please wait a minute and try again.";
      tempData.Save();

      context.HttpContext.Response.Redirect("/app/auth/login");

      return ValueTask.CompletedTask;
    };

  public RateLimitPartition<string> GetPartition(HttpContext httpContext)
  {
    return RateLimitPartition.GetFixedWindowLimiter(
      httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
      _ => new FixedWindowRateLimiterOptions
      {
        PermitLimit = 10,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
      }
    );
  }
}
