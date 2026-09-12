using Ozds.Business.Extensions.Conversions;
using Ozds.Business.Models;
using Ozds.Business.Mutations.Abstractions;
using UserPasswordMutations = Ozds.Users.Mutations.PasswordMutations;

namespace Ozds.Business.Mutations;

public class PasswordMutations(UserPasswordMutations passwordMutations)
  : IMutations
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

    return result.ToModel();
  }
}
