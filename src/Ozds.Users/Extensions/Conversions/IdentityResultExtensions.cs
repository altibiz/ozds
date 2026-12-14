using Microsoft.AspNetCore.Identity;
using Ozds.Data.Entities;

namespace Ozds.Users.Extensions.Conversions;

internal static class IdentityResultExtensions
{
  internal static AccountResultEntity ToAccountResultEntity(
    this IdentityResult result,
    string? id = null
  )
  {
    return result.Succeeded
      ? AccountResultEntity.Success(id)
      : AccountResultEntity.Failure(
        id,
        result
          .Errors.Select(error => new AccountErrorEntity(
            ToKind(error.Code),
            error.Code,
            error.Description
          ))
          .ToArray()
      );
  }

  private static AccountErrorKind ToKind(string code)
  {
    return code switch
    {
      nameof(IdentityErrorDescriber.DuplicateEmail) =>
        AccountErrorKind.DuplicateEmail,
      nameof(IdentityErrorDescriber.DuplicateUserName) =>
        AccountErrorKind.DuplicateUserName,
      nameof(IdentityErrorDescriber.InvalidEmail) =>
        AccountErrorKind.InvalidEmail,
      nameof(IdentityErrorDescriber.InvalidUserName) =>
        AccountErrorKind.InvalidUserName,
      nameof(IdentityErrorDescriber.PasswordMismatch) =>
        AccountErrorKind.IncorrectPassword,
      nameof(IdentityErrorDescriber.PasswordTooShort) =>
        AccountErrorKind.PasswordTooShort,
      nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) =>
        AccountErrorKind.PasswordRequiresNonAlphanumeric,
      nameof(IdentityErrorDescriber.PasswordRequiresDigit) =>
        AccountErrorKind.PasswordRequiresDigit,
      nameof(IdentityErrorDescriber.PasswordRequiresLower) =>
        AccountErrorKind.PasswordRequiresLower,
      nameof(IdentityErrorDescriber.PasswordRequiresUpper) =>
        AccountErrorKind.PasswordRequiresUpper,
      nameof(IdentityErrorDescriber.InvalidToken) =>
        AccountErrorKind.InvalidToken,
      _ => AccountErrorKind.Unknown,
    };
  }
}
