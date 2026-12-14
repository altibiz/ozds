using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ozds.Data.Context;

namespace Ozds.Data.Entities;

#pragma warning disable S2094 // Classes should not be empty
public class OzdsAccount : IdentityUser { }
#pragma warning restore S2094 // Classes should not be empty

public class OzdsAccountConfiguration : EntityTypeConfiguration<OzdsAccount>
{
  public override void Configure(EntityTypeBuilder<OzdsAccount> builder)
  {
    builder.ToTable("accounts");

    builder.Ignore(account => account.PhoneNumber);
    builder.Ignore(account => account.PhoneNumberConfirmed);

    builder
      .HasIndex(account => account.NormalizedUserName)
      .IsUnique()
      .HasDatabaseName("ix_accounts_normalized_user_name");

    builder
      .HasIndex(account => account.NormalizedEmail)
      .IsUnique()
      .HasDatabaseName("ix_accounts_normalized_email");

    builder
      .HasOne<RepresentativeEntity>()
      .WithOne()
      .HasForeignKey<OzdsAccount>(account => account.Id)
      .OnDelete(DeleteBehavior.Cascade);
  }
}

public class OzdsAccountClaimConfiguration
  : EntityTypeConfiguration<IdentityUserClaim<string>>
{
  public override void Configure(
    EntityTypeBuilder<IdentityUserClaim<string>> builder
  )
  {
    builder.ToTable("account_claims");
  }
}

public class OzdsAccountLoginConfiguration
  : EntityTypeConfiguration<IdentityUserLogin<string>>
{
  public override void Configure(
    EntityTypeBuilder<IdentityUserLogin<string>> builder
  )
  {
    builder.ToTable("account_logins");
  }
}

public class OzdsAccountTokenConfiguration
  : EntityTypeConfiguration<IdentityUserToken<string>>
{
  public override void Configure(
    EntityTypeBuilder<IdentityUserToken<string>> builder
  )
  {
    builder.ToTable("account_tokens");
  }
}
