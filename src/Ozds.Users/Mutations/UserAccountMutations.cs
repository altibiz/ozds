using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Composite;
using Ozds.Data.Extensions;
using Ozds.Users.Extensions.Conversions;
using Ozds.Users.Mutations.Abstractions;

namespace Ozds.Users.Mutations;

public class UserAccountMutations(IServiceScopeFactory scopeFactory)
  : IMutations
{
  public async Task<AccountResultEntity> Create(
    RepresentingUserEntity user,
    string? password,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<DataDbContext>();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    if (await accounts.FindByIdAsync(user.Account.Id) is not null)
    {
      return Duplicate(user.Account.Id);
    }

    await using var unitOfWork = await context.BeginUnitOfWork(
      cancellationToken
    );

    try
    {
      context.Add(user.Representative);
      await context.SaveChangesAsync(cancellationToken);

      var result = password is null
        ? await accounts.CreateAsync(user.Account)
        : await accounts.CreateAsync(user.Account, password);

      if (!result.Succeeded)
      {
        return result.ToAccountResultEntity(user.Account.Id);
      }

      await unitOfWork.Commit(cancellationToken);

      return result.ToAccountResultEntity(user.Account.Id);
    }
    catch (DbUpdateException exception) when (exception.IsUniqueViolation())
    {
      return exception.ToDuplicateAccountResult(context, user.Account);
    }
  }

  // NOTE: for issuing an account to an already existing representative
  public async Task<AccountResultEntity> CreateAccount(
    OzdsAccount account,
    string? password,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<DataDbContext>();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    if (await accounts.FindByIdAsync(account.Id) is not null)
    {
      return Duplicate(account.Id);
    }

    try
    {
      var result = password is null
        ? await accounts.CreateAsync(account)
        : await accounts.CreateAsync(account, password);

      return result.ToAccountResultEntity(account.Id);
    }
    catch (DbUpdateException exception) when (exception.IsUniqueViolation())
    {
      return exception.ToDuplicateAccountResult(context, account);
    }
  }

  public async Task<AccountResultEntity> Update(
    RepresentingUserEntity user,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<DataDbContext>();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    await using var unitOfWork = await context.BeginUnitOfWork(
      cancellationToken
    );

    // NOTE: attaching the incoming account would null out PasswordHash
    var account = await accounts.FindByIdAsync(user.Account.Id);
    if (account is null)
    {
      return NotFound(user.Account.Id);
    }

    try
    {
      var existing = await context
        .Representatives.AsNoTracking()
        .Where(
          context.PrimaryKeyEquals<RepresentativeEntity>(user.Representative.Id)
        )
        .Select(representative => new { representative.Role })
        .FirstOrDefaultAsync(cancellationToken);

      if (existing is not null)
      {
        context.Update(user.Representative);
      }
      else
      {
        context.Add(user.Representative);
      }

      await context.SaveChangesAsync(cancellationToken);

      if (account.Email != user.Account.Email)
      {
        var remailed = await accounts.SetEmailAsync(
          account,
          user.Account.Email
        );

        if (!remailed.Succeeded)
        {
          return remailed.ToAccountResultEntity(account.Id);
        }

        var renamed = await accounts.SetUserNameAsync(
          account,
          user.Account.Email
        );

        if (!renamed.Succeeded)
        {
          return renamed.ToAccountResultEntity(account.Id);
        }
      }

      var result = await accounts.UpdateAsync(account);

      if (!result.Succeeded)
      {
        return result.ToAccountResultEntity(account.Id);
      }

      if (existing is { } previous && previous.Role != user.Representative.Role)
      {
        var stamped = await accounts.UpdateSecurityStampAsync(account);

        if (!stamped.Succeeded)
        {
          return stamped.ToAccountResultEntity(account.Id);
        }
      }

      await unitOfWork.Commit(cancellationToken);

      return result.ToAccountResultEntity(account.Id);
    }
    catch (DbUpdateException exception) when (exception.IsUniqueViolation())
    {
      return exception.ToDuplicateAccountResult(context, user.Account);
    }
  }

  public async Task<AccountResultEntity> Delete(
    RepresentingUserEntity user,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<DataDbContext>();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    await using var unitOfWork = await context.BeginUnitOfWork(
      cancellationToken
    );

    var account = await accounts.FindByIdAsync(user.Account.Id);
    if (account is null)
    {
      return NotFound(user.Account.Id);
    }

    // NOTE: the representative is soft deleted so the cascade never fires
    var result = await accounts.DeleteAsync(account);

    if (!result.Succeeded)
    {
      return result.ToAccountResultEntity(account.Id);
    }

    context.Remove(user.Representative);
    await context.SaveChangesAsync(cancellationToken);

    await unitOfWork.Commit(cancellationToken);

    return result.ToAccountResultEntity(account.Id);
  }

  private static AccountResultEntity Duplicate(string id)
  {
    return AccountResultEntity.Failure(
      id,
      AccountErrorKind.DuplicateAccountId,
      $"An account with id '{id}' already exists"
    );
  }

  private static AccountResultEntity NotFound(string id)
  {
    return AccountResultEntity.Failure(
      id,
      AccountErrorKind.UserNotFound,
      $"Account with id '{id}' not found"
    );
  }
}
