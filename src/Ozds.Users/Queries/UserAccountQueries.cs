using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Users.Extensions.Conversions;
using Ozds.Users.Queries.Abstractions;

namespace Ozds.Users.Queries;

public class UserAccountQueries(
  IServiceProvider serviceProvider,
  IDbContextFactory<DataDbContext> factory,
  ILookupNormalizer normalizer
) : IQueries
{
  public OzdsAccount? ReadAccountByClaimsPrincipal(
    ClaimsPrincipal principal,
    CancellationToken cancellationToken
  )
  {
    if (principal.Identity?.IsAuthenticated != true)
    {
      return null;
    }

    return principal.ToOzdsAccount();
  }

  public async Task<OzdsAccount?> ReadAccountById(
    string id,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .Users.AsNoTracking()
      .FirstOrDefaultAsync(account => account.Id == id, cancellationToken);
  }

  public async Task<(List<OzdsAccount> Items, int TotalCount)> ReadAccounts(
    int pageNumber,
    int pageSize,
    CancellationToken cancellationToken,
    string? search = null
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var query = context.Users.AsNoTracking();

    if (!string.IsNullOrWhiteSpace(search))
    {
      var normalizedUserName = normalizer.NormalizeName(search) ?? search;
      var normalizedEmail = normalizer.NormalizeEmail(search) ?? search;

      query = query.Where(account =>
        (
          account.NormalizedUserName != null
          && account.NormalizedUserName.Contains(normalizedUserName)
        )
        || (
          account.NormalizedEmail != null
          && account.NormalizedEmail.Contains(normalizedEmail)
        )
      );
    }

    var totalCount = await query.CountAsync(cancellationToken);

    var accounts = await query
      .OrderBy(account => account.UserName)
      .Skip(pageNumber * pageSize)
      .Take(pageSize)
      .ToListAsync(cancellationToken);

    return (accounts, totalCount);
  }

  public async Task<string?> ReadAuthenticatedAccountId(
    CancellationToken cancellationToken
  )
  {
    return await ReadAuthenticatedClaim(ClaimTypes.NameIdentifier);
  }

  private async Task<string?> ReadAuthenticatedClaim(string claimType)
  {
    var httpContextAccessor =
      serviceProvider.GetService<IHttpContextAccessor>();
    var principal = httpContextAccessor?.HttpContext?.User;

    if (principal is null)
    {
      try
      {
        var authenticationStateProvider =
          serviceProvider.GetService<AuthenticationStateProvider>();
        if (authenticationStateProvider is not null)
        {
          var authenticationState =
            await authenticationStateProvider.GetAuthenticationStateAsync();
          principal = authenticationState.User;
        }
      }
      catch (Exception)
      {
        // NOTE: says not to do this outside component scope
      }
    }

    if (
      principal is not null
      && principal.Identity?.IsAuthenticated == true
      && principal.FindFirstValue(claimType) is { Length: > 0 } value
    )
    {
      return value;
    }

    return null;
  }
}
