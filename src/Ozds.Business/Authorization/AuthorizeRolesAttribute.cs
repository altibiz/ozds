using Microsoft.AspNetCore.Authorization;
using Ozds.Business.Models.Enums;

namespace Ozds.Business.Authorization;

[AttributeUsage(
  AttributeTargets.Class | AttributeTargets.Method,
  AllowMultiple = true,
  Inherited = true
)]
public class AuthorizeRolesAttribute : AuthorizeAttribute
{
  public AuthorizeRolesAttribute(params RoleModel[] roles)
  {
    RoleModels = roles;
    Roles = string.Join(',', roles.Select(role => role.ToClaimValue()));
  }

  public RoleModel[] RoleModels { get; }
}
