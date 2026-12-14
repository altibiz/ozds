using Microsoft.EntityFrameworkCore;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Enums;
using Ozds.Data.Extensions;
using Ozds.Data.Queries.Abstractions;
using IClockQueries = Ozds.Time.Queries.Abstractions.IClockQueries;

namespace Ozds.Data.Queries;

public class TokenQueries(
  IDbContextFactory<DataDbContext> factory,
  IClockQueries clock
) : IQueries
{
  private IQueryable<TokenEntity> QueryValidTokens(
    IQueryable<TokenEntity> tokenEntities,
    TokenPurposeEntity purpose
  )
  {
    var now = clock.Timestamp();

    return tokenEntities.Where(token =>
      token.Purpose == purpose && token.UsedOn == null && token.ExpiresOn > now
    );
  }

  public async Task<TokenEntity?> ReadValid(
    string id,
    TokenPurposeEntity purpose,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await QueryValidTokens(
        context.Tokens.Where(context.PrimaryKeyEquals<TokenEntity>(id)),
        purpose
      )
      .FirstOrDefaultAsync(cancellationToken);
  }

  public async Task<List<TokenEntity>> ReadPendingTokens(
    string normalizedEmail,
    TokenPurposeEntity purpose,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await QueryValidTokens(
        context.Tokens.Where(token => token.NormalizedEmail == normalizedEmail),
        purpose
      )
      .ToListAsync(cancellationToken);
  }

  public async Task<bool> HasRecentlyIssued(
    string accountId,
    TokenPurposeEntity purpose,
    TimeSpan cooldown,
    CancellationToken cancellationToken
  )
  {
    var since = clock.Timestamp() - cooldown;

    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await QueryValidTokens(
        context.Tokens.Where(token => token.AccountId == accountId),
        purpose
      )
      .AnyAsync(token => token.CreatedOn > since, cancellationToken);
  }
}
