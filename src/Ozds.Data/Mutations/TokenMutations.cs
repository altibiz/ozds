using Microsoft.EntityFrameworkCore;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Enums;
using Ozds.Data.Extensions;
using Ozds.Data.Mutations.Abstractions;
using Ozds.Time.Queries.Abstractions;

namespace Ozds.Data.Mutations;

public class TokenMutations(
  IDbContextFactory<DataDbContext> factory,
  IClockQueries clock
) : IMutations
{
  public async Task Create(
    TokenEntity entity,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );
    context.Add(entity);
    await context.SaveChangesAsync(cancellationToken);
  }

  public async Task<bool> Consume(
    string id,
    TokenPurposeEntity purpose,
    CancellationToken cancellationToken
  )
  {
    var now = clock.Timestamp();

    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var affected = await context
      .Tokens.Where(context.PrimaryKeyEquals<TokenEntity>(id))
      .Where(token =>
        token.Purpose == purpose
        && token.UsedOn == null
        && token.ExpiresOn > now
      )
      .ExecuteUpdateAsync(
        update => update.SetProperty(token => token.UsedOn, now),
        cancellationToken
      );

    return affected == 1;
  }

  public async Task<int> RevokeForAccount(
    string accountId,
    TokenPurposeEntity purpose,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .Tokens.Where(token =>
        token.AccountId == accountId
        && token.Purpose == purpose
        && token.UsedOn == null
      )
      .ExecuteDeleteAsync(cancellationToken);
  }

  public async Task<int> RevokeForEmail(
    string normalizedEmail,
    TokenPurposeEntity purpose,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .Tokens.Where(token =>
        token.NormalizedEmail == normalizedEmail
        && token.Purpose == purpose
        && token.UsedOn == null
      )
      .ExecuteDeleteAsync(cancellationToken);
  }

  public async Task<int> DeleteExpired(CancellationToken cancellationToken)
  {
    var now = clock.Timestamp();

    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .Tokens.Where(token => token.ExpiresOn <= now || token.UsedOn != null)
      .ExecuteDeleteAsync(cancellationToken);
  }
}
