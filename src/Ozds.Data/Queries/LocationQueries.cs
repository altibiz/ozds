using Microsoft.EntityFrameworkCore;
using Ozds.Data.Access;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Joins;
using Ozds.Data.Extensions;
using Ozds.Data.Queries.Abstractions;

namespace Ozds.Data.Queries;

public class LocationQueries(IDbContextFactory<DataDbContext> factory)
  : IQueries
{
  public async Task<PaginatedList<LocationEntity>> ReadByRepresentativeId(
    string representativeId,
    int pageNumber,
    CancellationToken cancellationToken,
    int pageSize = QueryConstants.DefaultPageCount,
    bool deleted = false,
    string? title = null
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var filtered = context
      .LocationRepresentatives.Where(
        context.ForeignKeyEquals<LocationRepresentativeEntity>(
          nameof(LocationRepresentativeEntity.Representative),
          representativeId
        )
      )
      .Include(x => x.Location)
      .Select(x => x.Location);

    filtered = deleted
      ? filtered.Where(x => x.IsDeleted)
      : filtered.Where(x => !x.IsDeleted);

    if (!string.IsNullOrWhiteSpace(title))
    {
      filtered = filtered.Where(x => x.Title.Contains(title));
    }

    var ordered = filtered
      .OrderByDescending(x => x.LastUpdatedOn)
      .OrderByDescending(x => x.CreatedOn)
      .OrderByDescending(x => x.DeletedOn);

    var count = await filtered.CountAsync(cancellationToken);
    var items = await ordered
      .Skip(pageNumber * pageSize)
      .Take(pageSize)
      .ToListAsync(cancellationToken);

    return items.ToPaginatedList(count);
  }

  public async Task<LocationEntity?> ReadAccessibleById(
    AccessScope scope,
    string locationId,
    CancellationToken cancellationToken,
    bool deleted = false
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var filtered = context
      .AccessibleLocations(scope)
      .Where(context.PrimaryKeyEquals<LocationEntity>(locationId));

    filtered = deleted
      ? filtered.Where(x => x.IsDeleted)
      : filtered.Where(x => !x.IsDeleted);

    var item = await filtered.FirstOrDefaultAsync(cancellationToken);

    return item;
  }

  public async Task<PaginatedList<LocationEntity>> ReadAccessible(
    AccessScope scope,
    int pageNumber,
    CancellationToken cancellationToken,
    int pageSize = QueryConstants.DefaultPageCount,
    bool deleted = false,
    string? title = null
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var filtered = context.AccessibleLocations(scope);

    filtered = deleted
      ? filtered.Where(x => x.IsDeleted)
      : filtered.Where(x => !x.IsDeleted);

    if (!string.IsNullOrWhiteSpace(title))
    {
      filtered = filtered.Where(x => x.Title.Contains(title));
    }

    var ordered = filtered
      .OrderByDescending(x => x.LastUpdatedOn)
      .OrderByDescending(x => x.CreatedOn)
      .OrderByDescending(x => x.DeletedOn);

    var count = await filtered.CountAsync(cancellationToken);

    var items = await ordered
      .Skip(pageNumber * pageSize)
      .Take(pageSize)
      .ToListAsync(cancellationToken);

    return items.ToPaginatedList(count);
  }

  public async Task<List<LocationEntity>> ReadAllAccessible(
    AccessScope scope,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var filtered = context
      .AccessibleLocations(scope)
      .Where(x => x.DeletedOn == null);

    var ordered = filtered
      .OrderByDescending(x => x.LastUpdatedOn)
      .OrderByDescending(x => x.CreatedOn)
      .OrderByDescending(x => x.DeletedOn);

    var items = await ordered.ToListAsync(cancellationToken);

    return items;
  }
}
