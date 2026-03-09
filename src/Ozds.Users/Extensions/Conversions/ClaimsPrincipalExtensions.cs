using System.Security.Claims;
using Ozds.Users.Entities;

namespace Ozds.Users.Extensions.Conversions;

public static class ClaimsPrincipalExtensions
{
  public static UserEntity ToUserEntity(this ClaimsPrincipal principal)
  {
    var id = principal
      .Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.NameIdentifier)
      ?.Value;
    var email = principal
      .Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Email)
      ?.Value;
    var name = principal
      .Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Name)
      ?.Value;

    return new UserEntity
    {
      Id = id ?? string.Empty,
      Email = email ?? string.Empty,
      Name = name ?? email ?? id ?? string.Empty,
    };
  }
}
