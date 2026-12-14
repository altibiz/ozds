using Ozds.Business.Models.Enums;

namespace Ozds.Business.Models;

public record PasswordResetRequestModel(
  string AccountId,
  string Email,
  string Token,
  PasswordResetKindModel Kind
)
{
  public override string ToString()
  {
    return $"{nameof(PasswordResetRequestModel)} {{ "
      + $"{nameof(AccountId)} = {AccountId}, "
      + $"{nameof(Kind)} = {Kind} }}";
  }
}
