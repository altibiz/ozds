using System.Text.Json;
using Ozds.Business.Activation;
using Ozds.Business.Models;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Queries;
using Ozds.Business.Reactors.Base;

namespace Ozds.Business.Reactors.Implementations;

public class AccountReactor(IServiceProvider serviceProvider)
  : Reactor<AccountEventArgs, IAccountSubscriber, AccountHandler>(
    serviceProvider
  ) { }

public class AccountHandler(
  ModelActivator activator,
  ModelMutations mutations,
  ClockQueries clock
) : Handler<AccountEventArgs>
{
  public override async Task Handle(
    AccountEventArgs eventArgs,
    CancellationToken cancellationToken
  )
  {
    var now = clock.Timestamp();

    var (title, level, audit) = Describe(eventArgs.Kind);

    var content = JsonSerializer.SerializeToDocument(
      new EventContent(
        eventArgs.Kind.ToString(),
        eventArgs.Email,
        eventArgs.RemoteIpAddress,
        eventArgs.ActorAccountId,
        eventArgs.Provider
      )
    );

    if (eventArgs.AccountId is { Length: > 0 } accountId)
    {
      var representativeEvent =
        activator.Activate<RepresentativeAuditEventModel>();
      representativeEvent.RepresentativeId = accountId;
      representativeEvent.Title = title;
      representativeEvent.Timestamp = now;
      representativeEvent.Level = level;
      representativeEvent.Audit = audit;
      representativeEvent.Content = content;
      representativeEvent.Categories = Categories();
      await mutations.Create(representativeEvent, cancellationToken);
      return;
    }

    var systemEvent = activator.Activate<SystemAuditEventModel>();
    systemEvent.Title = title;
    systemEvent.Timestamp = now;
    systemEvent.Level = level;
    systemEvent.Audit = audit;
    systemEvent.Content = content;
    systemEvent.Categories = Categories();
    await mutations.Create(systemEvent, cancellationToken);
  }

  private static List<CategoryModel> Categories()
  {
    return new List<CategoryModel> { CategoryModel.All, CategoryModel.Audit };
  }

  private static (string Title, LevelModel Level, AuditModel Audit) Describe(
    AccountEventKind kind
  )
  {
    return kind switch
    {
      AccountEventKind.SignInSucceeded => (
        "Sign in succeeded",
        LevelModel.Information,
        AuditModel.Query
      ),
      AccountEventKind.SignInFailed => (
        "Sign in failed",
        LevelModel.Warning,
        AuditModel.Query
      ),
      AccountEventKind.SignInLockedOut => (
        "Sign in locked out",
        LevelModel.Warning,
        AuditModel.Query
      ),
      AccountEventKind.SignInThrottled => (
        "Sign in throttled",
        LevelModel.Warning,
        AuditModel.Query
      ),
      AccountEventKind.SignedOut => (
        "Signed out",
        LevelModel.Information,
        AuditModel.Query
      ),
      AccountEventKind.PasswordResetRequestThrottled => (
        "Password reset request throttled",
        LevelModel.Warning,
        AuditModel.Query
      ),
      AccountEventKind.PasswordResetSubmitThrottled => (
        "Password reset submit throttled",
        LevelModel.Warning,
        AuditModel.Query
      ),
      AccountEventKind.ExternalSignInSucceeded => (
        "External sign in succeeded",
        LevelModel.Information,
        AuditModel.Query
      ),
      AccountEventKind.ExternalSignInFailed => (
        "External sign in failed",
        LevelModel.Warning,
        AuditModel.Query
      ),
      AccountEventKind.ExternalLoginLinked => (
        "External login linked",
        LevelModel.Information,
        AuditModel.Modification
      ),
      AccountEventKind.ExternalLoginUnlinked => (
        "External login unlinked",
        LevelModel.Information,
        AuditModel.Modification
      ),
      AccountEventKind.AccountCreated => (
        "Account created",
        LevelModel.Information,
        AuditModel.Creation
      ),
      AccountEventKind.AccountUpdated => (
        "Account updated",
        LevelModel.Information,
        AuditModel.Modification
      ),
      AccountEventKind.AccountDeleted => (
        "Account deleted",
        LevelModel.Information,
        AuditModel.Deletion
      ),
      AccountEventKind.PasswordChanged => (
        "Password changed",
        LevelModel.Information,
        AuditModel.Modification
      ),
      AccountEventKind.PasswordResetRequested => (
        "Password reset requested",
        LevelModel.Information,
        AuditModel.Query
      ),
      AccountEventKind.PasswordResetCompleted => (
        "Password reset completed",
        LevelModel.Information,
        AuditModel.Modification
      ),
      _ => ("Account event", LevelModel.Information, AuditModel.Query),
    };
  }

  private sealed record EventContent(
    string Kind,
    string? Email,
    string? RemoteIpAddress,
    string? ActorAccountId,
    string? Provider
  );
}
