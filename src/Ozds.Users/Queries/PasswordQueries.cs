using Microsoft.AspNetCore.Identity;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Enums;
using Ozds.Users.Authentication;
using Ozds.Users.Queries.Abstractions;

namespace Ozds.Users.Queries;

public class PasswordQueries(
  IServiceScopeFactory scopeFactory,
  TokenValidator tokenValidator
) : IQueries
{
  public async Task<bool> IsResetTokenValid(
    string rawToken,
    CancellationToken cancellationToken
  )
  {
    await using var scope = scopeFactory.CreateAsyncScope();
    var accounts = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsAccount>
    >();

    return await tokenValidator.Validate(
      accounts,
      rawToken,
      TokenPurposeEntity.PasswordReset,
      cancellationToken
    )
      is not null;
  }
}
