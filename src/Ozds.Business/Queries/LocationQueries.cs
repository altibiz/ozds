using Ozds.Business.Authorization;
using Ozds.Business.Conversion;
using Ozds.Business.Models;
using Ozds.Business.Queries.Abstractions;
using DataLocationQueries = Ozds.Data.Queries.LocationQueries;

namespace Ozds.Business.Queries;

public class LocationQueries(
  DataLocationQueries dataLocationQueries,
  ModelEntityConverter modelEntityConverter,
  AccessScopeProvider accessScopeProvider
) : IQueries
{
  public async Task<PaginatedList<LocationModel>> ReadByRepresentativeId(
    string representativeId,
    int pageNumber,
    CancellationToken cancellationToken,
    int pageSize = QueryConstants.DefaultPageCount,
    bool deleted = false,
    string? title = null
  )
  {
    var entities = await dataLocationQueries.ReadByRepresentativeId(
      representativeId,
      pageNumber,
      cancellationToken,
      pageSize,
      deleted,
      title
    );

    var models = entities
      .Items.Select(modelEntityConverter.ToModel<LocationModel>)
      .ToPaginatedList(entities.TotalCount);

    return models;
  }

  public async Task<LocationModel?> ReadAccessibleById(
    string locationId,
    CancellationToken cancellationToken,
    bool deleted = false
  )
  {
    var scope = await accessScopeProvider.Current();

    var entity = await dataLocationQueries.ReadAccessibleById(
      scope,
      locationId,
      cancellationToken,
      deleted
    );

    var model = entity is null
      ? null
      : modelEntityConverter.ToModel<LocationModel>(entity);

    return model;
  }

  public async Task<PaginatedList<LocationModel>> ReadAccessible(
    int pageNumber,
    CancellationToken cancellationToken,
    int pageSize = QueryConstants.DefaultPageCount,
    bool deleted = false,
    string? title = null
  )
  {
    var scope = await accessScopeProvider.Current();

    var entities = await dataLocationQueries.ReadAccessible(
      scope,
      pageNumber,
      cancellationToken,
      pageSize,
      deleted,
      title
    );

    var models = entities
      .Items.Select(modelEntityConverter.ToModel<LocationModel>)
      .ToPaginatedList(entities.TotalCount);

    return models;
  }

  public async Task<List<LocationModel>> ReadAllAccessible(
    CancellationToken cancellationToken
  )
  {
    var scope = await accessScopeProvider.Current();

    var entities = await dataLocationQueries.ReadAllAccessible(
      scope,
      cancellationToken
    );

    var models = entities
      .Select(modelEntityConverter.ToModel<LocationModel>)
      .ToList();

    return models;
  }
}
