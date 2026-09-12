using Microsoft.EntityFrameworkCore;
using Ozds.Data.Context;

namespace Ozds.Data.Extensions;

public static class DbContextUnitOfWorkExtensions
{
  public static async Task<DataUnitOfWork> BeginUnitOfWork(
    this DataDbContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Database.CurrentTransaction is not null)
    {
      throw new InvalidOperationException(
        $"A transaction is already in progress on {nameof(DataDbContext)}"
      );
    }

    context.ChangeTracker.Clear();

    return new DataUnitOfWork(
      context,
      await context.Database.BeginTransactionAsync(cancellationToken)
    );
  }
}
