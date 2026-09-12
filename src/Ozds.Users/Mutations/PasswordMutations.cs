using Microsoft.AspNetCore.Identity;
using Ozds.Data.Entities;
using Ozds.Users.Extensions.Conversions;
using Ozds.Users.Mutations.Abstractions;

namespace Ozds.Users.Mutations;

public class PasswordMutations(IServiceScopeFactory scopeFactory) : IMutations
{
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
}
