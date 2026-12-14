using Microsoft.AspNetCore.Identity;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Enums;
using Ozds.Data.Mutations;
using Ozds.Data.Queries;
using Ozds.Users.Authentication;
using Ozds.Users.Extensions.Conversions;
using Ozds.Users.Mutations.Abstractions;

namespace Ozds.Users.Mutations;

public class PasswordMutations(
  IServiceScopeFactory scopeFactory,
  TokenIssuer tokenIssuer,
  TokenValidator tokenValidator,
  TokenMutations tokenMutations,
  TokenQueries tokenQueries
) : IMutations
{
  private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromHours(1);

  private static readonly TimeSpan ResetCooldown = TimeSpan.FromMinutes(5);

  public async Task<AccountResultEntity> Update(
    PasswordEntity entity,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    var account = await accounts.FindByIdAsync(entity.AccountId);
    if (account is null)
    {
      return AccountResultEntity.Failure(
        entity.AccountId,
        AccountErrorKind.UserNotFound,
        $"Account with id '{entity.AccountId}' not found"
      );
    }

    var result = await accounts.ChangePasswordAsync(
      account,
      entity.OldPassword,
      entity.NewPassword
    );

    return result.ToAccountResultEntity(account.Id);
  }

  public async Task<PasswordResetRequestEntity?> IssueReset(
    string email,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    var account = await accounts.FindByEmailAsync(email);
    if (account?.Email is not { } accountEmail)
    {
      return null;
    }

    if (
      await tokenQueries.HasRecentlyIssued(
        account.Id,
        TokenPurposeEntity.PasswordReset,
        ResetCooldown,
        cancellationToken
      )
    )
    {
      return null;
    }

    var token = await tokenIssuer.Issue(
      new TokenEntity
      {
        Purpose = TokenPurposeEntity.PasswordReset,
        AccountId = account.Id,
        NormalizedEmail = account.NormalizedEmail,
        SecurityStamp = await accounts.GetSecurityStampAsync(account),
      },
      ResetTokenLifetime,
      cancellationToken
    );

    return new PasswordResetRequestEntity(
      account.Id,
      accountEmail,
      token,
      await accounts.HasPasswordAsync(account)
    );
  }

  public async Task<AccountResultEntity> Reset(
    string rawToken,
    string newPassword,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    if (
      await tokenValidator.Validate(
        accounts,
        rawToken,
        TokenPurposeEntity.PasswordReset,
        cancellationToken
      )
      is not { } validated
    )
    {
      return InvalidToken();
    }

    var account = validated.account;

    foreach (var validator in accounts.PasswordValidators)
    {
      var validation = await validator.ValidateAsync(
        accounts,
        account,
        newPassword
      );
      if (!validation.Succeeded)
      {
        return validation.ToAccountResultEntity(account.Id);
      }
    }

    if (
      !await tokenMutations.Consume(
        validated.Id,
        TokenPurposeEntity.PasswordReset,
        cancellationToken
      )
    )
    {
      return InvalidToken();
    }

    account.PasswordHash = accounts.PasswordHasher.HashPassword(
      account,
      newPassword
    );
    account.AccessFailedCount = 0;
    account.LockoutEnd = null;

    var result = await accounts.UpdateSecurityStampAsync(account);

    return result.ToAccountResultEntity(account.Id);
  }

  private static AccountResultEntity InvalidToken()
  {
    return AccountResultEntity.Failure(
      null,
      AccountErrorKind.InvalidToken,
      "Invalid token"
    );
  }
}
