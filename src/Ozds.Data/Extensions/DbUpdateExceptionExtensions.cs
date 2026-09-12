using Microsoft.EntityFrameworkCore;
using Npgsql;
using Ozds.Data.Entities;

namespace Ozds.Data.Extensions;

public static class DbUpdateExceptionExtensions
{
  // NOTE: 23505 = unique_violation
  private const string UniqueViolation = "23505";

  public static PostgresException? AsUniqueViolation(
    this DbUpdateException exception
  )
  {
    return
      exception.InnerException is PostgresException postgres
      && postgres.SqlState == UniqueViolation
      ? postgres
      : null;
  }

  public static bool IsUniqueViolation(this DbUpdateException exception)
  {
    return exception.AsUniqueViolation() is not null;
  }

  public static AccountResultEntity ToDuplicateAccountResult(
    this DbUpdateException exception,
    DbContext context,
    OzdsAccount account
  )
  {
    var constraint = exception.AsUniqueViolation()?.ConstraintName;

    var property = context.GetUniqueConstraintProperty(
      typeof(OzdsAccount),
      constraint
    );

    if (property == nameof(OzdsAccount.NormalizedUserName))
    {
      return AccountResultEntity.Failure(
        account.Id,
        AccountErrorKind.DuplicateUserName,
        $"The username '{account.UserName}' is already taken"
      );
    }

    if (property == nameof(OzdsAccount.NormalizedEmail))
    {
      return AccountResultEntity.Failure(
        account.Id,
        AccountErrorKind.DuplicateEmail,
        $"The email address '{account.Email}' is already taken"
      );
    }

    if (property == nameof(OzdsAccount.Id))
    {
      return AccountResultEntity.Failure(
        account.Id,
        AccountErrorKind.DuplicateAccountId,
        $"An account with id '{account.Id}' already exists"
      );
    }

    if (
      context.GetUniqueConstraintProperty(
        typeof(RepresentativeEntity),
        constraint
      )
      is not null
    )
    {
      return AccountResultEntity.Failure(
        account.Id,
        AccountErrorKind.DuplicateRepresentativeId,
        $"A representative with id '{account.Id}' already exists"
      );
    }

    return AccountResultEntity.Failure(
      account.Id,
      AccountErrorKind.Unknown,
      $"Constraint '{constraint}' was violated"
    );
  }
}
