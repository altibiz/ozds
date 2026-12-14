using Microsoft.Extensions.Options;

namespace Ozds.Users.Options;

public class OzdsUsersOptions
{
  public bool WithAuth { get; set; } = true;

  public bool SeedOnStartup { get; set; } = true;
}

public sealed record MicrosoftAuthentication(
  string ClientId,
  string ClientSecret,
  string TenantId
);

public class ConfigureOzdsUsersOptions(IConfiguration configuration)
  : IConfigureOptions<OzdsUsersOptions>
{
  public void Configure(OzdsUsersOptions options)
  {
    configuration.GetSection("Ozds:Users").Bind(options);
  }

  public static bool WithAuth(IConfiguration configuration)
  {
    return configuration.GetValue<bool?>("Ozds:Users:WithAuth") ?? true;
  }

  public static MicrosoftAuthentication? Microsoft(IConfiguration configuration)
  {
    var section = configuration.GetSection(
      "Ozds:Users:Authentication:Microsoft"
    );

    return
      section.GetValue<string>("ClientId") is { Length: > 0 } clientId
      && section.GetValue<string>("ClientSecret")
        is { Length: > 0 } clientSecret
      ? new MicrosoftAuthentication(
        clientId,
        clientSecret,
        section.GetValue<string>("TenantId") ?? string.Empty
      )
      : null;
  }
}
