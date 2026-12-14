using System.Globalization;
using Microsoft.Extensions.Options;
using Ozds.Jobs.Manager.Abstractions;
using Ozds.Jobs.Managers.Base;
using Ozds.Jobs.Observers.EventArgs;
using Ozds.Jobs.Options;
using Ozds.Time.Queries.Abstractions;
using Quartz;

namespace Ozds.Jobs.Managers.Implementations;

public sealed record ArchivalJobContext(ArchivalJobKind Kind);

public class ArchivalJobManager(
  IServiceProvider serviceProvider,
  IClockQueries clock,
  ITimeQueries time,
  IOptions<OzdsJobsOptions> options
) : JobManagerBase<ArchivalJobContext>(serviceProvider), IArchivalJobManager
{
  public Task EnsureDailyMeasurementDeletionJob(
    CancellationToken cancellationToken
  )
  {
    return Ensure(
      new ArchivalJobContext(ArchivalJobKind.DailyMeasurementDeletion),
      cancellationToken
    );
  }

  public Task RescheduleDailyMeasurementDeletionJob(
    CancellationToken cancellationToken
  )
  {
    return Reschedule(
      new ArchivalJobContext(ArchivalJobKind.DailyMeasurementDeletion),
      cancellationToken
    );
  }

  public Task UnscheduleDailyMeasurementDeletionJob(
    CancellationToken cancellationToken
  )
  {
    return Unschedule(
      new ArchivalJobContext(ArchivalJobKind.DailyMeasurementDeletion),
      cancellationToken
    );
  }

  public Task EnsureDailyTokenCleanupJob(CancellationToken cancellationToken)
  {
    return Ensure(
      new ArchivalJobContext(ArchivalJobKind.DailyTokenCleanup),
      cancellationToken
    );
  }

  public Task RescheduleDailyTokenCleanupJob(
    CancellationToken cancellationToken
  )
  {
    return Reschedule(
      new ArchivalJobContext(ArchivalJobKind.DailyTokenCleanup),
      cancellationToken
    );
  }

  public Task UnscheduleDailyTokenCleanupJob(
    CancellationToken cancellationToken
  )
  {
    return Unschedule(
      new ArchivalJobContext(ArchivalJobKind.DailyTokenCleanup),
      cancellationToken
    );
  }

  protected override IReadOnlyCollection<TriggerKey> CreateTriggerKeys(
    ArchivalJobContext context
  )
  {
    var name = JobName(context.Kind);
    return [new TriggerKey(name, name)];
  }

  protected override IJobDetail CreateJob(ArchivalJobContext context)
  {
    var name = JobName(context.Kind);
    var builder = context.Kind switch
    {
      ArchivalJobKind.DailyMeasurementDeletion =>
        JobBuilder.Create<DailyMeasurementDeletionJob>(),
      ArchivalJobKind.DailyTokenCleanup =>
        JobBuilder.Create<DailyTokenCleanupJob>(),
      _ => throw new ArgumentOutOfRangeException(nameof(context)),
    };

    return builder
      .WithIdentity(name, name)
      .UsingJobData(
        nameof(DailyMeasurementDeletionJob.ScheduledAt),
        clock.Now().ToString("o", CultureInfo.InvariantCulture)
      )
      .Build();
  }

  protected override ITrigger CreateTrigger(
    TriggerBuilder builder,
    ArchivalJobContext context
  )
  {
    return builder
      .WithCronSchedule(
        Cron(context.Kind),
        x =>
          x.WithMisfireHandlingInstructionFireAndProceed()
            .InTimeZone(time.CroatianTimeZone)
      )
      .Build();
  }

  private static string JobName(ArchivalJobKind kind)
  {
    return kind switch
    {
      ArchivalJobKind.DailyMeasurementDeletion => nameof(
        DailyMeasurementDeletionJob
      ),
      ArchivalJobKind.DailyTokenCleanup => nameof(DailyTokenCleanupJob),
      _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
  }

  private string Cron(ArchivalJobKind kind)
  {
    return kind switch
    {
      ArchivalJobKind.DailyMeasurementDeletion => options
        .Value
        .Archival
        .DailyMeasurementDeletionCron,
      ArchivalJobKind.DailyTokenCleanup => options
        .Value
        .Archival
        .DailyTokenCleanupCron,
      _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
  }
}
