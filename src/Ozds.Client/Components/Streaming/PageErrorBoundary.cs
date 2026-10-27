using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Ozds.Business.Observers.Abstractions;
using ErrorEventArgs = Ozds.Business.Observers.EventArgs.ErrorEventArgs;

namespace Ozds.Client.Components.Streaming;

public partial class PageErrorBoundary : ErrorBoundary
{
  [Inject]
  private IErrorPublisher ErrorPublisher { get; set; } = default!;

  protected override Task OnErrorAsync(Exception exception)
  {
    if (exception is UnauthorizedAccessException)
    {
      return Task.CompletedTask;
    }

    ErrorPublisher.Publish(
      new ErrorEventArgs { Message = "UI Error", Exception = exception }
    );
    return Task.CompletedTask;
  }
}
