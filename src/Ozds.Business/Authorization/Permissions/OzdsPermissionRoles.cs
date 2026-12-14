using Ozds.Business.Models.Enums;

namespace Ozds.Business.Authorization.Permissions;

public static class OzdsPermissions
{
  public const string UsersRead = "Users.Read";
  public const string UsersWrite = "Users.Write";
  public const string NetworkUsersRead = "NetworkUsers.Read";
  public const string InvoicesIssue = "Invoices.Issue";
}

public static class OzdsPermissionRoles
{
  public static readonly IReadOnlyDictionary<string, RoleModel[]> Map =
    new Dictionary<string, RoleModel[]>
    {
      [OzdsPermissions.UsersRead] =
      [
        RoleModel.OperatorRepresentative,
        RoleModel.LocationRepresentative,
        RoleModel.NetworkUserRepresentative,
      ],
      [OzdsPermissions.UsersWrite] = [RoleModel.OperatorRepresentative],
      [OzdsPermissions.InvoicesIssue] = [RoleModel.OperatorRepresentative],
      [OzdsPermissions.NetworkUsersRead] =
      [
        RoleModel.OperatorRepresentative,
        RoleModel.LocationRepresentative,
        RoleModel.NetworkUserRepresentative,
      ],
    };
}
