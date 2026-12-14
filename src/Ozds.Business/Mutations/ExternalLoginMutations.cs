using Microsoft.AspNetCore.Identity;
using Ozds.Business.Extensions.Conversions;
using Ozds.Business.Models;
using Ozds.Business.Mutations.Abstractions;
using UserExternalLoginMutations = Ozds.Users.Mutations.ExternalLoginMutations;

namespace Ozds.Business.Mutations;

public class ExternalLoginMutations(
  UserExternalLoginMutations userExternalLoginMutations
) : IMutations
{
  public async Task<AccountResultModel> Link(
    string accountId,
    UserLoginInfo login,
    CancellationToken cancellationToken
  )
  {
    return (
      await userExternalLoginMutations.Link(accountId, login, cancellationToken)
    ).ToModel();
  }

  public async Task<AccountResultModel> Unlink(
    string accountId,
    string loginProvider,
    string providerKey,
    CancellationToken cancellationToken
  )
  {
    return (
      await userExternalLoginMutations.Unlink(
        accountId,
        loginProvider,
        providerKey,
        cancellationToken
      )
    ).ToModel();
  }
}
