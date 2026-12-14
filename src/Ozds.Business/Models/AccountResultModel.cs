using Ozds.Business.Models.Enums;

namespace Ozds.Business.Models;

public record AccountErrorModel(
  AccountErrorKindModel Kind,
  string Code,
  string Description
);

public record AccountResultModel(
  bool Succeeded,
  string? Id,
  IReadOnlyList<AccountErrorModel> Errors
)
{
  public static AccountResultModel Success(string? id = null)
  {
    return new AccountResultModel(true, id, []);
  }

  public static AccountResultModel Failure(
    string? id,
    params AccountErrorModel[] errors
  )
  {
    return new AccountResultModel(false, id, errors);
  }

  public static AccountResultModel Failure(
    string? id,
    AccountErrorKindModel kindModel,
    string description
  )
  {
    return Failure(
      id,
      new AccountErrorModel(kindModel, kindModel.ToString(), description)
    );
  }
}
