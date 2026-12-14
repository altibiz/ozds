using System.Globalization;
using Ozds.Business.Queries;

namespace Ozds.Server.Extensions;

public static class HttpContextLocalizationExtensions
{
  public const string CultureCookie = "culture";

  public static IReadOnlyList<CultureInfo> AuthCultures(
    this HttpContext httpContext
  )
  {
    return httpContext.Localization().SupportedCultures;
  }

  public static CultureInfo AuthCulture(this HttpContext httpContext)
  {
    var localization = httpContext.Localization();

    var candidates = httpContext
      .Request.GetTypedHeaders()
      .AcceptLanguage.OrderByDescending(language => language.Quality ?? 1)
      .Select(language => language.Value.ToString())
      .Prepend(httpContext.Request.Cookies[CultureCookie]);

    foreach (var candidate in candidates)
    {
      if (localization.SupportedCulture(candidate) is { } match)
      {
        return match;
      }
    }

    return localization.DefaultCulture;
  }

  public static string AuthCultureId(this HttpContext httpContext)
  {
    return httpContext.Localization().CultureToId(httpContext.AuthCulture());
  }

  public static string Translate(this HttpContext httpContext, string text)
  {
    return httpContext
      .Localization()
      .Translate(httpContext.AuthCulture(), text);
  }

  public static string Translate(
    this HttpContext httpContext,
    string text,
    params object[] arguments
  )
  {
    return string.Format(
      httpContext.AuthCulture(),
      httpContext.Translate(text),
      arguments
    );
  }

  private static LocalizationQueries Localization(this HttpContext httpContext)
  {
    return httpContext.RequestServices.GetRequiredService<LocalizationQueries>();
  }
}
