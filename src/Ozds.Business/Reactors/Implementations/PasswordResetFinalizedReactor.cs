using System.Net;
using Microsoft.Extensions.Options;
using Ozds.Assets.Queries.Abstractions;
using Ozds.Business.Extensions;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Options;
using Ozds.Business.Queries;
using Ozds.Business.Reactors.Base;
using Ozds.Email.Sender.Abstractions;

namespace Ozds.Business.Reactors.Implementations;

public class PasswordResetFinalizedReactor(IServiceProvider serviceProvider)
  : Reactor<
    PasswordResetFinalizedEventArgs,
    IPasswordResetFinalizedSubscriber,
    PasswordResetFinalizedHandler
  >(serviceProvider) { }

public class PasswordResetFinalizedHandler(
  IEmailSender sender,
  IAssetQueries assetQueries,
  RepresentativeQueries representativeQueries,
  LocalizationQueries localizationQueries,
  IOptions<OzdsBusinessOptions> options
) : Handler<PasswordResetFinalizedEventArgs>
{
  private const string TemplateName = "password-updated";

  private const string UserNamePlaceholder = "{{UserName}}";

  private const string BaseUrlPlaceholder = "{{BaseUrl}}";

  public override async Task Handle(
    PasswordResetFinalizedEventArgs eventArgs,
    CancellationToken cancellationToken
  )
  {
    if (
      await representativeQueries.ReadAccountById(
        eventArgs.AccountId,
        cancellationToken
      )
      is not { Email: { Length: > 0 } email }
    )
    {
      return;
    }

    var culture =
      localizationQueries.SupportedCulture(eventArgs.Culture)
      ?? localizationQueries.DefaultCulture;

    await sender.SendAsync(
      new EmailMessage(
        string.Empty,
        email,
        $"[{nameof(Ozds)}]: {localizationQueries.Translate(culture, "-email-password-updated-subject-")}",
        localizationQueries
          .Localize(assetQueries.LoadEmailHtml(TemplateName), culture)
          .Replace(
            BaseUrlPlaceholder,
            WebUtility.HtmlEncode(options.Value.BaseUrl.TrimEnd('/')),
            StringComparison.Ordinal
          )
          .Replace(
            UserNamePlaceholder,
            WebUtility.HtmlEncode(email),
            StringComparison.Ordinal
          )
      )
    );
  }
}
