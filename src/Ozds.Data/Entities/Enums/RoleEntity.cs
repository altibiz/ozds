using Microsoft.EntityFrameworkCore;
using Npgsql;
using Ozds.Data.Context;

namespace Ozds.Data.Entities.Enums;

public enum RoleEntity
{
  OperatorRepresentative,

  LocationRepresentative,

  NetworkUserRepresentative,
}

public class RoleEntityTypeConfiguration : IModelConfiguration
{
  public void Configure(ModelBuilder modelBuilder)
  {
    modelBuilder.HasPostgresEnum<RoleEntity>();
  }
}

public static class RoleEntityExtensions
{
  public static string ToClaimValue(this RoleEntity role)
  {
    return role switch
    {
      RoleEntity.OperatorRepresentative => "operator-representative",
      RoleEntity.LocationRepresentative => "location-representative",
      RoleEntity.NetworkUserRepresentative => "network-user-representative",
      _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
    };
  }

  public static RoleEntity? FromClaimValue(string? claimValue)
  {
    return claimValue switch
    {
      "operator-representative" => RoleEntity.OperatorRepresentative,
      "location-representative" => RoleEntity.LocationRepresentative,
      "network-user-representative" => RoleEntity.NetworkUserRepresentative,
      _ => null,
    };
  }
}

public class RoleEntityNpgsqlDataSourceConfiguration
  : INpgsqlDataSourceConfiguration
{
  public void Configure(NpgsqlDataSourceBuilder builder)
  {
    builder.MapEnum<RoleEntity>();
  }
}
