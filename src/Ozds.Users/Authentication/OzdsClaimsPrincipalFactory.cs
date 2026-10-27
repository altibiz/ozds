using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Enums;
using Ozds.Data.Extensions;

namespace Ozds.Users.Authentication;

public class OzdsClaimsPrincipalFactory(
  UserManager<OzdsAccount> userManager,
  IOptions<IdentityOptions> options,
  DataDbContext context
) : UserClaimsPrincipalFactory<OzdsAccount>(userManager, options)
{
  protected override async Task<ClaimsIdentity> GenerateClaimsAsync(
    OzdsAccount account
  )
  {
    var identity = await base.GenerateClaimsAsync(account);

    var role = await context
      .Representatives.Where(
        context.PrimaryKeyEquals<RepresentativeEntity>(account.Id)
      )
      .Where(representative => !representative.IsDeleted)
      .Select(representative => (RoleEntity?)representative.Role)
      .FirstOrDefaultAsync();

    if (role is { } found)
    {
      identity.AddClaim(
        new Claim(Options.ClaimsIdentity.RoleClaimType, found.ToClaimValue())
      );
    }

    return identity;
  }
}
