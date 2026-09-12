using Microsoft.AspNetCore.Components;
using MudBlazor;
using Ozds.Business.Activation;
using Ozds.Business.Models;
using Ozds.Business.Models.Composite;
using Ozds.Business.Models.Enums;
using Ozds.Business.Mutations;
using Ozds.Business.Queries;
using Ozds.Business.Queries.Abstractions;
using Ozds.Client.Components.Dialogs;
using Ozds.Client.Components.Models.Base;
using Ozds.Client.Components.Streaming;
using Ozds.Client.State;

namespace Ozds.Client.Pages;

public partial class UserPage
  : OzdsIdentifiableModelPageComponentBase<RepresentativeModel>
{
  private PasswordModel? password;

  private string? representativeId;

  [Parameter]
  public string? Id { get; set; }

  [CascadingParameter]
  private UserState UserState { get; set; } = default!;

  [CascadingParameter]
  private RepresentativeState RepresentativeState { get; set; } = default!;

  [Inject]
  private IDialogService DialogService { get; set; } = default!;

  [Inject]
  private IHostEnvironment HostEnvironment { get; set; } = default!;

  [Inject]
  private ILogger<UserPage> Logger { get; set; } = default!;

  protected override void OnInitialized()
  {
    base.OnInitialized();

    if (
      Id is not null
      && RepresentativeState.Representative.Role
        is RoleModel.OperatorRepresentative
    )
    {
      var activator = ScopedServices.GetRequiredService<ModelActivator>();
      password = activator.Activate<PasswordModel>();
      password.AccountId = Id;
    }
  }

  private Task<MaybeRepresentingUserModel> OnNewAsync()
  {
    var activator = ScopedServices.GetRequiredService<ModelActivator>();
    var account = activator.Activate<AccountModel>();
    var representative = activator.Activate<RepresentativeModel>();
    var newPassword = activator.Activate<NewPasswordModel>();

    var model = new MaybeRepresentingUserModel
    {
      Account = account,
      Representative = representative,
      NewPassword = newPassword,
    };

    return Task.FromResult(model);
  }

  private async Task OnUserCreateAsync(MaybeRepresentingUserModel model)
  {
    if (model.NewPassword is null)
    {
      throw new InvalidOperationException(
        "Provided password model cannot be null."
      );
    }

    var accountMutations = ScopedServices.GetRequiredService<UserMutations>();

    var accountResult = await accountMutations.Create(
      model,
      model.NewPassword.NewPassword,
      CancellationToken
    );

    if (!accountResult.Succeeded)
    {
      throw new InvalidOperationException(Describe(accountResult));
    }
  }

  private async Task<MaybeRepresentingUserModel?> OnUserLoadAsync()
  {
    if (Id is null)
    {
      return null;
    }

    if (
      RepresentativeState.Representative.Role
      is not RoleModel.OperatorRepresentative
    )
    {
      if (UserState.Account.Id != Id)
      {
        return null;
      }

      representativeId = UserState.Account.Id;

      return new MaybeRepresentingUserModel
      {
        Account = UserState.Account,
        Representative = RepresentativeState.Representative,
      };
    }

    var queries = ScopedServices.GetRequiredService<RepresentativeQueries>();

    var user = await queries.ReadMaybeRepresentingUserByAccountId(
      Id,
      CancellationToken
    );

    if (user is null)
    {
      return null;
    }

    user.Representative ??= ActivateRepresentative(user.Account);
    user.Representative.PhysicalPerson.Email = user.Account.Email;

    representativeId = user.Account.Id;

    return user;
  }

  private RepresentativeModel ActivateRepresentative(AccountModel account)
  {
    var activator = ScopedServices.GetRequiredService<ModelActivator>();
    var representative = activator.Activate<RepresentativeModel>();

    representative.Id = account.Id;
    representative.Title = account.UserName;

    return representative;
  }

  private async Task OnUserUpdateAsync(MaybeRepresentingUserModel model)
  {
    var accountMutations = ScopedServices.GetRequiredService<UserMutations>();

    var accountResult = await accountMutations.Update(model, CancellationToken);

    if (!accountResult.Succeeded)
    {
      throw new InvalidOperationException(Describe(accountResult));
    }
  }

  private async Task OnUserDeleteAsync(MaybeRepresentingUserModel model)
  {
    var accountMutations = ScopedServices.GetRequiredService<UserMutations>();

    var accountResult = await accountMutations.Delete(model, CancellationToken);

    if (!accountResult.Succeeded)
    {
      throw new InvalidOperationException(Describe(accountResult));
    }
  }

  private async Task OnPasswordUpdateAsync()
  {
    if (password is null)
    {
      return;
    }

    var passwordMutations =
      ScopedServices.GetRequiredService<PasswordMutations>();

    var result = await passwordMutations.Update(password, CancellationToken);

    if (!result.Succeeded)
    {
      await DialogService.ShowAsync<MutatingResult>(
        Translate("Failure"),
        new DialogParameters
        {
          {
            nameof(MutatingResult.Body),
            Fragment.Combine(
              Fragment.String(Translate("Failed updating password") + ". "),
              Fragment.String(Describe(result))
            )
          },
          { nameof(MutatingResult.NavigationBehavior), null },
        },
        new DialogOptions { CloseOnEscapeKey = true }
      );
      return;
    }

    var message = HostEnvironment.IsDevelopment()
      ? Translate("Successfully updated password to")
        + " "
        + password.NewPassword
      : Translate("Successfully updated password");

    if (Id == UserState.Account.Id)
    {
      await DialogService.ShowAsync<MutatingResult>(
        Translate("Success"),
        new DialogParameters
        {
          {
            nameof(MutatingResult.Body),
            Fragment.String(
              message
                + "\n"
                + Translate(
                  "You will be logged out when this dialog is closed."
                )
            )
          },
          {
            nameof(MutatingResult.NavigationBehavior),
            MutatingResultNavigationBehavior.Logout
          },
        },
        new DialogOptions { CloseOnEscapeKey = true }
      );
    }
    else
    {
      await DialogService.ShowAsync<MutatingResult>(
        Translate("Success"),
        new DialogParameters
        {
          { nameof(MutatingResult.Body), Fragment.String(message) },
          { nameof(MutatingResult.NavigationBehavior), null },
        },
        new DialogOptions { CloseOnEscapeKey = true }
      );
    }
  }

  private string Describe(AccountResultModel result)
  {
    foreach (
      var error in result.Errors.Where(error =>
        error.Kind is AccountErrorKindModel.Unknown
      )
    )
    {
      Logger.LogError(
        "Unmapped account error '{Code}': {Description}",
        error.Code,
        error.Description
      );
    }

    return string.Join(
      "\n",
      result.Errors.Select(error => Translate(error.Kind.ToMessage()))
    );
  }

  private async Task<PaginatedList<LocationModel>> OnLocationsPageAsync(
    string search,
    int pageNumber,
    int pageCount
  )
  {
    if (representativeId is null)
    {
      return PaginatedList<LocationModel>.Empty;
    }

    var queries = ScopedServices.GetRequiredService<LocationQueries>();

    var locations = await queries.ReadByRepresentativeId(
      representativeId,
      pageNumber,
      CancellationToken,
      pageCount,
      false,
      search
    );

    return locations;
  }

  private async Task<PaginatedList<NetworkUserModel>> OnNetworkUsersPageAsync(
    string search,
    int pageNumber,
    int pageCount
  )
  {
    if (representativeId is null)
    {
      return PaginatedList<NetworkUserModel>.Empty;
    }

    var queries = ScopedServices.GetRequiredService<NetworkUserQueries>();

    var networkUsers = await queries.ReadByRepresentativeId(
      representativeId,
      pageNumber,
      CancellationToken,
      QueryConstants.DefaultPageCount,
      false,
      search
    );

    return networkUsers;
  }

  private async Task<PaginatedList<ApiKeyModel>> OnApiKeysPageAsync(
    string search,
    int pageNumber,
    int pageCount
  )
  {
    if (representativeId is null)
    {
      return PaginatedList<ApiKeyModel>.Empty;
    }

    var queries = ScopedServices.GetRequiredService<ApiKeyQueries>();

    var apiKeys = await queries.ReadByRepresentativeId(
      representativeId,
      pageNumber,
      CancellationToken,
      pageCount,
      false,
      search
    );

    return apiKeys;
  }
}
