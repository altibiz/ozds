using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using MudBlazor;
using Ozds.Business.Queries;
using Ozds.Client.Components.Base;
using Ozds.Client.State;

namespace Ozds.Client.Components.ExternalAuth;

public partial class ExternalLogins : OzdsComponentBase
{
  [CascadingParameter]
  private UserState UserState { get; set; } = default!;

  [Inject]
  private NavigationManager Navigation { get; set; } = default!;

  [Inject]
  private IAuthenticationSchemeProvider Schemes { get; set; } = default!;

  private List<UserLoginInfo>? Logins { get; set; }

  private List<AuthenticationScheme> Providers { get; set; } = [];

  private bool HasPassword { get; set; }

  private string? Status { get; set; }

  private string? Error { get; set; }

  private string ReturnUrl
  {
    get { return new Uri(Navigation.Uri).AbsolutePath; }
  }

  private bool CanUnlink
  {
    get { return HasPassword || Logins?.Count > 1; }
  }

  private bool IsOnlySignInMethod
  {
    get { return !HasPassword && Logins is { Count: 1 }; }
  }

  private string UnlinkBlockedHint
  {
    get
    {
      return Translate(
        "Set a password or link another provider before unlinking your only sign-in method"
      );
    }
  }

  private string UnavailableProviderHint
  {
    get { return Translate("This provider is not configured on this server"); }
  }

  private IEnumerable<AuthenticationScheme> LinkableProviders
  {
    get
    {
      return Providers.Where(provider =>
        Logins?.Any(login => login.LoginProvider == provider.Name) is not true
      );
    }
  }

  protected override void OnParametersSet()
  {
    var query = QueryHelpers.ParseQuery(new Uri(Navigation.Uri).Query);

    Status = query.TryGetValue("linkStatus", out var status)
    ? status.ToString()
    : null;

    Error = query.TryGetValue("linkError", out var error)
      ? error.ToString()
      : null;
  }

  protected override async Task OnInitializedAsync()
  {
    Providers =
    [
      .. (await Schemes.GetAllSchemesAsync()).Where(scheme =>
        !string.IsNullOrEmpty(scheme.DisplayName)
      ),
    ];

    var queries = ScopedServices.GetRequiredService<ExternalLoginQueries>();

    Logins = await queries.ReadLoginsByAccountId(
      UserState.Account.Id,
      CancellationToken
    );

    HasPassword = await queries.HasPassword(
      UserState.Account.Id,
      CancellationToken
    );
  }

  private static string ProviderIcon(string provider)
  {
    return provider.ToLowerInvariant() switch
    {
      "microsoft" => Icons.Custom.Brands.Microsoft,
      "github" => Icons.Custom.Brands.GitHub,
      "stub" => Icons.Material.Filled.Science,
      "linkedin" => Icons.Custom.Brands.LinkedIn,
      _ => Icons.Material.Filled.AccountCircle,
    };
  }

  private string ProviderTitle(UserLoginInfo login)
  {
    if (login.ProviderDisplayName is { Length: > 0 } displayName)
    {
      return displayName;
    }

    var scheme = Providers.FirstOrDefault(provider =>
      provider.Name == login.LoginProvider
    );

    return scheme?.DisplayName ?? login.LoginProvider;
  }

  private string ProviderDetails(UserLoginInfo login)
  {
    var identifier =
      $"{Translate("Provider account")} {ShortKey(login.ProviderKey)}";

    return login.LoginProvider == ProviderTitle(login)
      ? identifier
      : $"{login.LoginProvider} · {identifier}";
  }

  private bool IsProviderAvailable(UserLoginInfo login)
  {
    return Providers.Any(provider => provider.Name == login.LoginProvider);
  }

  private static string ShortKey(string key)
  {
    return key.Length <= 16 ? key : $"{key[..8]}...{key[^4..]}";
  }
}
