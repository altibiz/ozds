using Ozds.Business.Conversion;
using Ozds.Business.Extensions.Conversions;
using Ozds.Business.Models;
using Ozds.Business.Models.Composite;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations.Abstractions;
using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.EventArgs;
using Ozds.Business.Queries;
using Ozds.Business.Validation;
using Ozds.Data.Entities;
using Ozds.Data.Entities.Composite;
using UserAccountMutations = Ozds.Users.Mutations.UserAccountMutations;

namespace Ozds.Business.Mutations;

public class UserMutations(
  UserAccountMutations accountMutations,
  ModelValidator validator,
  ModelEntityConverter modelEntityConverter,
  RepresentativeQueries representativeQueries,
  IAccountPublisher accountPublisher
) : IMutations
{
  public async Task<AccountResultModel> Create(
    MaybeRepresentingUserModel model,
    string password,
    CancellationToken cancellationToken
  )
  {
    var user = await ToEntity(model, cancellationToken);

    var result = await accountMutations.Create(
      user,
      password,
      cancellationToken
    );

    Publish(AccountEventKind.AccountCreated, user, result);

    return result.ToModel();
  }

  public async Task<AccountResultModel> Update(
    MaybeRepresentingUserModel model,
    CancellationToken cancellationToken
  )
  {
    var user = await ToEntity(model, cancellationToken);

    var result = await accountMutations.Update(user, cancellationToken);

    Publish(AccountEventKind.AccountUpdated, user, result);

    return result.ToModel();
  }

  public async Task<AccountResultModel> Delete(
    MaybeRepresentingUserModel model,
    CancellationToken cancellationToken
  )
  {
    var user = await ToEntity(model, cancellationToken);

    var result = await accountMutations.Delete(user, cancellationToken);

    Publish(AccountEventKind.AccountDeleted, user, result);

    return result.ToModel();
  }

  private void Publish(
    AccountEventKind kind,
    RepresentingUserEntity user,
    AccountResultEntity result
  )
  {
    if (!result.Succeeded)
    {
      return;
    }

    accountPublisher.Publish(
      new AccountEventArgs
      {
        Kind = kind,
        AccountId = result.Id ?? user.Account.Id,
        Email = user.Account.Email,
        ActorAccountId = user.Representative.AuditingRepresentativeId,
      }
    );
  }

  private async Task<RepresentingUserEntity> ToEntity(
    MaybeRepresentingUserModel model,
    CancellationToken cancellationToken
  )
  {
    var representativeModel =
      model.Representative
      ?? throw new InvalidOperationException(
        "Cannot mutate an account without a representative."
      );

    var validationResults = await validator.Validate(
      representativeModel,
      cancellationToken
    );
    if (validationResults.Count > 0)
    {
      var results = string.Join(Environment.NewLine, validationResults);
      throw new InvalidOperationException(
        $"Model {representativeModel.GetType()} "
          + $"{representativeModel.AuditingId} failed validation {results}"
      );
    }

    var account = model.Account.ToEntity();
    account.Email = representativeModel.PhysicalPerson.Email;
    account.UserName = account.Email;

    var representative = modelEntityConverter.ToEntity<RepresentativeEntity>(
      representativeModel
    );
    representative.Id = account.Id;
    representative.Title = representativeModel.PhysicalPerson.Name;
    representative.AuditingRepresentativeId =
      await representativeQueries.ReadAuthenticatedRepresentativeId(
        cancellationToken
      );

    if (representativeModel.Role is not RoleModel.OperatorRepresentative)
    {
      representative.Topics = representativeModel
        .Role.ToTopics()
        .Select(topic => topic.ToEntity())
        .ToList();
    }

    return new RepresentingUserEntity
    {
      Representative = representative,
      Account = account,
    };
  }
}
