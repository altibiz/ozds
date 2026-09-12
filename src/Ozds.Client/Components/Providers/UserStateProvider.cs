using Microsoft.AspNetCore.Components;
using Ozds.Business.Queries;
using Ozds.Client.Components.Base;
using Ozds.Client.State;

namespace Ozds.Client.Components.Providers;

public partial class UserStateProvider : OzdsComponentBase
{
  [Parameter]
  public string LogoutToken { get; set; } = default!;

  [Parameter]
  public RenderFragment ChildContent { get; set; } = default!;

  [Inject]
  private ILogger<UserStateProvider> Logger { get; set; } = default!;

  private async Task<UserState?> LoadAsync()
  {
    var representativeQueries =
      ScopedServices.GetRequiredService<RepresentativeQueries>();

    var accountId = await representativeQueries.ReadAuthenticatedAccountId(
      CancellationToken
    );
    if (accountId is null)
    {
      return default;
    }

    var account = await representativeQueries.ReadAccountById(
      accountId,
      CancellationToken
    );
    if (account is null)
    {
      Logger.LogWarning(
        "Account '{AccountId}' not found in account store.",
        accountId
      );
      return default;
    }

    var state = new UserState(LogoutToken, account);

    return state;
  }
}
