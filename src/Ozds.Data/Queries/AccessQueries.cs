using Microsoft.EntityFrameworkCore;
using Ozds.Data.Access;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Joins;
using Ozds.Data.Extensions;
using Ozds.Data.Queries.Abstractions;

namespace Ozds.Data.Queries;

public class AccessQueries(IDbContextFactory<DataDbContext> factory) : IQueries
{
  public async Task<bool> CanAccessLocation(
    AccessScope scope,
    LocationEntity location,
    CancellationToken cancellationToken
  )
  {
    return await CanAccessLocation(scope, location.Id, cancellationToken);
  }

  public async Task<bool> CanAccessLocation(
    AccessScope scope,
    string locationId,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .AccessibleLocations(scope)
      .AnyAsync(
        context.PrimaryKeyEquals<LocationEntity>(locationId),
        cancellationToken
      );
  }

  public async Task<bool> CanRepresentLocation(
    AccessScope scope,
    string locationId,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .RepresentedLocations(scope)
      .AnyAsync(
        context.PrimaryKeyEquals<LocationEntity>(locationId),
        cancellationToken
      );
  }

  public async Task<bool> CanAccessNetworkUser(
    AccessScope scope,
    NetworkUserEntity networkUser,
    CancellationToken cancellationToken
  )
  {
    return await CanAccessNetworkUser(scope, networkUser.Id, cancellationToken);
  }

  public async Task<bool> CanAccessNetworkUser(
    AccessScope scope,
    string networkUserId,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .AccessibleNetworkUsers(scope)
      .AnyAsync(
        context.PrimaryKeyEquals<NetworkUserEntity>(networkUserId),
        cancellationToken
      );
  }

  public async Task<bool> CanAccessMeasurementLocation(
    AccessScope scope,
    string measurementLocationId,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .AccessibleNetworkUsers(scope)
      .SelectMany(networkUser => networkUser.NetworkUserMeasurementLocations)
      .AnyAsync(
        context.PrimaryKeyEquals<NetworkUserMeasurementLocationEntity>(
          measurementLocationId
        ),
        cancellationToken
      );
  }

  public async Task<bool> CanAccessInvoice(
    AccessScope scope,
    string invoiceId,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .AccessibleNetworkUsers(scope)
      .SelectMany(networkUser => networkUser.Invoices)
      .AnyAsync(
        context.PrimaryKeyEquals<NetworkUserInvoiceEntity>(invoiceId),
        cancellationToken
      );
  }

  public async Task<bool> CanAccessNotification(
    AccessScope scope,
    string notificationId,
    CancellationToken cancellationToken
  )
  {
    if (scope.IsUnrestricted)
    {
      return true;
    }

    if (scope.RepresentativeId is not { } representativeId)
    {
      return false;
    }

    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return await context
      .NotificationRecipients.Where(
        context.ForeignKeyEquals<NotificationRecipientEntity>(
          nameof(NotificationRecipientEntity.Notification),
          notificationId
        )
      )
      .AnyAsync(
        recipient => recipient.RepresentativeId == representativeId,
        cancellationToken
      );
  }

  // NOTE: returns back Set of accessible locations for given scope
  // can be later used for any kind of set or tuple based operations to determine access based on multiple entities/id's
  public async Task<HashSet<LocationEntity>> AccessibleLocationsSet(
    AccessScope scope,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return (await context.AccessibleLocations(scope).ToListAsync()).ToHashSet();
  }

  public async Task<HashSet<string>> AccessibleLocationsIdsSet(
    AccessScope scope,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return (
      await context
        .AccessibleLocations(scope)
        .Select(location => location.Id)
        .ToListAsync()
    ).ToHashSet();
  }

  public async Task<HashSet<string>> AccessibleNetworkUserIdsSet(
    AccessScope scope,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return (
      await context
        .AccessibleNetworkUsers(scope)
        .Select(networkUser => networkUser.Id)
        .ToListAsync()
    ).ToHashSet();
  }

  public async Task<HashSet<NetworkUserEntity>> AccessibleNetworkUserSet(
    AccessScope scope,
    CancellationToken cancellationToken
  )
  {
    await using var context = await factory.CreateDbContextAsync(
      cancellationToken
    );

    return (
      await context.AccessibleNetworkUsers(scope).ToListAsync()
    ).ToHashSet();
  }
}
