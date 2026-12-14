using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Ozds.Users.Testing;

public class StubExternalOptions : AuthenticationSchemeOptions
{
  public string ProviderKey { get; set; } = "stub-provider-key";
  public string Email { get; set; } = "stub@dev.com";
}

public class StubExternalHandler(
  IOptionsMonitor<StubExternalOptions> options,
  ILoggerFactory logger,
  UrlEncoder encoder
) : AuthenticationHandler<StubExternalOptions>(options, logger, encoder)
{
  public const string SchemeName = "Stub";

  protected override Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    return Task.FromResult(AuthenticateResult.NoResult());
  }

  protected override async Task HandleChallengeAsync(
    AuthenticationProperties properties
  )
  {
    var identity = new ClaimsIdentity(SchemeName);
    identity.AddClaim(
      new Claim(ClaimTypes.NameIdentifier, Options.ProviderKey)
    );
    identity.AddClaim(new Claim(ClaimTypes.Email, Options.Email));

    await Context.SignInAsync(
      IdentityConstants.ExternalScheme,
      new ClaimsPrincipal(identity),
      properties
    );

    Context.Response.Redirect(properties.RedirectUri ?? "/");
  }
}
