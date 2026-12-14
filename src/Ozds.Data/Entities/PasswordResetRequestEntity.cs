namespace Ozds.Data.Entities;

public record PasswordResetRequestEntity(
  string AccountId,
  string Email,
  string Token,
  bool HasPassword
)
{
  // NOTE: we don't want to expose token or personal email in logs or debugging, so this is last ditch failsafe
  public override string? ToString()
  {
    return $"{nameof(PasswordResetRequestEntity)} {{ "
      + $"{nameof(AccountId)} = {AccountId}, "
      + $"{nameof(HasPassword)} = {HasPassword} }}";
  }
}
