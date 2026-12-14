using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Ozds.Business.Queries;

namespace Ozds.Client.Authentication;

public class OzdsRevalidatingAuthenticationStateProvider(
  ILoggerFactory loggerFactory,
  IServiceScopeFactory scopeFactory
) : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
  protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(5);

  protected override async Task<bool> ValidateAuthenticationStateAsync(
    AuthenticationState authenticationState,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();

    var representativeQueries =
      scope.ServiceProvider.GetRequiredService<RepresentativeQueries>();

    return await representativeQueries.IsAccountCurrent(
      authenticationState.User,
      cancellationToken
    );
  }
}
