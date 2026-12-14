using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Ozds.Business.Models;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Data.Entities;
using Ozds.Server.Extensions;

namespace Ozds.Server.Controllers.App;

[Route("app/auth/external")]
public class AppExternalAuthController(
  SignInManager<OzdsAccount> signInManager, // TODO: we should create Business manager since it collapses a lot of logic and lowers coupling
  UserManager<OzdsAccount> userManager,
  ExternalLoginMutations externalLoginMutations,
  IAccountPublisher accountPublisher
) : Controller
{
  [HttpPost]
  [Route("link")]
  [Authorize]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Link(
    [FromForm] string provider,
    [FromForm] string returnUrl = "/"
  )
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

    if (userManager.GetUserId(User) is not { Length: > 0 } accountId)
    {
      return Forbid();
    }

    var properties = signInManager.ConfigureExternalAuthenticationProperties(
      provider,
      Url.Action(nameof(LinkCallback), new { returnUrl })!,
      accountId
    );

    return Challenge(properties, provider);
  }

  [HttpGet]
  [Route("link-callback")]
  [Authorize]
  public async Task<IActionResult> LinkCallback(
    CancellationToken cancellationToken,
    [FromQuery] string returnUrl = "/",
    [FromQuery] string? remoteError = null
  )
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    if (userManager.GetUserId(User) is not { Length: > 0 } accountId)
    {
      return Forbid();
    }

    if (remoteError is { Length: > 0 })
    {
      return Back(returnUrl, error: "The provider reported an error.");
    }

    var info = await signInManager.GetExternalLoginInfoAsync(accountId);

    await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

    if (info is null)
    {
      return Back(
        returnUrl,
        error: "Could not read the external login information."
      );
    }

    var result = await externalLoginMutations.Link(
      accountId,
      info,
      cancellationToken
    );

    if (!result.Succeeded)
    {
      return Back(returnUrl, error: Describe(result));
    }

    if (await userManager.FindByIdAsync(accountId) is { } account)
    {
      await signInManager.RefreshSignInAsync(account);
    }

    Publish(
      AccountEventKind.ExternalLoginLinked,
      accountId,
      info.LoginProvider
    );

    return Back(
      returnUrl,
      status: $"{info.ProviderDisplayName ?? info.LoginProvider} linked."
    );
  }

  [HttpPost]
  [Route("unlink")]
  [Authorize]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Unlink(
    [FromForm] string provider,
    [FromForm] string providerKey,
    CancellationToken cancellationToken,
    [FromForm] string returnUrl = "/"
  )
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    if (userManager.GetUserId(User) is not { Length: > 0 } accountId)
    {
      return Forbid();
    }

    var result = await externalLoginMutations.Unlink(
      accountId,
      provider,
      providerKey,
      cancellationToken
    );

    if (!result.Succeeded)
    {
      return Back(returnUrl, error: Describe(result));
    }

    if (await userManager.FindByIdAsync(accountId) is { } account)
    {
      await signInManager.RefreshSignInAsync(account);
    }

    Publish(AccountEventKind.ExternalLoginUnlinked, accountId, provider);

    return Back(returnUrl, status: $"{provider} unlinked.");
  }

  [HttpPost]
  [Route("login")]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Login(
    [FromForm] string provider,
    [FromQuery] string returnUrl = "/"
  )
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

    var properties = signInManager.ConfigureExternalAuthenticationProperties(
      provider,
      Url.Action(nameof(LoginCallback), new { returnUrl })!
    );

    return Challenge(properties, provider);
  }

  [HttpGet]
  [Route("login-callback")]
  public async Task<IActionResult> LoginCallback(
    [FromQuery] string returnUrl = "/",
    [FromQuery] string? remoteError = null
  )
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    if (remoteError is { Length: > 0 })
    {
      return RedirectToLogin(
        returnUrl,
        HttpContext.Translate("-auth-external-provider-error-")
      );
    }

    var info = await signInManager.GetExternalLoginInfoAsync();
    if (info is null)
    {
      return RedirectToLogin(
        returnUrl,
        HttpContext.Translate("-auth-external-login-unreadable-")
      );
    }

    var result = await signInManager.ExternalLoginSignInAsync(
      info.LoginProvider,
      info.ProviderKey,
      isPersistent: true,
      bypassTwoFactor: true
    );

    if (result.Succeeded)
    {
      var account = await userManager.FindByLoginAsync(
        info.LoginProvider,
        info.ProviderKey
      );

      Publish(
        AccountEventKind.ExternalSignInSucceeded,
        account?.Id,
        info.LoginProvider
      );

      return LocalRedirect(returnUrl);
    }

    await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

    Publish(
      result.IsLockedOut
        ? AccountEventKind.SignInLockedOut
        : AccountEventKind.ExternalSignInFailed,
      null,
      info.LoginProvider
    );

    return RedirectToLogin(
      returnUrl,
      result.IsLockedOut
        ? HttpContext.Translate("-auth-external-locked-out-")
        : HttpContext.Translate(
          "-auth-external-not-linked-",
          info.ProviderDisplayName ?? info.LoginProvider
        )
    );
  }

  private void Publish(
    AccountEventKind kind,
    string? accountId,
    string? provider
  )
  {
    accountPublisher.Publish(
      new AccountEventArgs
      {
        Kind = kind,
        AccountId = accountId,
        Provider = provider,
        RemoteIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
      }
    );
  }

  private static string Describe(AccountResultModel result)
  {
    return string.Join(
      " ",
      result.Errors.Select(error => error.Kind.ToMessage()).Distinct()
    );
  }

  private IActionResult Back(
    string returnUrl,
    string? status = null,
    string? error = null
  )
  {
    var parameters = new Dictionary<string, string?>();

    if (status is { Length: > 0 })
    {
      parameters["linkStatus"] = status;
    }

    if (error is { Length: > 0 })
    {
      parameters["linkError"] = error;
    }

    return LocalRedirect(QueryHelpers.AddQueryString(returnUrl, parameters));
  }

  private IActionResult RedirectToLogin(string returnUrl, string error)
  {
    TempData[AppAuthRoutes.ErrorTempDataKey] = error;

    return Redirect(
      $"{AppAuthRoutes.LoginPath}?returnUrl={Uri.EscapeDataString(returnUrl)}"
    );
  }
}
