using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Ozds.Business.Models;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations;
using Ozds.Business.Queries;
using Ozds.Business.Reactors.Implementations;
using Ozds.Server.Extensions;
using Ozds.Server.RateLimiting;

namespace Ozds.Server.Controllers.App;

[Route("app/auth/password-reset")]
public class AppPasswordResetController(
  PasswordMutations passwordMutations,
  PasswordQueries passwordQueries,
  IOptions<IdentityOptions> identityOptions
) : Controller
{
  private const string EmailFormField =
    PasswordResetRequestRateLimiterPolicy.EmailFormField;

  private const string TokenQueryParameter =
    PasswordResetRequestedHandler.TokenQueryParameter;

  [HttpPost]
  [Route("")]
  [ValidateAntiForgeryToken]
  [EnableRateLimiting(PasswordResetRequestRateLimiterPolicy.Name)]
  public IActionResult RequestPasswordReset(
    [FromForm(Name = EmailFormField)] string? email = null
  )
  {
    var result = passwordMutations.RequestReset(
      email ?? string.Empty,
      RemoteIpAddress(),
      HttpContext.AuthCultureId()
    );

    if (result.Succeeded)
    {
      TempData[AppAuthRoutes.InfoTempDataKey] = HttpContext.Translate(
        "-auth-password-reset-requested-"
      );
    }
    else
    {
      TempData[AppAuthRoutes.ResetErrorTempDataKey] = Describe(result);
    }

    return LocalRedirect(AppAuthRoutes.LoginPath);
  }

  [HttpGet]
  [Route("/" + PasswordResetRequestedHandler.ConfirmPath)]
  [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
  public async Task<IActionResult> PasswordReset(
    [FromQuery(Name = TokenQueryParameter)] string? token = null
  )
  {
    if (
      string.IsNullOrWhiteSpace(token)
      || !await passwordQueries.IsResetTokenValid(
        token,
        HttpContext.RequestAborted
      )
    )
    {
      return InvalidPasswordResetLink();
    }

    return PasswordResetView(token);
  }

  [HttpPost]
  [Route("/" + PasswordResetRequestedHandler.ConfirmPath)]
  [ValidateAntiForgeryToken]
  [EnableRateLimiting(PasswordResetSubmitRateLimiterPolicy.Name)]
  [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
  public async Task<IActionResult> PasswordReset(
    CancellationToken cancellationToken,
    [FromForm] string? token = null,
    [FromForm] string? password = null,
    [FromForm] string? confirmPassword = null
  )
  {
    if (string.IsNullOrWhiteSpace(token))
    {
      return InvalidPasswordResetLink();
    }

    if (string.IsNullOrEmpty(password))
    {
      return PasswordResetView(
        token,
        HttpContext.Translate("-auth-password-required-")
      );
    }

    if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
    {
      return PasswordResetView(
        token,
        HttpContext.Translate(
          AccountErrorKindModel.PasswordsDoNotMatch.ToMessage()
        )
      );
    }

    var result = await passwordMutations.Reset(
      token,
      password,
      RemoteIpAddress(),
      HttpContext.AuthCultureId(),
      cancellationToken
    );

    if (result.Succeeded)
    {
      TempData[AppAuthRoutes.InfoTempDataKey] = HttpContext.Translate(
        "-auth-password-reset-completed-"
      );
      return LocalRedirect(AppAuthRoutes.LoginPath);
    }

    if (
      result.Errors.Any(error =>
        error.Kind == AccountErrorKindModel.InvalidToken
      )
    )
    {
      return InvalidPasswordResetLink();
    }

    return PasswordResetView(token, Describe(result));
  }

  private string? RemoteIpAddress()
  {
    return HttpContext.Connection.RemoteIpAddress?.ToString();
  }

  private ViewResult PasswordResetView(string token, string? error = null)
  {
    ViewData["Token"] = token;
    ViewData["Error"] = error;
    ViewData["PasswordRequirements"] = DescribePasswordRequirements();
    return View(nameof(PasswordReset));
  }

  private LocalRedirectResult InvalidPasswordResetLink()
  {
    TempData[AppAuthRoutes.ResetErrorTempDataKey] = HttpContext.Translate(
      "-auth-password-reset-invalid-link-"
    );
    return LocalRedirect(AppAuthRoutes.LoginPath);
  }

  private string DescribePasswordRequirements()
  {
    var options = identityOptions.Value.Password;
    var characters = new List<string>();

    if (options.RequireUppercase)
    {
      characters.Add(
        HttpContext.Translate("-auth-password-requirement-uppercase-")
      );
    }

    if (options.RequireLowercase)
    {
      characters.Add(
        HttpContext.Translate("-auth-password-requirement-lowercase-")
      );
    }

    if (options.RequireDigit)
    {
      characters.Add(
        HttpContext.Translate("-auth-password-requirement-digit-")
      );
    }

    if (options.RequireNonAlphanumeric)
    {
      characters.Add(
        HttpContext.Translate("-auth-password-requirement-symbol-")
      );
    }

    var length = HttpContext.Translate(
      "-auth-password-requirement-length-",
      options.RequiredLength
    );

    return characters.Count switch
    {
      0 => $"{length}.",
      1 => HttpContext.Translate(
        "-auth-password-requirements-one-",
        length,
        characters[0]
      ),
      _ => HttpContext.Translate(
        "-auth-password-requirements-many-",
        length,
        string.Join(", ", characters.Take(characters.Count - 1)),
        characters[^1]
      ),
    };
  }

  private string Describe(AccountResultModel result)
  {
    return string.Join(
      " ",
      result
        .Errors.Select(error => HttpContext.Translate(error.Kind.ToMessage()))
        .Distinct()
    );
  }
}
