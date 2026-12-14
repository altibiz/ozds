using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Users.Authentication;
using Ozds.Users.Extensions.Conversions;
using Ozds.Users.Queries.Abstractions;

namespace Ozds.Users.Queries;

public class UserAccountQueries(
  IServiceProvider serviceProvider,
  IDbContextFactory<DataDbContext> factory,
  ILookupNormalizer normalizer,
  UserManager<OzdsAccount> accounts,
  IOptions<IdentityOptions> options
) : IQueries
{
  public async Task<bool> IsSecurityStampCurrent(
    ClaimsPrincipal principal,
    CancellationToken cancellationToken
  )
  {
    if (await accounts.GetUserAsync(principal) is not { } account)
    {
      return false;
    }

    if (!accounts.SupportsUserSecurityStamp)
    {
      return true;
    }

    return principal.FindFirstValue(
        options.Value.ClaimsIdentity.SecurityStampClaimType
      ) == await accounts.GetSecurityStampAsync(account);
  }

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

  public async Task<
    List<(string Id, string Email)>
  > ReadRepresentativesWithoutAccount(CancellationToken cancellationToken)
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    var representatives = await context
      .Representatives.AsNoTracking()
      .Where(representative => !representative.IsDeleted)
      .Where(representative =>
        !context.Users.Any(account =>
          account.Id == EF.Property<string>(representative, "_stringId")
        )
      )
      .Select(representative => new
      {
        Id = EF.Property<string>(representative, "_stringId"),
        representative.PhysicalPerson.Email,
      })
      .ToListAsync(cancellationToken);

    return representatives
      .Select(representative => (representative.Id, representative.Email))
      .ToList();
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

    var queriedAccounts = await query
      .OrderBy(account => account.UserName)
      .Skip(pageNumber * pageSize)
      .Take(pageSize)
      .ToListAsync(cancellationToken);

    return (queriedAccounts, totalCount);
  }

  public async Task<string?> ReadAuthenticatedAccountId(
    CancellationToken cancellationToken
  )
  {
    return await ReadAuthenticatedClaim(ClaimTypes.NameIdentifier);
  }

  public async Task<ClaimsPrincipal?> ReadAuthenticatedPrincipal()
  {
    // Check for overridden principal service for system actions first
    if (
      serviceProvider.GetService<PrincipalOverride>() is { } principalOverride
      && await principalOverride.Read() is { } overridden
    )
    {
      return overridden;
    }

    var authenticationStateProvider =
      serviceProvider.GetService<AuthenticationStateProvider>();

    if (authenticationStateProvider is not null)
    {
      try
      {
        var authenticationState =
          await authenticationStateProvider.GetAuthenticationStateAsync();
        return authenticationState.User;
      }
      catch (InvalidOperationException)
      {
        // NOTE: omitted operational exception, falls back to HTTP context accessor anyways
      }
    }
    return serviceProvider
      .GetService<IHttpContextAccessor>()
      ?.HttpContext?.User;
  }

  private async Task<string?> ReadAuthenticatedClaim(string claimType)
  {
    var principal = await ReadAuthenticatedPrincipal();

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
