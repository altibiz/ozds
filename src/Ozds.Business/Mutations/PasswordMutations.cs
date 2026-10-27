using Ozds.Business.Extensions.Conversions;
using Ozds.Business.Models;
using Ozds.Business.Mutations.Abstractions;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Queries;
using UserPasswordMutations = Ozds.Users.Mutations.PasswordMutations;

namespace Ozds.Business.Mutations;

public class PasswordMutations(
  UserPasswordMutations passwordMutations,
  RepresentativeQueries representativeQueries,
  IAccountPublisher accountPublisher
) : IMutations
{
  public async Task<AccountResultModel> Update(
    PasswordModel model,
    CancellationToken cancellationToken
  )
  {
    var result = await passwordMutations.Update(
      model.ToEntity(),
      cancellationToken
    );

    if (result.Succeeded)
    {
      accountPublisher.Publish(
        new AccountEventArgs
        {
          Kind = AccountEventKind.PasswordChanged,
          AccountId = result.Id ?? model.AccountId,
          ActorAccountId =
            await representativeQueries.ReadAuthenticatedRepresentativeId(
              cancellationToken
            ),
        }
      );
    }

    return result.ToModel();
  }
}
