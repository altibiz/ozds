using System.Security.Claims;
using MassTransit.Configuration;
using Ozds.Business.Conversion;
using Ozds.Business.Extensions.Conversions;
using Ozds.Business.Models;
using Ozds.Business.Models.Composite;
using Ozds.Business.Queries.Abstractions;
using Ozds.Data.Entities;
using DataRepresentativeQueries = Ozds.Data.Queries.RepresentativeQueries;
using DataTrackableQueries = Ozds.Data.Queries.TrackableQueries;
using UserAccountQueries = Ozds.Users.Queries.UserAccountQueries;

namespace Ozds.Business.Queries;

public class RepresentativeQueries(
  DataRepresentativeQueries dataRepresentativeQueries,
  DataTrackableQueries dataTrackableQueries,
  ModelEntityConverter modelEntityConverter,
  UserAccountQueries accountQueries
) : IQueries
{
  public async Task<bool> IsAccountCurrent(
    ClaimsPrincipal claims,
    CancellationToken cancellationToken
  )
  {
    return await accountQueries.IsSecurityStampCurrent(
      claims,
      cancellationToken
    );
  }

  public AccountModel? ReadAccountByClaimsPrincipal(
    ClaimsPrincipal claimsPrincipal,
    CancellationToken cancellationToken
  )
  {
    return accountQueries
      .ReadAccountByClaimsPrincipal(claimsPrincipal, cancellationToken)
      ?.ToModel();
  }

  public async Task<AccountModel?> ReadAccountById(
    string id,
    CancellationToken cancellationToken
  )
  {
    var account = await accountQueries.ReadAccountById(id, cancellationToken);

    return account?.ToModel();
  }

  public async Task<RepresentativeModel?> ReadRepresentativeById(
    string id,
    CancellationToken cancellationToken
  )
  {
    var representative =
      await dataTrackableQueries.ReadById<RepresentativeEntity>(
        id,
        cancellationToken
      );

    return representative is null
      ? null
      : modelEntityConverter.ToModel<RepresentativeModel>(representative);
  }

  public async Task<MaybeRepresentingUserModel?> ReadMaybeRepresentingUserByAccountId(
    string id,
    CancellationToken cancellationToken
  )
  {
    var account = await accountQueries.ReadAccountById(id, cancellationToken);
    if (account is null)
    {
      return null;
    }

    return new MaybeRepresentingUserModel
    {
      Account = account.ToModel(),
      Representative = await ReadRepresentativeById(
        account.Id,
        cancellationToken
      ),
    };
  }

  public async Task<MaybeRepresentingUserModel?> ReadMaybeRepresentingUserByClaimsPrincipal(
    ClaimsPrincipal claimsPrincipal,
    CancellationToken cancellationToken
  )
  {
    var account = accountQueries.ReadAccountByClaimsPrincipal(
      claimsPrincipal,
      cancellationToken
    );
    if (account is null)
    {
      return null;
    }

    return new MaybeRepresentingUserModel
    {
      Account = account.ToModel(),
      Representative = await ReadRepresentativeById(
        account.Id,
        cancellationToken
      ),
    };
  }

  public async Task<
    PaginatedList<MaybeRepresentingUserModel>
  > ReadMaybeRepresentingUsers(
    int pageNumber,
    CancellationToken cancellationToken,
    int pageCount = QueryConstants.DefaultPageCount,
    bool deleted = false,
    string? search = null
  )
  {
    var accounts = await accountQueries.ReadAccounts(
      pageNumber,
      pageCount,
      cancellationToken,
      search
    );

    var representativeIds = accounts
      .Items.Select(account => account.Id)
      .ToList();

    var representatives =
      await dataRepresentativeQueries.ReadByRepresentativeIds(
        representativeIds,
        cancellationToken,
        deleted
      );

    return accounts
      .Items.Select(account => new MaybeRepresentingUserModel
      {
        Account = account.ToModel(),
        Representative = representatives.Find(representative =>
          representative.Id == account.Id
        )
          is { } match
          ? modelEntityConverter.ToModel<RepresentativeModel>(match)
          : null,
      })
      .ToPaginatedList(accounts.TotalCount);
  }

  public async Task<string?> ReadAuthenticatedAccountId(
    CancellationToken cancellationToken
  )
  {
    return await accountQueries.ReadAuthenticatedAccountId(cancellationToken);
  }

  public async Task<ClaimsPrincipal?> ReadAuthenticatedPrincipal()
  {
    return await accountQueries.ReadAuthenticatedPrincipal();
  }

  public async Task<string?> ReadAuthenticatedRepresentativeId(
    CancellationToken cancellationToken
  )
  {
    return await accountQueries.ReadAuthenticatedAccountId(cancellationToken);
  }
}
