using Microsoft.AspNetCore.Authorization;
using Ozds.Business.Queries;

namespace Ozds.Business.Authorization;

public class AuthorizationGuard(
  RepresentativeQueries representativeQueries,
  IAuthorizationService authorizationService
)
{
  public async Task Demand(string policy)
  {
    var principal = await representativeQueries.ReadAuthenticatedPrincipal();
    if (principal is null)
    {
      throw new UnauthorizedAccessException(
        $"No authenticated principal to satisfy policy '{policy}'."
      );
    }

    var result = await authorizationService.AuthorizeAsync(principal, policy);
    if (!result.Succeeded)
    {
      throw new UnauthorizedAccessException(
        $"Policy '{policy}' is not satisfied."
      );
    }
  }
}
