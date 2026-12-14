using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Ozds.Data.Entities;
using Ozds.Users.Extensions;
using Ozds.Users.Options;
using DataTrackableQueries = Ozds.Data.Queries.TrackableQueries;
using UserAccountMutations = Ozds.Users.Mutations.UserAccountMutations;
using UserAccountQueries = Ozds.Users.Queries.UserAccountQueries;

namespace Ozds.Business.Services;

public class AccountSeedService(
  IServiceProvider serviceProvider,
  IHostEnvironment environment,
  IOptions<OzdsUsersOptions> options,
  ILogger<AccountSeedService> logger
) : IHostedService
{
  private static readonly (
    string RepresentativeId,
    string Email,
    string Password
  )[] Seeds =
  [
    ("operator", "operator@dev.com", "Operator123!"),
    ("location", "location@dev.com", "Location123!"),
    ("network-user", "network-user@dev.com", "NetworkUser123!"),
  ];

  public async Task StartAsync(CancellationToken cancellationToken)
  {
    if (
      !environment.IsDevelopment()
      || !options.Value.WithAuth
      || !options.Value.SeedOnStartup
    )
    {
      return;
    }

    await using var scope = serviceProvider
      .GetRequiredService<IServiceScopeFactory>()
      .CreateSystemScope();

    var trackableQueries =
      scope.ServiceProvider.GetRequiredService<DataTrackableQueries>();
    var accountQueries =
      scope.ServiceProvider.GetRequiredService<UserAccountQueries>();
    var accountMutations =
      scope.ServiceProvider.GetRequiredService<UserAccountMutations>();

    foreach (var (representativeId, email, password) in Seeds)
    {
      var representative =
        await trackableQueries.ReadById<RepresentativeEntity>(
          representativeId,
          cancellationToken
        );
      if (representative is null)
      {
        logger.LogWarning(
          "No representative '{RepresentativeId}' to issue a seed account to",
          representativeId
        );
        continue;
      }

      var existing = await accountQueries.ReadAccountById(
        representativeId,
        cancellationToken
      );
      if (existing is not null)
      {
        logger.LogDebug(
          "Representative '{RepresentativeId}' already has an account",
          representativeId
        );
        continue;
      }

      var result = await accountMutations.CreateAccount(
        new OzdsAccount
        {
          Id = representativeId,
          UserName = email,
          Email = email,
        },
        password,
        cancellationToken
      );

      if (!result.Succeeded)
      {
        logger.LogError(
          "Failed seeding account for representative '{RepresentativeId}': {Errors}",
          representativeId,
          string.Join(
            ", ",
            result.Errors.Select(error => $"{error.Code}: {error.Description}")
          )
        );
        continue;
      }

      logger.LogInformation(
        "Seeded account for representative '{RepresentativeId}'",
        representativeId
      );
    }
  }

  public Task StopAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }
}
