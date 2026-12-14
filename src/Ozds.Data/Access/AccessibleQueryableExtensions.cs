using Microsoft.EntityFrameworkCore;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Enums;
using Ozds.Data.Entities.Joins;
using Ozds.Data.Extensions;

namespace Ozds.Data.Access;

public static class AccessibleQueryableExtensions
{
  public static IQueryable<NetworkUserEntity> AccessibleNetworkUsers(
    this DataDbContext context,
    AccessScope scope
  )
  {
    if (scope.IsUnrestricted)
    {
      return context.NetworkUsers;
    }

    // NOTE: this will create simple query that won't execute full search on the db table
    var emptyQueryable = context.NetworkUsers.Where(_ => false);

    if (scope.RepresentativeId is not { } representativeId)
    {
      return emptyQueryable;
    }

    var linkedNetworkUserIds = context
      .NetworkUserRepresentatives.Where(
        context.ForeignKeyEquals<NetworkUserRepresentativeEntity>(
          nameof(NetworkUserRepresentativeEntity.Representative),
          representativeId
        )
      )
      .Select(x => EF.Property<long>(x, "_networkUserId"));

    var representedLocationIds = context
      .LocationRepresentatives.Where(
        context.ForeignKeyEquals<LocationRepresentativeEntity>(
          nameof(LocationRepresentativeEntity.Representative),
          representativeId
        )
      )
      .Select(x => EF.Property<long>(x, "_locationId"));

    return scope.Role switch
    {
      RoleEntity.LocationRepresentative => context.NetworkUsers.Where(
        networkUser =>
          linkedNetworkUserIds.Contains(EF.Property<long>(networkUser, "_id"))
          || representedLocationIds.Contains(
            EF.Property<long>(networkUser, "_locationId")
          )
      ),
      RoleEntity.NetworkUserRepresentative => context.NetworkUsers.Where(
        networkUser =>
          linkedNetworkUserIds.Contains(EF.Property<long>(networkUser, "_id"))
      ),
      _ => emptyQueryable,
    };
  }

  // NOTE: also returns locations of linked network users -> indirect access for the NetworkUserRepresentative role too
  public static IQueryable<LocationEntity> AccessibleLocations(
    this DataDbContext context,
    AccessScope scope
  )
  {
    if (scope.IsUnrestricted)
    {
      return context.Locations;
    }

    var emptyQueryable = context.Locations.Where(_ => false);

    if (scope.RepresentativeId is not { } representativeId)
    {
      return emptyQueryable;
    }

    var representedLocationIds = context
      .LocationRepresentatives.Where(
        context.ForeignKeyEquals<LocationRepresentativeEntity>(
          nameof(LocationRepresentativeEntity.Representative),
          representativeId
        )
      )
      .Select(x => EF.Property<long>(x, "_locationId"));

    var linkedNetworkUserIds = context
      .NetworkUserRepresentatives.Where(
        context.ForeignKeyEquals<NetworkUserRepresentativeEntity>(
          nameof(NetworkUserRepresentativeEntity.Representative),
          representativeId
        )
      )
      .Select(x => EF.Property<long>(x, "_networkUserId"));

    var linkedNetworkUserLocationIds = context
      .NetworkUsers.Where(networkUser =>
        linkedNetworkUserIds.Contains(EF.Property<long>(networkUser, "_id"))
      )
      .Select(networkUser => EF.Property<long>(networkUser, "_locationId"));

    return scope.Role switch
    {
      RoleEntity.LocationRepresentative => context.Locations.Where(location =>
        representedLocationIds.Contains(EF.Property<long>(location, "_id"))
        || linkedNetworkUserLocationIds.Contains(
          EF.Property<long>(location, "_id")
        )
      ),
      RoleEntity.NetworkUserRepresentative => context.Locations.Where(
        location =>
          linkedNetworkUserLocationIds.Contains(
            EF.Property<long>(location, "_id")
          )
      ),
      _ => emptyQueryable,
    };
  }

  public static IQueryable<LocationEntity> RepresentedLocations(
    this DataDbContext context,
    AccessScope scope
  )
  {
    if (scope.IsUnrestricted)
    {
      return context.Locations;
    }

    var emptyQueryable = context.Locations.Where(_ => false);

    if (scope.RepresentativeId is not { } representativeId)
    {
      return emptyQueryable;
    }

    var representedLocationIds = context
      .LocationRepresentatives.Where(
        context.ForeignKeyEquals<LocationRepresentativeEntity>(
          nameof(LocationRepresentativeEntity.Representative),
          representativeId
        )
      )
      .Select(x => EF.Property<long>(x, "_locationId"));

    return scope.Role switch
    {
      RoleEntity.LocationRepresentative => context.Locations.Where(location =>
        representedLocationIds.Contains(EF.Property<long>(location, "_id"))
      ),
      _ => emptyQueryable,
    };
  }
}
