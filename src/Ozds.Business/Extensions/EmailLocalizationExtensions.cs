using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Ozds.Business.Queries;

namespace Ozds.Business.Extensions;

public static partial class EmailLocalizationExtensions
{
  public static string Localize(
    this LocalizationQueries localization,
    string html,
    CultureInfo culture
  )
  {
    return TranslationToken()
      .Replace(
        html.Replace(
          "{{lang}}",
          localization.CultureToId(culture),
          StringComparison.Ordinal
        ),
        match =>
          WebUtility.HtmlEncode(
            localization.Translate(culture, match.Groups[1].Value)
          )
      );
  }

  [GeneratedRegex(@"\{\{t:([^}]+)\}\}")]
  private static partial Regex TranslationToken();
}
