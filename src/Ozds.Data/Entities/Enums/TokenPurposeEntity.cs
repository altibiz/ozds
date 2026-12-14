using Microsoft.EntityFrameworkCore;
using Npgsql;
using Ozds.Data.Context;

namespace Ozds.Data.Entities.Enums;

public enum TokenPurposeEntity
{
  PasswordReset,
  UserRegistrationInvite,
}

public class TokenPurposeEntityExtensions : IModelConfiguration
{
  public void Configure(ModelBuilder modelBuilder)
  {
    modelBuilder.HasPostgresEnum<TokenPurposeEntity>();
  }
}

public class TokenPurposeEntityNpgsqlDataSourceConfiguration()
  : INpgsqlDataSourceConfiguration
{
  public void Configure(NpgsqlDataSourceBuilder builder)
  {
    builder.MapEnum<TokenPurposeEntity>();
  }
}
