using Ozds.Data.Entities;
using Ozds.Data.Mutations;
using Ozds.Time.Queries.Abstractions;

namespace Ozds.Users.Authentication;

public class TokenIssuer(TokenMutations tokenMutations, IClockQueries clock)
{
  public async Task<string> Issue(
    TokenEntity token,
    TimeSpan lifetime,
    CancellationToken cancellationToken
  )
  {
    await RevokePrevious(token, cancellationToken);

    var (secret, verifierHash) = TokenSecret.Generate();
    var now = clock.Timestamp();

    token.Id = Guid.NewGuid().ToString();
    token.VerifierHash = verifierHash;
    token.CreatedOn = now;
    token.ExpiresOn = now.Add(lifetime);

    await tokenMutations.Create(token, cancellationToken);

    return TokenSecret.Format(token.Id, secret);
  }

  private async Task RevokePrevious(
    TokenEntity token,
    CancellationToken cancellationToken
  )
  {
    if (token.AccountId is { } accountId)
    {
      await tokenMutations.RevokeForAccount(
        accountId,
        token.Purpose,
        cancellationToken
      );
    }
    else if (token.NormalizedEmail is { } normalizedEmail)
    {
      await tokenMutations.RevokeForEmail(
        normalizedEmail,
        token.Purpose,
        cancellationToken
      );
    }
  }
}
