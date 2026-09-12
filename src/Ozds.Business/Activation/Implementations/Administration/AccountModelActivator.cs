using Ozds.Business.Activation.Base;
using Ozds.Business.Models;

namespace Ozds.Business.Activation.Implementations.Administration;

public class AccountModelActivator : ConcreteModelActivator<AccountModel>
{
  public override void Initialize(AccountModel model)
  {
    base.Initialize(model);

    model.Id = string.Empty;
    model.UserName = string.Empty;
    model.Email = string.Empty;
  }
}
