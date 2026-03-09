using Microsoft.EntityFrameworkCore;
using Ozds.Users.Context;
using Ozds.Users.Queries.Abstractions;

namespace Ozds.Users.Queries;

public class MigrationQueries(IDbContextFactory<UsersDbContext> factory)
  : IQueries
{
  public async Task<List<string>> ReadPendingMigrations(
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var assemblyName = typeof(UsersDbContext).Assembly.GetName().Name;

    var pendingMigrations = await context.Database.GetPendingMigrationsAsync(
      cancellationToken
    );

    return pendingMigrations
      .Select(migration => $"{assemblyName}:{migration}")
      .ToList();
  }
}
