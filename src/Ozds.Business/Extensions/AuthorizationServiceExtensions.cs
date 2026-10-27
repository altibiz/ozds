using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Ozds.Business.Models.Enums;

namespace Ozds.Business.Extensions;

// NOTE: this here is only for use of specific authorization checks in the business layer,
// most of the authorization checks will be defined by policies and added in HostExtensions's AddAuthorization method
public static class AuthorizationServiceExtensions
{
  public static Task<AuthorizationResult> RequireRoles(
    this IAuthorizationService authorizationService,
    ClaimsPrincipal principal,
    params RoleModel[] roles
  ) {
    return authorizationService.AuthorizeAsync(
      principal,
      null,
      new RolesAuthorizationRequirement(
        roles.Select(r => r.ToClaimValue())
      )
    );
  }
}
