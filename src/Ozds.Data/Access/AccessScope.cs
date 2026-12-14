using Ozds.Data.Entities.Enums;

namespace Ozds.Data.Access;

public sealed record AccessScope(
  bool IsUnrestricted,
  string? RepresentativeId,
  RoleEntity? Role
)
{
  public static readonly AccessScope All = new(true, null, null);

  public static readonly AccessScope None = new(false, null, null);

  public static AccessScope For(string representativeId, RoleEntity role)
  {
    return role is RoleEntity.OperatorRepresentative
      ? All
      : new AccessScope(false, representativeId, role);
  }
}
