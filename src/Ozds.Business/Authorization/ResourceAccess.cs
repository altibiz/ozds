using Ozds.Business.Models;
using Ozds.Business.Models.Abstractions;
using Ozds.Business.Models.Base;
using Ozds.Data.Access;
using DataAccessQueries = Ozds.Data.Queries.AccessQueries;

namespace Ozds.Business.Authorization;

public class ResourceAccess(
  AccessScopeProvider accessScopeProvider,
  DataAccessQueries dataAccessQueries
)
{
  public Task<bool> CanReadLocation(string id, CancellationToken token)
  {
    return Check(
      (scope, t) => dataAccessQueries.CanAccessLocation(scope, id, t),
      token
    );
  }

  public Task<bool> CanReadLocationReport(string id, CancellationToken token)
  {
    return Check(
      (scope, t) => dataAccessQueries.CanRepresentLocation(scope, id, t),
      token
    );
  }

  public Task<bool> CanReadNetworkUser(
    string id,
    CancellationToken cancellationToken
  )
  {
    return Check(
      (scope, t) => dataAccessQueries.CanAccessNetworkUser(scope, id, t),
      cancellationToken
    );
  }

  public Task<bool> CanReadInvoice(
    string id,
    CancellationToken cancellationToken
  )
  {
    return Check(
      (scope, t) => dataAccessQueries.CanAccessInvoice(scope, id, t),
      cancellationToken
    );
  }

  public Task<bool> CanReadMeasurementLocation(
    string id,
    CancellationToken cancellationToken
  )
  {
    return Check(
      (scope, t) =>
        dataAccessQueries.CanAccessMeasurementLocation(scope, id, t),
      cancellationToken
    );
  }

  public Task<bool> CanReadNotification(
    string id,
    CancellationToken cancellationToken
  )
  {
    return Check(
      (scope, t) => dataAccessQueries.CanAccessNotification(scope, id, t),
      cancellationToken
    );
  }

  public async Task<bool> CanRead(object model, CancellationToken token)
  {
    return model switch
    {
      LocationModel location => await CanReadLocation(location.Id, token),
      NetworkUserModel networkUser => await CanReadNetworkUser(
        networkUser.Id,
        token
      ),
      NetworkUserMeasurementLocationModel measurementLocation =>
        await CanReadNetworkUser(measurementLocation.NetworkUserId, token),
      NetworkUserInvoiceModel invoice => await CanReadNetworkUser(
        invoice.NetworkUserId,
        token
      ),
      NetworkUserCalculationModel calculation => await CanReadInvoice(
        calculation.NetworkUserInvoiceId,
        token
      ),
      INotification notification => await CanReadNotification(
        notification.Id,
        token
      ),
      _ => true,
    };
  }

  private async Task<bool> Check(
    Func<AccessScope, CancellationToken, Task<bool>> check,
    CancellationToken token
  )
  {
    var scope = await accessScopeProvider.Current();
    return scope.IsUnrestricted || await check(scope, token);
  }
}
