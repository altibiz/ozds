using System.Net;
using Microsoft.Extensions.Options;
using Ozds.Assets.Queries.Abstractions;
using Ozds.Business.Extensions;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Options;
using Ozds.Business.Queries;
using Ozds.Business.Reactors.Base;
using Ozds.Email.Sender.Abstractions;

namespace Ozds.Business.Reactors.Implementations;

public class PasswordResetRequestedReactor(IServiceProvider serviceProvider)
  : Reactor<
    PasswordResetRequestedEventArgs,
    IPasswordResetRequestedSubscriber,
    PasswordResetRequestedHandler
  >(serviceProvider) { }

public class PasswordResetRequestedHandler(
  PasswordMutations passwordMutations,
  IEmailSender sender,
  IAssetQueries assetQueries,
  LocalizationQueries localizationQueries,
  IOptions<OzdsBusinessOptions> options
) : Handler<PasswordResetRequestedEventArgs>
{
  public const string ConfirmPath = "app/auth/password-reset/confirm";

  public const string TokenQueryParameter = "token";

  private const string ResetTemplateName = "password-reset";

  private const string SetTemplateName = "password-set";

  private const string ResetUrlPlaceholder = "{{ResetUrl}}";

  private const string BaseUrlPlaceholder = "{{BaseUrl}}";

  public override async Task Handle(
    PasswordResetRequestedEventArgs eventArgs,
    CancellationToken cancellationToken
  )
  {
    if (
      await passwordMutations.IssueReset(
        eventArgs.Email,
        eventArgs.RemoteIpAddress,
        cancellationToken
      )
      is not { } request
    )
    {
      return;
    }

    var baseUrl = BaseUrl();
    var culture =
      localizationQueries.SupportedCulture(eventArgs.Culture)
      ?? localizationQueries.DefaultCulture;

    var content = localizationQueries
      .Localize(assetQueries.LoadEmailHtml(TemplateName(request.Kind)), culture)
      .Replace(
        BaseUrlPlaceholder,
        WebUtility.HtmlEncode(baseUrl),
        StringComparison.Ordinal
      )
      .Replace(
        ResetUrlPlaceholder,
        WebUtility.HtmlEncode(CreateResetUrl(baseUrl, request.Token)),
        StringComparison.Ordinal
      );

    await sender.SendAsync(
      new EmailMessage(
        string.Empty,
        request.Email,
        $"[{nameof(Ozds)}]: {localizationQueries.Translate(culture, SubjectKey(request.Kind))}",
        content
      )
    );
  }

  private static string TemplateName(PasswordResetKindModel kind)
  {
    return kind switch
    {
      PasswordResetKindModel.Reset => ResetTemplateName,
      PasswordResetKindModel.Set => SetTemplateName,
      _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
  }

  private static string SubjectKey(PasswordResetKindModel kind)
  {
    return kind switch
    {
      PasswordResetKindModel.Reset => "-email-password-reset-subject-",
      PasswordResetKindModel.Set => "-email-password-set-subject-",
      _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
  }

  private string BaseUrl()
  {
    var baseUrl = options.Value.BaseUrl;
    if (string.IsNullOrWhiteSpace(baseUrl))
    {
      throw new InvalidOperationException(
        "Ozds:Business:BaseUrl must be configured to send password reset emails."
      );
    }

    return baseUrl.TrimEnd('/');
  }

  private static string CreateResetUrl(string baseUrl, string token)
  {
    return $"{baseUrl}/{ConfirmPath}"
      + $"?{TokenQueryParameter}={Uri.EscapeDataString(token)}";
  }
}
