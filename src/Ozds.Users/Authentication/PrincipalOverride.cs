using System.Security.Claims;

namespace Ozds.Users.Authentication;

public class PrincipalOverride
{
  private Func<Task<ClaimsPrincipal?>>? source;

  public void UseSystem()
  {
    var system = SystemPrincipal.Create();
    source = () =>
    {
      return Task.FromResult<ClaimsPrincipal?>(system);
    };
  }

  public void UseSource(Func<Task<ClaimsPrincipal?>>? transplantSource)
  {
    this.source = transplantSource;
  }

  public Task<ClaimsPrincipal?> Read()
  {
    return source?.Invoke() ?? Task.FromResult<ClaimsPrincipal?>(null);
  }
}
