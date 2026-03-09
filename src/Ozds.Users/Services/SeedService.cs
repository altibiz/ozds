using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Ozds.Users.Entities;
using Ozds.Users.Options;

namespace Ozds.Users.Services;

public class SeedService(
  IServiceProvider serviceProvider,
  IHostEnvironment environment,
  IOptions<OzdsUsersOptions> options,
  ILogger<SeedService> logger
) : IHostedService
{
  public async Task StartAsync(CancellationToken cancellationToken)
  {
    if (!environment.IsDevelopment())
    {
      return;
    }

    if (!options.Value.WithAuth)
    {
      return;
    }

    if (!options.Value.SeedOnStartup)
    {
      return;
    }

    await using var scope = serviceProvider.CreateAsyncScope();

    var userManager = scope.ServiceProvider.GetRequiredService<
      UserManager<OzdsUser>
    >();

    await SeedUser(
      userManager,
      new OzdsUser
      {
        Id = "operator",
        UserName = "operator",
        Email = "operator@dev.com",
        DisplayName = "Operator",
      },
      "Operator123!"
    );
  }

  public Task StopAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }

  private async Task SeedUser(
    UserManager<OzdsUser> userManager,
    OzdsUser user,
    string password
  )
  {
    var existing = await userManager.FindByIdAsync(user.Id);
    if (existing is not null)
    {
      logger.LogDebug("Seed user '{UserId}' already exists", user.Id);
      return;
    }

    var result = await userManager.CreateAsync(user, password);
    if (result.Succeeded)
    {
      logger.LogInformation(
        "Seeded user '{UserId}' ({Email})",
        user.Id,
        user.Email
      );
    }
    else
    {
      var errors = string.Join(", ", result.Errors.Select(e => e.Description));
      logger.LogError(
        "Failed to seed user '{UserId}': {Errors}",
        user.Id,
        errors
      );
    }
  }
}
