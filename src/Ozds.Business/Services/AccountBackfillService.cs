using Microsoft.Extensions.Options;
using Ozds.Data.Entities;
using Ozds.Users.Extensions;
using Ozds.Users.Options;
using UserAccountMutations = Ozds.Users.Mutations.UserAccountMutations;
using UserAccountQueries = Ozds.Users.Queries.UserAccountQueries;

namespace Ozds.Business.Services;

public class AccountBackfillService(
  IServiceProvider serviceProvider,
  IOptions<OzdsUsersOptions> options,
  ILogger<AccountBackfillService> logger
) : IHostedService
{
  public async Task StartAsync(CancellationToken cancellationToken)
  {
    if (!options.Value.WithAuth)
    {
      return;
    }

    await using var scope = serviceProvider
      .GetRequiredService<IServiceScopeFactory>()
      .CreateSystemScope();

    var accountQueries =
      scope.ServiceProvider.GetRequiredService<UserAccountQueries>();
    var accountMutations =
      scope.ServiceProvider.GetRequiredService<UserAccountMutations>();

    var representatives =
      await accountQueries.ReadRepresentativesWithoutAccount(cancellationToken);
    if (representatives.Count == 0)
    {
      return;
    }

    var created = 0;
    foreach (var (representativeId, email) in representatives)
    {
      if (string.IsNullOrWhiteSpace(email))
      {
        logger.LogError(
          "No account created for representative '{RepresentativeId}': the representative has no email",
          representativeId
        );
        continue;
      }

      var trimmedEmail = email.Trim();
      var result = await accountMutations.CreateAccount(
        new OzdsAccount
        {
          Id = representativeId,
          UserName = trimmedEmail,
          Email = trimmedEmail,
        },
        null,
        cancellationToken
      );

      if (!result.Succeeded)
      {
        logger.LogError(
          "No account created for representative '{RepresentativeId}': {Errors}",
          representativeId,
          string.Join(
            ", ",
            result.Errors.Select(error => $"{error.Code}: {error.Description}")
          )
        );
        continue;
      }

      created++;
    }

    logger.Log(
      created == representatives.Count
        ? LogLevel.Information
        : LogLevel.Warning,
      "Created accounts for {Created} of {Total} representatives without one",
      created,
      representatives.Count
    );
  }

  public Task StopAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }
}
