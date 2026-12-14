namespace Ozds.Data.Entities;

public class PasswordEntity
{
  public string AccountId { get; set; } = default!;

  public string OldPassword { get; set; } = default!;

  public string NewPassword { get; set; } = default!;
}
