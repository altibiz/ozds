using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ozds.Data.Context;
using Ozds.Users.Queries.Abstractions;

namespace Ozds.Users.Queries;

public class ExternalLoginQueries(IDbContextFactory<DataDbContext> factory)
  : IQueries
{
  public async Task<List<UserLoginInfo>> ReadLoginsByAccountId(
    string accountId,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .UserLogins.AsNoTracking()
      .Where(login => login.UserId == accountId)
      .Select(login => new UserLoginInfo(
        login.LoginProvider,
        login.ProviderKey,
        login.ProviderDisplayName
      ))
      .ToListAsync(cancellationToken);
  }

  public async Task<bool> HasPassword(
    string accountId,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .Users.AsNoTracking()
      .Where(account => account.Id == accountId)
      .Select(account => account.PasswordHash != null)
      .FirstOrDefaultAsync(cancellationToken);
  }
}
