using Microsoft.EntityFrameworkCore;
using Ozds.Users.Context;
using Ozds.Users.Mutations.Abstractions;

namespace Ozds.Users.Mutations;

public class MigrationMutations(IDbContextFactory<UsersDbContext> factory)
  : IMutations
{
  public async Task MigrateAsync(CancellationToken cancellationToken)
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );
    context.Database.SetCommandTimeout(TimeSpan.FromHours(6));
    await context.Database.MigrateAsync(cancellationToken);
  }
}
