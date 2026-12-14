namespace Ozds.Business.Observers.EventArgs;

public class PasswordResetRequestedEventArgs : System.EventArgs
{
  public required string Email { get; init; }

  public string? RemoteIpAddress { get; init; }

  public string? Culture { get; init; }
}
