using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ozds.Data.Context;
using Ozds.Data.Entities.Abstractions;
using Ozds.Data.Entities.Base;
using Ozds.Data.Entities.Enums;

namespace Ozds.Data.Entities;

#pragma warning disable S3881 // "IDisposable" should be implemented correctly
public class TokenEntity
  : IdentifiableEntity,
    IGuidIdentifiableEntity,
    IDisposable
#pragma warning restore S3881 // "IDisposable" should be implemented correctly
{
  public TokenPurposeEntity Purpose { get; set; } = default!;

  public string VerifierHash { get; set; } = default!;

  public virtual OzdsAccount? Account { get; set; }

  public string? AccountId { get; set; }

  // NOTE: additional component which can be used to identify the recipient of the token
  // when the recipient is still not registered as the user
  [MaxLength(320)]
  public string? NormalizedEmail { get; set; }

  // NOTE: server side data that will be used upon token consumption
  public JsonDocument? Payload { get; set; }

#pragma warning disable CA1816 // Dispose methods should call SuppressFinalize
  public void Dispose()
#pragma warning restore CA1816 // Dispose methods should call SuppressFinalize
  {
    Payload?.Dispose();
  }

  public DateTimeOffset ExpiresOn { get; set; } = default!;

  public DateTimeOffset? UsedOn { get; set; }

  public DateTimeOffset CreatedOn { get; set; } = default;

  [MaxLength(64)]
  public string? SecurityStamp { get; set; }
}

public class TokenEntityTypeConfiguration : EntityTypeConfiguration<TokenEntity>
{
  public override void Configure(EntityTypeBuilder<TokenEntity> builder)
  {
    // NOTE: we don't need to store the title of the token
    builder.Ignore(nameof(TokenEntity.Title));

    builder.Property(nameof(TokenEntity.Payload)).HasColumnType("jsonb");

    builder
      .HasOne(nameof(TokenEntity.Account))
      .WithMany()
      .HasForeignKey(nameof(TokenEntity.AccountId))
      .OnDelete(DeleteBehavior.Cascade);

    builder.HasIndex(nameof(TokenEntity.ExpiresOn));

    builder.HasIndex(
      new[]
      {
        nameof(TokenEntity.NormalizedEmail),
        nameof(TokenEntity.Purpose),
      },
      "ix_tokens_normalized_email_purpose"
    );
  }
}
