using Ozds.Business.Authorization;
using Ozds.Business.Conversion;
using Ozds.Business.Models;
using Ozds.Business.Queries.Abstractions;
using DataNetworkUserQueries = Ozds.Data.Queries.NetworkUserQueries;

namespace Ozds.Business.Queries;

public class NetworkUserQueries(
  DataNetworkUserQueries dataNetworkUserQueries,
  ModelEntityConverter modelEntityConverter,
  AccessScopeProvider accessScopeProvider
) : IQueries
{
  public async Task<PaginatedList<NetworkUserModel>> ReadByRepresentativeId(
    string representativeId,
    int pageNumber,
    CancellationToken cancellationToken,
    int pageSize = QueryConstants.DefaultPageCount,
    bool deleted = false,
    string? title = null
  )
  {
    var entities = await dataNetworkUserQueries.ReadByRepresentativeId(
      representativeId,
      pageNumber,
      cancellationToken,
      pageSize,
      deleted,
      title
    );

    var models = entities
      .Items.Select(modelEntityConverter.ToModel<NetworkUserModel>)
      .ToPaginatedList(entities.TotalCount);

    return models;
  }

  public async Task<NetworkUserModel?> ReadAccessibleById(
    string networkUserId,
    CancellationToken cancellationToken,
    bool deleted = false
  )
  {
    var scope = await accessScopeProvider.Current();

    var entity = await dataNetworkUserQueries.ReadAccessibleById(
      scope,
      networkUserId,
      cancellationToken,
      deleted
    );

    var model = entity is null
      ? null
      : modelEntityConverter.ToModel<NetworkUserModel>(entity);

    return model;
  }

  public async Task<PaginatedList<NetworkUserModel>> ReadAccessible(
    int pageNumber,
    CancellationToken cancellationToken,
    int pageSize = QueryConstants.DefaultPageCount,
    bool deleted = false,
    string? title = null
  )
  {
    var scope = await accessScopeProvider.Current();

    var entities = await dataNetworkUserQueries.ReadAccessible(
      scope,
      pageNumber,
      cancellationToken,
      pageSize,
      deleted,
      title
    );

    var models = entities
      .Items.Select(modelEntityConverter.ToModel<NetworkUserModel>)
      .ToPaginatedList(entities.TotalCount);

    return models;
  }
}
