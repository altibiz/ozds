using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.RateLimiting;

namespace Ozds.Server.RateLimiting;

public static class OnRejectedContextExtensions
{
  public static void RedirectWithTempData(
    this OnRejectedContext context,
    string path,
    string key,
    string message
  )
  {
    if (context.HttpContext.Response.HasStarted)
    {
      return;
    }

    var tempData = context
      .HttpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>()
      .GetTempData(context.HttpContext);
    tempData[key] = message;
    tempData.Save();

    context.HttpContext.Response.Redirect(path);
  }
}
