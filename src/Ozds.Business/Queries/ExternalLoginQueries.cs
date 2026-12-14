using Microsoft.AspNetCore.Identity;
using Ozds.Business.Queries.Abstractions;
using UserExternalLoginQueries = Ozds.Users.Queries.ExternalLoginQueries;

namespace Ozds.Business.Queries;

public class ExternalLoginQueries(
  UserExternalLoginQueries userExternalLoginQueries
) : IQueries
{
  public async Task<List<UserLoginInfo>> ReadLoginsByAccountId(
    string accountId,
    CancellationToken cancellationToken
  )
  {
    return await userExternalLoginQueries.ReadLoginsByAccountId(
      accountId,
      cancellationToken
    );
  }

  public async Task<bool> HasPassword(
    string accountId,
    CancellationToken cancellationToken
  )
  {
    return await userExternalLoginQueries.HasPassword(
      accountId,
      cancellationToken
    );
  }
}
