using MudBlazor;

namespace Ozds.Client.Components.ExternalAuth;

public static class ExternalProviderIcons
{
  public const string MicrosoftLogo = """
    <rect x="2.5" y="2.5" width="9" height="9" fill="#f25022"/>
    <rect x="12.5" y="2.5" width="9" height="9" fill="#7fba00"/>
    <rect x="2.5" y="12.5" width="9" height="9" fill="#00a4ef"/>
    <rect x="12.5" y="12.5" width="9" height="9" fill="#ffb900"/>
    """;

  public static string For(string provider)
  {
    return provider.ToLowerInvariant() switch
    {
      "microsoft" => MicrosoftLogo,
      "github" => Icons.Custom.Brands.GitHub,
      "stub" => Icons.Material.Filled.Science,
      "linkedin" => Icons.Custom.Brands.LinkedIn,
      _ => Icons.Material.Filled.AccountCircle,
    };
  }
}
