namespace Ozds.Business.Observers.EventArgs;

public class PasswordResetFinalizedEventArgs : System.EventArgs
{
  public required string AccountId { get; init; }

  public string? Culture { get; init; }
}
