using Ozds.Business.Extensions.Conversions;
using Ozds.Business.Models;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations.Abstractions;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Queries;
using UserPasswordMutations = Ozds.Users.Mutations.PasswordMutations;

namespace Ozds.Business.Mutations;

public class PasswordMutations(
  UserPasswordMutations userPasswordMutations,
  RepresentativeQueries representativeQueries,
  IAccountPublisher accountPublisher,
  IPasswordResetRequestedPublisher passwordResetRequestedPublisher,
  IPasswordResetFinalizedPublisher passwordResetFinalizedPublisher
) : IMutations
{
  public async Task<AccountResultModel> Update(
    PasswordModel model,
    CancellationToken cancellationToken
  )
  {
    var result = await userPasswordMutations.Update(
      model.ToEntity(),
      cancellationToken
    );

    if (result.Succeeded)
    {
      accountPublisher.Publish(
        new AccountEventArgs
        {
          Kind = AccountEventKind.PasswordChanged,
          AccountId = result.Id ?? model.AccountId,
          ActorAccountId =
            await representativeQueries.ReadAuthenticatedRepresentativeId(
              cancellationToken
            ),
        }
      );
    }

    return result.ToModel();
  }

  public AccountResultModel RequestReset(
    string email,
    string? remoteIpAddress,
    string? culture
  )
  {
    if (string.IsNullOrWhiteSpace(email))
    {
      return AccountResultModel.Failure(
        null,
        AccountErrorKindModel.InvalidEmail,
        "Email cannot be empty."
      );
    }

    var trimmed = email.Trim();
    if (trimmed.Length > AccountModel.MaxEmailLength)
    {
      return AccountResultModel.Failure(
        null,
        AccountErrorKindModel.InvalidEmail,
        "Email is too long."
      );
    }

    passwordResetRequestedPublisher.Publish(
      new PasswordResetRequestedEventArgs
      {
        Email = trimmed,
        RemoteIpAddress = remoteIpAddress,
        Culture = culture,
      }
    );

    return AccountResultModel.Success();
  }

  public async Task<PasswordResetRequestModel?> IssueReset(
    string email,
    string? remoteIpAddress,
    CancellationToken cancellationToken
  )
  {
    var request = await userPasswordMutations.IssueReset(
      email,
      cancellationToken
    );
    if (request is null)
    {
      return null;
    }

    accountPublisher.Publish(
      new AccountEventArgs
      {
        Kind = AccountEventKind.PasswordResetRequested,
        AccountId = request.AccountId,
        Email = request.Email,
        RemoteIpAddress = remoteIpAddress,
      }
    );

    return request.ToModel();
  }

  public async Task<AccountResultModel> Reset(
    string token,
    string newPassword,
    string? remoteIpAddress,
    string? culture,
    CancellationToken cancellationToken
  )
  {
    if (string.IsNullOrWhiteSpace(token))
    {
      return AccountResultModel.Failure(
        null,
        AccountErrorKindModel.InvalidToken,
        "Invalid token"
      );
    }

    var result = await userPasswordMutations.Reset(
      token.Trim(),
      newPassword,
      cancellationToken
    );

    if (result.Succeeded && result.Id is { } accountId)
    {
      passwordResetFinalizedPublisher.Publish(
        new PasswordResetFinalizedEventArgs
        {
          AccountId = accountId,
          Culture = culture,
        }
      );

      accountPublisher.Publish(
        new AccountEventArgs
        {
          Kind = AccountEventKind.PasswordResetCompleted,
          AccountId = accountId,
          RemoteIpAddress = remoteIpAddress,
        }
      );
    }

    return result.ToModel();
  }
}
