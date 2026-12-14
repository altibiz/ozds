using Microsoft.AspNetCore.Identity;
using Ozds.Data.Entities;
using Ozds.Data.Mutations.Abstractions;
using Ozds.Users.Extensions.Conversions;

namespace Ozds.Users.Mutations;

public class ExternalLoginMutations(IServiceScopeFactory scopeFactory)
  : IMutations
{
  public async Task<AccountResultEntity> Link(
    string accountId,
    UserLoginInfo login,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    var account = await accounts.FindByIdAsync(accountId);
    if (account is null)
    {
      return NotFound(accountId);
    }

    var owner = await accounts.FindByLoginAsync(
      login.LoginProvider,
      login.ProviderKey
    );

    if (owner is not null)
    {
      return owner.Id == accountId
        ? AccountResultEntity.Failure(
          accountId,
          AccountErrorKind.ExternalLoginAlreadyLinked,
          $"Account has already been linked to {login.LoginProvider} provider"
        )
        : AccountResultEntity.Failure(
          accountId,
          AccountErrorKind.ExternalLoginLinkedToAnotherAccount,
          $"Account has already been linked to another account"
        );
    }

    var result = await accounts.AddLoginAsync(account, login);

    return result.ToAccountResultEntity(accountId);
  }

  public async Task<AccountResultEntity> Unlink(
    string accountId,
    string loginProvider,
    string providerKey,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    var account = await accounts.FindByIdAsync(accountId);
    if (account is null)
    {
      return NotFound(accountId);
    }

    var logins = await accounts.GetLoginsAsync(account);

    if (
      !logins.Any(existing =>
        existing.LoginProvider == loginProvider
        && existing.ProviderKey == providerKey
      )
    )
    {
      return AccountResultEntity.Failure(
        accountId,
        AccountErrorKind.ExternalLoginNotLinked,
        $"Account has not been linked yet"
      );
    }

    if (logins.Count() <= 1 && !await accounts.HasPasswordAsync(account))
    {
      return AccountResultEntity.Failure(
        accountId,
        AccountErrorKind.LastRemainingCredential,
        $"Account has only one remaining credential - please set custom password first"
      );
    }

    var result = await accounts.RemoveLoginAsync(
      account,
      loginProvider,
      providerKey
    );

    return result.ToAccountResultEntity(accountId);
  }

  private static AccountResultEntity NotFound(string id)
  {
    return AccountResultEntity.Failure(
      id,
      AccountErrorKind.UserNotFound,
      $"404 - Account has not been found"
    );
  }
}
