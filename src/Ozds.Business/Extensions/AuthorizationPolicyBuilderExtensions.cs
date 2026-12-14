using Microsoft.AspNetCore.Authorization;
using Ozds.Business.Models.Enums;

namespace Ozds.Business.Extensions;

public static class AuthorizationPolicyBuilderExtensions
{
  public static AuthorizationPolicyBuilder RequireRoles(
    this AuthorizationPolicyBuilder builder,
    params RoleModel[] roles
  )
  {
    return builder.RequireRole(roles.Select(r => r.ToClaimValue()));
  }
}
