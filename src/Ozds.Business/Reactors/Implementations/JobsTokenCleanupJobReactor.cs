using Ozds.Business.Mutations;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Reactors.Base;
using Ozds.Jobs.Manager.Abstractions;

namespace Ozds.Business.Reactors.Implementations;

public class JobsTokenCleanupJobReactor(IServiceProvider serviceProvider)
  : Reactor<
    JobsArchivalJobEventArgs,
    IJobsArchivalJobSubscriber,
    JobsTokenCleanupJobHandler
  >(serviceProvider) { }

public class JobsTokenCleanupJobHandler(
  TokenMutations mutations,
  IArchivalJobManager manager,
  ILogger<JobsTokenCleanupJobHandler> logger
) : Handler<JobsArchivalJobEventArgs>
{
  public override Task AfterStartAsync(CancellationToken cancellationToken)
  {
    return manager.EnsureDailyTokenCleanupJob(cancellationToken);
  }

  public override async Task Handle(
    JobsArchivalJobEventArgs eventArgs,
    CancellationToken cancellationToken
  )
  {
    if (eventArgs.Kind != JobsArchivalJobKind.DailyTokenCleanup)
    {
      return;
    }

    var deleted = await mutations.DeleteExpired(cancellationToken);

    logger.LogInformation("Deleted tokens: {Count}", deleted);
  }
}
