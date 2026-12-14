using Microsoft.EntityFrameworkCore;
using Ozds.Data.Access;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Base;
using Ozds.Data.Entities.Composite;
using Ozds.Data.Extensions;
using Ozds.Data.Queries.Abstractions;

namespace Ozds.Data.Queries;

public class AnalysisQueries(IDbContextFactory<DataDbContext> factory)
  : IQueries
{
  public async Task<
    List<AnalysisBasisEntity>
  > ReadByLocationIdAndRepresentative(
    string? locationId,
    AccessScope scope,
    RepresentativeEntity? representative,
    DateTimeOffset fromDate,
    DateTimeOffset toDate,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var accessibleNetworkUsers = context.AccessibleNetworkUsers(scope);

    var networkUsers = context
      .NetworkUsers.Where(networkUser =>
        accessibleNetworkUsers.Contains(networkUser)
      )
      .Where(networkUser => !networkUser.IsDeleted);

    if (locationId is not null)
    {
      networkUsers = networkUsers
        .Where(
          context.ForeignKeyEquals<NetworkUserEntity>(
            nameof(NetworkUserEntity.Location),
            locationId
          )
        )
        .Where(networkUser => !networkUser.Location.IsDeleted);
    }

    return await networkUsers
      .Include(x => x.Location)
      .Include(x => x.NetworkUserMeasurementLocations.Where(x => !x.IsDeleted))
        .ThenInclude(x => x.Meter)
      .AsSingleQuery()
      .ToListAsync(cancellationToken)
      .ContinueWith(x =>
        x.Result.SelectMany(x =>
            x.NetworkUserMeasurementLocations.Select(
              y => new AnalysisBasisEntity
              {
                Representative = representative,
                FromDate = fromDate,
                ToDate = toDate,
                Location = x.Location,
                NetworkUser = x,
                MeasurementLocation = y,
                Meter = y.Meter,
                Calculations = new List<CalculationEntity>(),
                Invoices = new List<InvoiceEntity>(),
                LastMeasurement = null,
                MonthlyAggregates = new List<AggregateEntity>(),
              }
            )
          )
          .ToList()
      );
  }
}
