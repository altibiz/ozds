namespace Ozds.Data.Entities;

public enum AccountErrorKind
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

public record AccountErrorEntity(
  AccountErrorKind Kind,
  string Code,
  string Description
);

public record AccountResultEntity(
  bool Succeeded,
  string? Id,
  IReadOnlyList<AccountErrorEntity> Errors
)
{
  public static AccountResultEntity Success(string? id = null)
  {
    return new AccountResultEntity(true, id, []);
  }

  public static AccountResultEntity Failure(
    string? id,
    params AccountErrorEntity[] errors
  )
  {
    return new AccountResultEntity(false, id, errors);
  }

  public static AccountResultEntity Failure(
    string? id,
    AccountErrorKind kind,
    string description
  )
  {
    return Failure(
      id,
      new AccountErrorEntity(kind, kind.ToString(), description)
    );
  }
}
