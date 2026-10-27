using System.Security.Claims;
using Ozds.Business.Queries;
using Ozds.Data.Access;
using Ozds.Data.Entities.Enums;
using Ozds.Users.Authentication;

namespace Ozds.Business.Authorization;

public class AccessScopeProvider(RepresentativeQueries representativeQueries)
{
  public async Task<AccessScope> Current()
  {
    var principal =
      await representativeQueries.ReadAuthenticatedPrincipal();

    if (principal is null)
    {
      return AccessScope.None;
    }

    if (principal.IsSystem())
    {
      return AccessScope.All;
    }

    var representativeId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    var role = RoleEntityExtensions.FromClaimValue(
      claimValue: principal.FindFirstValue(ClaimTypes.Role)
    );

    return representativeId is not null && role is { } knownRole
      ? AccessScope.For(representativeId, knownRole)
      : AccessScope.None;
  }
}
