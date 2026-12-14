using Ozds.Business.Mutations.Abstractions;
using DataTokenMutations = Ozds.Data.Mutations.TokenMutations;

namespace Ozds.Business.Mutations;

public class TokenMutations(DataTokenMutations mutations) : IMutations
{
  public async Task<int> DeleteExpired(CancellationToken cancellationToken)
  {
    return await mutations.DeleteExpired(cancellationToken);
  }
}
