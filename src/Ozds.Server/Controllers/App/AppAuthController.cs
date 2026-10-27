using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Data.Entities;
using Ozds.Server.RateLimiting;

namespace Ozds.Server.Controllers.App;

[Route("app/auth")]
public class AppAuthController(
  SignInManager<OzdsAccount> signInManager,
  UserManager<OzdsAccount> userManager,
  IPasswordHasher<OzdsAccount> passwordHasher,
  IAccountPublisher accountPublisher
) : Controller
{
  private const string FailureMessage =
    "Invalid email address or password. After several failed attempts an "
    + "account is locked for 15 minutes.";

  private static readonly string DummyPasswordHash =
    new PasswordHasher<OzdsAccount>().HashPassword(
      new OzdsAccount(),
      Guid.NewGuid().ToString()
    );

  [HttpGet]
  [Route("login")]
  public async Task<IActionResult> Login([FromQuery] string returnUrl = "/")
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    if (User.Identity?.IsAuthenticated == true)
    {
      if (await signInManager.ValidateSecurityStampAsync(User) is not null)
      {
        return LocalRedirect(returnUrl);
      }

      await signInManager.SignOutAsync();
    }

    ViewData["Error"] = TempData["Error"] as string;
    await PopulateLoginView(returnUrl);
    return View();
  }

  [HttpPost]
  [Route("login")]
  [ValidateAntiForgeryToken]
  [EnableRateLimiting(LoginRateLimiterPolicy.Name)]
  public async Task<IActionResult> Login(
    [FromForm] string email,
    [FromForm] string password,
    [FromForm] bool rememberMe = false,
    [FromQuery] string returnUrl = "/"
  )
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    if (await userManager.FindByEmailAsync(email) is not { } account)
    {
      _ = passwordHasher.VerifyHashedPassword(
        new OzdsAccount(),
        DummyPasswordHash,
        password
      );

      Publish(AccountEventKind.SignInFailed, email);

      return await Failed(returnUrl);
    }

    var result = await signInManager.PasswordSignInAsync(
      account,
      password,
      isPersistent: rememberMe,
      lockoutOnFailure: true
    );

    if (result.Succeeded)
    {
      Publish(AccountEventKind.SignInSucceeded, email, account.Id);

      return LocalRedirect(returnUrl);
    }

    Publish(
      result.IsLockedOut
        ? AccountEventKind.SignInLockedOut
        : AccountEventKind.SignInFailed,
      email,
      account.Id
    );

    return await Failed(returnUrl);
  }

  private void Publish(
    AccountEventKind kind,
    string? email = null,
    string? accountId = null
  )
  {
    accountPublisher.Publish(
      new AccountEventArgs
      {
        Kind = kind,
        AccountId = accountId,
        Email = email,
        RemoteIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
      }
    );
  }

  private async Task<IActionResult> Failed(string returnUrl)
  {
    ViewData["Error"] = FailureMessage;
    await PopulateLoginView(returnUrl);
    return View("Login");
  }

  private async Task PopulateLoginView(string returnUrl)
  {
    ViewData["ReturnUrl"] = returnUrl;
    ViewData["Providers"] = (
      await signInManager.GetExternalAuthenticationSchemesAsync()
    ).ToList();
  }

  [HttpPost]
  [Route("logout")]
  [Authorize]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Logout([FromQuery] string returnUrl = "/")
  {
    if (!Url.IsLocalUrl(returnUrl))
    {
      returnUrl = "/";
    }

    var accountId = userManager.GetUserId(User);

    await signInManager.SignOutAsync();

    Publish(AccountEventKind.SignedOut, accountId: accountId);

    return LocalRedirect(returnUrl);
  }

  [HttpGet]
  [Route("access-denied")]
  public IActionResult AccessDenied()
  {
    return LocalRedirect(
      $"/app/{AppIndexController.LocalStorageCulture}/access-denied"
    );
  }
}
