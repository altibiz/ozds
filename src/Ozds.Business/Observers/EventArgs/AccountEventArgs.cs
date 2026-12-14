namespace Ozds.Business.Observers.EventArgs;

public class AccountEventArgs : System.EventArgs
{
  public required AccountEventKind Kind { get; init; }

  public string? AccountId { get; init; }

  public string? Email { get; init; }

  public string? RemoteIpAddress { get; init; }

  public string? ActorAccountId { get; init; }

  public string? Provider { get; init; }
}

public enum AccountEventKind
{
  SignInSucceeded,
  SignInFailed,
  SignInLockedOut,
  SignInThrottled,
  SignedOut,
  PasswordResetRequestThrottled,
  PasswordResetSubmitThrottled,
  ExternalSignInSucceeded,
  ExternalSignInFailed,
  ExternalLoginLinked,
  ExternalLoginUnlinked,
  AccountCreated,
  AccountUpdated,
  AccountDeleted,
  PasswordChanged,
  PasswordResetRequested,
  PasswordResetCompleted,
}
