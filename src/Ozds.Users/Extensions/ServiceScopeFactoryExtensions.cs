using System.Security.Claims;
using Ozds.Users.Authentication;

namespace Ozds.Users.Extensions;

public static class ServiceScopeFactoryExtensions
{
  public static AsyncServiceScope CreateSystemScope(
    this IServiceScopeFactory factory
  )
  {
    var scope = factory.CreateAsyncScope();
    try
    {
      scope.ServiceProvider.GetRequiredService<PrincipalOverride>().UseSystem();
      return scope;
    }
    catch
    {
      scope.Dispose();
      throw;
    }
  }
}
