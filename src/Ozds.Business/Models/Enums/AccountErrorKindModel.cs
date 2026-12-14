using Ozds.Data.Entities;

namespace Ozds.Business.Models.Enums;

public enum AccountErrorKindModel
{
  Unknown,

  UserNotFound,

  DuplicateUserName,

  DuplicateAccountId,

  DuplicateRepresentativeId,

  DuplicateEmail,

  InvalidUserName,

  InvalidEmail,

  IncorrectPassword,

  PasswordsDoNotMatch,

  PasswordTooShort,

  PasswordRequiresDigit,

  PasswordRequiresUpper,

  PasswordRequiresLower,

  PasswordRequiresNonAlphanumeric,

  ExternalLoginAlreadyLinked,

  ExternalLoginLinkedToAnotherAccount,

  ExternalLoginNotLinked,

  LastRemainingCredential,

  InvalidToken,
}

public static class AccountErrorKindModelExtensions
{
  public static AccountErrorKindModel ToModel(this AccountErrorKind entity)
  {
    return entity switch
    {
      AccountErrorKind.UserNotFound => AccountErrorKindModel.UserNotFound,
      AccountErrorKind.DuplicateUserName =>
        AccountErrorKindModel.DuplicateUserName,
      AccountErrorKind.DuplicateAccountId =>
        AccountErrorKindModel.DuplicateAccountId,
      AccountErrorKind.DuplicateRepresentativeId =>
        AccountErrorKindModel.DuplicateRepresentativeId,
      AccountErrorKind.DuplicateEmail => AccountErrorKindModel.DuplicateEmail,
      AccountErrorKind.InvalidUserName => AccountErrorKindModel.InvalidUserName,
      AccountErrorKind.InvalidEmail => AccountErrorKindModel.InvalidEmail,
      AccountErrorKind.IncorrectPassword =>
        AccountErrorKindModel.IncorrectPassword,
      AccountErrorKind.PasswordsDoNotMatch =>
        AccountErrorKindModel.PasswordsDoNotMatch,
      AccountErrorKind.PasswordTooShort =>
        AccountErrorKindModel.PasswordTooShort,
      AccountErrorKind.PasswordRequiresDigit =>
        AccountErrorKindModel.PasswordRequiresDigit,
      AccountErrorKind.PasswordRequiresUpper =>
        AccountErrorKindModel.PasswordRequiresUpper,
      AccountErrorKind.PasswordRequiresLower =>
        AccountErrorKindModel.PasswordRequiresLower,
      AccountErrorKind.PasswordRequiresNonAlphanumeric =>
        AccountErrorKindModel.PasswordRequiresNonAlphanumeric,
      AccountErrorKind.ExternalLoginAlreadyLinked =>
        AccountErrorKindModel.ExternalLoginAlreadyLinked,
      AccountErrorKind.ExternalLoginLinkedToAnotherAccount =>
        AccountErrorKindModel.ExternalLoginLinkedToAnotherAccount,
      AccountErrorKind.ExternalLoginNotLinked =>
        AccountErrorKindModel.ExternalLoginNotLinked,
      AccountErrorKind.LastRemainingCredential =>
        AccountErrorKindModel.LastRemainingCredential,
      AccountErrorKind.InvalidToken => AccountErrorKindModel.InvalidToken,
      _ => AccountErrorKindModel.Unknown,
    };
  }

  public static string ToMessage(this AccountErrorKindModel model)
  {
    return model switch
    {
      AccountErrorKindModel.UserNotFound => "Account not found.",
      AccountErrorKindModel.DuplicateUserName =>
        "This email address is already taken.",
      AccountErrorKindModel.DuplicateAccountId =>
        "An account with this id already exists.",
      AccountErrorKindModel.DuplicateRepresentativeId =>
        "A representative with this id already exists.",
      AccountErrorKindModel.DuplicateEmail =>
        "This email address is already taken.",
      AccountErrorKindModel.InvalidUserName =>
        "This email address contains invalid characters.",
      AccountErrorKindModel.InvalidEmail => "This email address is not valid.",
      AccountErrorKindModel.IncorrectPassword =>
        "The current password is incorrect.",
      AccountErrorKindModel.PasswordsDoNotMatch => "Passwords do not match.",
      AccountErrorKindModel.PasswordTooShort =>
        "Password must be at least 8 characters long.",
      AccountErrorKindModel.PasswordRequiresDigit =>
        "Password must contain at least one digit.",
      AccountErrorKindModel.PasswordRequiresUpper =>
        "Password must contain at least one uppercase letter.",
      AccountErrorKindModel.PasswordRequiresLower =>
        "Password must contain at least one lowercase letter.",
      AccountErrorKindModel.PasswordRequiresNonAlphanumeric =>
        "Password must contain at least one symbol or punctuation.",
      AccountErrorKindModel.ExternalLoginAlreadyLinked =>
        "This provider is already linked to your account.",
      AccountErrorKindModel.ExternalLoginLinkedToAnotherAccount =>
        "That external account is linked to another account.",
      AccountErrorKindModel.ExternalLoginNotLinked =>
        "This provider is not linked to your account.",
      AccountErrorKindModel.LastRemainingCredential =>
        "Set a password before removing your last external login.",
      AccountErrorKindModel.InvalidToken =>
        "This link is invalid or has expired.",
      _ => "An unexpected error occurred.",
    };
  }

  public static string ToMember(this AccountErrorKindModel model)
  {
    return model switch
    {
      AccountErrorKindModel.DuplicateUserName
      or AccountErrorKindModel.DuplicateAccountId
      or AccountErrorKindModel.DuplicateRepresentativeId
      or AccountErrorKindModel.InvalidUserName
      or AccountErrorKindModel.DuplicateEmail
      or AccountErrorKindModel.InvalidEmail => nameof(AccountModel.Email),
      AccountErrorKindModel.IncorrectPassword => nameof(
        PasswordModel.OldPassword
      ),
      AccountErrorKindModel.PasswordsDoNotMatch => nameof(
        PasswordModel.ConfirmNewPassword
      ),
      AccountErrorKindModel.PasswordTooShort
      or AccountErrorKindModel.PasswordRequiresDigit
      or AccountErrorKindModel.PasswordRequiresUpper
      or AccountErrorKindModel.PasswordRequiresLower
      or AccountErrorKindModel.PasswordRequiresNonAlphanumeric => nameof(
        PasswordModel.NewPassword
      ),
      _ => string.Empty,
    };
  }
}
