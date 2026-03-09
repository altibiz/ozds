using Ozds.Users.Entities;

namespace Ozds.Users.Extensions.Conversions;

public static class UserEntityExtensions
{
  public static OzdsUser ToOzdsUser(this UserEntity entity)
  {
    return new OzdsUser
    {
      Id = entity.Id,
      UserName = entity.Id,
      Email = entity.Email,
      DisplayName = entity.Name,
    };
  }
}
