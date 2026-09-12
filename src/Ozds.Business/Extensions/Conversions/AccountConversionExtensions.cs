using Ozds.Business.Models;
using Ozds.Business.Models.Enums;
using Ozds.Data.Entities;

namespace Ozds.Business.Extensions.Conversions;

public static class AccountConversionExtensions
{
  public static AccountModel ToModel(this OzdsAccount account)
  {
    return new AccountModel
    {
      Id = account.Id,
      UserName = account.UserName ?? string.Empty,
      Email = account.Email ?? string.Empty,
    };
  }

  public static OzdsAccount ToEntity(this AccountModel model)
  {
    var account = new OzdsAccount
    {
      UserName = model.UserName,
      Email = model.Email,
    };

    if (model.Id.Length > 0)
    {
      account.Id = model.Id;
    }

    return account;
  }

  public static PasswordEntity ToEntity(this PasswordModel model)
  {
    return new PasswordEntity
    {
      AccountId = model.AccountId,
      OldPassword = model.OldPassword,
      NewPassword = model.NewPassword,
    };
  }

  public static AccountErrorModel ToModel(this AccountErrorEntity entity)
  {
    return new AccountErrorModel(
      entity.Kind.ToModel(),
      entity.Code,
      entity.Description
    );
  }

  public static AccountResultModel ToModel(this AccountResultEntity entity)
  {
    return new AccountResultModel(
      entity.Succeeded,
      entity.Id,
      entity.Errors.Select(error => error.ToModel()).ToList()
    );
  }
}
