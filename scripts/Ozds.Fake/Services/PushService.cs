using Ozds.Business.Queries;
using Ozds.Fake.Arguments;
using Ozds.Fake.Client;
using Ozds.Fake.Identification;
using Ozds.Fake.Services.Base;
using Ozds.Fake.Workers;
using Ozds.Users.Extensions;

namespace Ozds.Fake.Services;

public class PushService(
  IServiceProvider services,
  OzdsFakePushArguments arguments,
  ClockQueries clock
) : AsyncEnumeratedService<PushWorkerItem, PushWorker>(services)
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

      var meterIds = arguments.MeterIds.ToList();

      var raw =
        meterIds.Count != 0
          ? meterIds.Select(id => $"0:{id}").ToList()
          : await client.GetMetersForLocation(
            arguments.LocationId,
            cancellationToken
          );

      ids.AddRange(raw.Select(MeasurementLocationMeterId.FromString));
    }

    await base.StartAsync(cancellationToken);
  }

  protected override IAsyncEnumerable<PushWorkerItem> GetEnumerable(
    CancellationToken cancellationToken
  )
  {
    return clock
      .Future(TimeSpan.FromSeconds(arguments.Interval_s), cancellationToken)
      .Select(range => new PushWorkerItem(
        range.DateFrom,
        range.DateTo,
        arguments.MessengerId,
        arguments.MessengerApiKey,
        ids,
        10000,
        arguments.Realtime
          ? PushClientBufferBehavior.Realtime
          : PushClientBufferBehavior.Buffer
      ));
  }
}
