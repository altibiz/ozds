using Ozds.Users.Entities;

namespace Ozds.Users.Extensions.Conversions;

public static class OzdsUserExtensions
{
  public static UserEntity ToUserEntity(this OzdsUser user)
  {
    return new UserEntity
    {
      Id = user.Id,
      Email = user.Email ?? string.Empty,
      Name =
        user.DisplayName.Length > 0
          ? user.DisplayName
          : user.UserName ?? user.Email ?? user.Id,
    };
  }
}
