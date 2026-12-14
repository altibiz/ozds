using Microsoft.AspNetCore.Authorization;
using Ozds.Users.Authentication;

namespace Ozds.Business.Authorization.Policies.Handlers;

public class SystemAuthorizationHandler : IAuthorizationHandler
{
  public Task HandleAsync(AuthorizationHandlerContext context)
  {
    if (context.User.IsSystem())
    {
      foreach (var requirements in context.PendingRequirements.ToList())
      {
        context.Succeed(requirements);
      }
    }

    return Task.CompletedTask;
  }
}
