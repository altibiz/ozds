using Ozds.Business.Queries;
using Ozds.Fake.Arguments;
using Ozds.Fake.Client;
using Ozds.Fake.Identification;
using Ozds.Fake.Services.Base;
using Ozds.Fake.Workers;
using Ozds.Users.Extensions;

namespace Ozds.Fake.Services;

public class InsertService(
  OzdsFakeInsertArguments arguments,
  IServiceProvider services,
  ClockQueries clock,
  EnumerableQueries enumerable
) : ParallelEnumeratedService<InsertWorkerItem, InsertWorker>(services)
{
  private readonly List<MeasurementLocationMeterId> ids = new();
  private readonly IServiceProvider services = services;

  public override async Task StartAsync(CancellationToken cancellationToken)
  {
    {
      await using var scope = services
        .GetRequiredService<IServiceScopeFactory>()
        .CreateSystemScope();

      var client = scope.ServiceProvider.GetRequiredService<InsertClient>();

      var meters = arguments.Meters.ToList();

      var raw =
        meters.Count != 0
          ? meters
          : await client.GetMetersForLocation(
            arguments.LocationId,
            cancellationToken
          );

      ids.AddRange(raw.Select(MeasurementLocationMeterId.FromString));
    }

    await base.StartAsync(cancellationToken);
  }

  // NOTE: parallelize by date and not by meter/measurement location because
  // it takes advantage of cloning measurements for
  // one meter/measurement location to the rest
  protected override IEnumerable<InsertWorkerItem> GetEnumerable()
  {
    var interval = arguments.Interval.ToTimeSpan();
    var dateTo = clock.Timestamp();
    var dateFrom = dateTo.Subtract(interval);
    foreach (
      var date in enumerable.Split(dateFrom, dateTo, Environment.ProcessorCount)
    )
    {
      yield return new InsertWorkerItem(
        date.DateFrom,
        date.DateTo,
        ids,
        arguments.BatchSize,
        arguments.AggregatesOnly
      );
    }
  }
}
