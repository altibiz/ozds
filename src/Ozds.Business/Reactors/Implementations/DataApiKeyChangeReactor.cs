using Ozds.Business.Models;
using Ozds.Business.Models.Joins;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Reactors.Base;
using CachingApiKeyAuthEntity = Ozds.Caching.Entities.Composite.ApiKeyAuthEntity;
using CachingCompositeMutations = Ozds.Caching.Mutations.CompositeEntityMutations;

namespace Ozds.Business.Reactors.Implementations;

public class DataApiKeyChangeReactor(IServiceProvider serviceProvider)
  : Reactor<
    DataModelsChangedEventArgs,
    IDataModelsChangedSubscriber,
    DataApiKeyChangeHandler
  >(serviceProvider) { }

public class DataApiKeyChangeHandler(
  CachingCompositeMutations cachingCompositeMutations
) : Handler<DataModelsChangedEventArgs>
{
  public override async Task Handle(
    DataModelsChangedEventArgs eventArgs,
    CancellationToken cancellationToken
  )
  {
    var changedApiKeyIds = eventArgs
      .Models.Where(x =>
        x.State
          is DataModelChangedState.Modified
            or DataModelChangedState.Removed
      )
      .Select(x => x.Model)
      .OfType<ApiKeyModel>()
      .Select(x => x.Id);

    var changedScopeApiKeyIds = eventArgs
      .Models.Select(x => x.Model)
      .OfType<ApiKeyScopeModel>()
      .Select(x => x.ApiKeyId);

    foreach (
      var apiKeyId in changedApiKeyIds.Concat(changedScopeApiKeyIds).Distinct()
    )
    {
      await cachingCompositeMutations.Delete<CachingApiKeyAuthEntity>(
        apiKeyId,
        cancellationToken
      );
    }
  }
}
