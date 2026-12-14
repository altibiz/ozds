using Microsoft.AspNetCore.Identity;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Enums;
using Ozds.Data.Queries;

namespace Ozds.Users.Authentication;

public sealed record ValidatedToken(string Id, OzdsAccount account);

public class TokenValidator(TokenQueries tokenQueries)
{
  public async Task<ValidatedToken?> Validate(
    UserManager<OzdsAccount> accounts,
    string rawToken,
    TokenPurposeEntity purpose,
    CancellationToken cancellationToken
  )
  {
    if (!TokenSecret.TryParse(rawToken, out var id, out var secret))
    {
      return null;
    }

    using var token = await tokenQueries.ReadValid(
      id,
      purpose,
      cancellationToken
    );

    if (
      token?.AccountId is not { } accountId
      || !TokenSecret.Verify(secret, token.VerifierHash)
    )
    {
      return null;
    }

    var account = await accounts.FindByIdAsync(accountId);
    if (
      account is null
      || token.SecurityStamp != await accounts.GetSecurityStampAsync(account)
    )
    {
      return null;
    }

    return new ValidatedToken(id, account);
  }
}
