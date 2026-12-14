using System.Text.Json;
using Ozds.Business.Activation;
using Ozds.Business.Extensions;
using Ozds.Business.Models;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations;
using Ozds.Business.Queries;
using Ozds.Business.Reactors.Abstractions;
using Ozds.Users.Extensions;

namespace Ozds.Business.Reactors.Implementations;

public class LifecycleReactor(
  IServiceProvider serviceProvider,
  ClockQueries clock
) : BackgroundService, IReactor
{
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    var lifetime =
      serviceProvider.GetRequiredService<IHostApplicationLifetime>();
    if (!await lifetime.WaitForAppStartup(stoppingToken))
    {
      return;
    }

    var factory = serviceProvider.GetRequiredService<IServiceScopeFactory>();

    {
      await using var scope = factory.CreateSystemScope();
      try
      {
        var mutations =
          scope.ServiceProvider.GetRequiredService<ModelMutations>();
        var activator =
          scope.ServiceProvider.GetRequiredService<ModelActivator>();
        var content = new StartupEventContent();
        var @event = CreateEvent(content, activator);
        await mutations.Create(@event, stoppingToken);
      }
      catch (Exception ex)
      {
        var logger = scope.ServiceProvider.GetRequiredService<
          ILogger<LifecycleReactor>
        >();
        logger.LogError(ex, "Failed to create startup event");
      }
    }

    await Task.Delay(Timeout.Infinite, stoppingToken);

    {
      await using var scope = factory.CreateSystemScope();
      try
      {
        var mutations =
          scope.ServiceProvider.GetRequiredService<ModelMutations>();
        var activator =
          scope.ServiceProvider.GetRequiredService<ModelActivator>();
        var content = new ShutdownEventContent();
        var @event = CreateEvent(content, activator);
        await mutations.Create(@event, stoppingToken);
      }
      catch (Exception ex)
      {
        var logger = scope.ServiceProvider.GetRequiredService<
          ILogger<LifecycleReactor>
        >();
        logger.LogError(ex, "Failed to create shutdown event");
      }
    }
  }

  private SystemEventModel CreateEvent(
    LifecycleEventContent content,
    ModelActivator activator
  )
  {
    var now = clock.Timestamp();

    var @event = activator.Activate<SystemEventModel>();
    @event.Title = content.Message;
    @event.Timestamp = now;
    @event.Content = JsonSerializer.SerializeToDocument(content);
    @event.Level = LevelModel.Information;
    @event.Categories = new List<CategoryModel>
    {
      CategoryModel.All,
      CategoryModel.Lifecycle,
    };
    return @event;
  }

  private record LifecycleEventContent(string Message);

  private sealed record ShutdownEventContent()
    : LifecycleEventContent("Shutdown");

  private sealed record StartupEventContent()
    : LifecycleEventContent("Startup");
}
