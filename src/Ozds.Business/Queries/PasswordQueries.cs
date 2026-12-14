using Ozds.Business.Queries.Abstractions;
using UserPasswordQueries = Ozds.Users.Queries.PasswordQueries;

namespace Ozds.Business.Queries;

public class PasswordQueries(UserPasswordQueries userPasswordQueries) : IQueries
{
  public async Task<bool> IsResetTokenValid(
    string token,
    CancellationToken cancellationToken
  )
  {
    if (string.IsNullOrWhiteSpace(token))
    {
      return false;
    }

    return await userPasswordQueries.IsResetTokenValid(
      token.Trim(),
      cancellationToken
    );
  }
}
