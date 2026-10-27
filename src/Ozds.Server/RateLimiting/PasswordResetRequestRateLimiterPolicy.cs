using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;

namespace Ozds.Server.RateLimiting;

public class PasswordResetRequestRateLimiterPolicy(
  IAccountPublisher accountPublisher
) : IRateLimiterPolicy<string>
{
  public const string Name = "password-reset-request";

  public const string EmailFormField = "email";

  public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected =>
    (context, cancellationToken) =>
    {
      context.HttpContext.Response.Headers.RetryAfter = "3600";

      accountPublisher.Publish(
        new AccountEventArgs
        {
          Kind = AccountEventKind.PasswordResetRequestThrottled,
          RemoteIpAddress =
            context.HttpContext.Connection.RemoteIpAddress?.ToString(),
        }
      );

      return ValueTask.CompletedTask;
    };

  public RateLimitPartition<string> GetPartition(HttpContext httpContext)
  {
    return RateLimitPartition.GetFixedWindowLimiter(
      ReadEmailKey(httpContext)
        ?? httpContext.Connection.RemoteIpAddress?.ToString()
        ?? "unknown",
      _ => new FixedWindowRateLimiterOptions
      {
        PermitLimit = 3,
        Window = TimeSpan.FromHours(1),
        QueueLimit = 0,
      }
    );
  }

  private static string? ReadEmailKey(HttpContext httpContext)
  {
    if (!httpContext.Request.HasFormContentType)
    {
      return null;
    }

    var email = httpContext.Request.Form[EmailFormField].ToString();

    if (string.IsNullOrWhiteSpace(email))
    {
      return null;
    }

    return Convert.ToHexString(
      SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant()))
    );
  }
}
