using Microsoft.EntityFrameworkCore.Storage;

namespace Ozds.Data.Context;

public sealed class DataUnitOfWork(
  DataDbContext context,
  IDbContextTransaction transaction
) : IAsyncDisposable
{
  private bool completed;

  public DataDbContext Context => context;

  public async Task Commit(CancellationToken cancellationToken)
  {
    if (completed)
    {
      throw new InvalidOperationException(
        $"{nameof(DataUnitOfWork)} was already completed"
      );
    }

    completed = true;
    await transaction.CommitAsync(cancellationToken);
  }

  public async Task Rollback(CancellationToken cancellationToken)
  {
    if (completed)
    {
      return;
    }

    completed = true;
    await transaction.RollbackAsync(cancellationToken);
  }

  public async ValueTask DisposeAsync()
  {
    try
    {
      if (!completed)
      {
        await transaction.RollbackAsync(CancellationToken.None);
      }

      await transaction.DisposeAsync();
    }
    catch (Exception)
    {
      // NOTE: must not mask whatever failed inside the unit of work
    }

    context.ChangeTracker.Clear();
  }
}
