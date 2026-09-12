using System.Security.Claims;
using Ozds.Data.Entities;

namespace Ozds.Users.Extensions.Conversions;

public static class ClaimsPrincipalExtensions
{
  public static OzdsAccount ToOzdsAccount(this ClaimsPrincipal principal)
  {
    return new OzdsAccount
    {
      Id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
      UserName = principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
      Email = principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
    };
  }
}
