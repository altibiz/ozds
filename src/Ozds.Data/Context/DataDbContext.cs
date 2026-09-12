using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Ozds.Data.Entities;

namespace Ozds.Data.Context;

public partial class DataDbContext(DbContextOptions<DataDbContext> options)
  : IdentityUserContext<OzdsAccount>(options)
{
  protected override void OnModelCreating(ModelBuilder builder)
  {
    base.OnModelCreating(builder);

    builder
      .HasPostgresExtension("timescaledb")
      .ApplyModelConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
  }
}
