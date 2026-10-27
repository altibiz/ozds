using System.Security.Claims;

namespace Ozds.Users.Authentication;

public static class SystemPrincipal
{
  public const string ClaimType = "ozds:system";
  public const string AuthenticationType = "System";

  public static ClaimsPrincipal Create()
  {
    return new ClaimsPrincipal(
      new ClaimsIdentity(
        [new Claim(ClaimType, bool.TrueString)],
        AuthenticationType
      )
    );
  }

  public static bool IsSystem(this ClaimsPrincipal principal)
  {
    return principal.HasClaim(ClaimType, bool.TrueString);
  }
}
