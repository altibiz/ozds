using Microsoft.AspNetCore.Components;
using Ozds.Client.Components.Base;
using Ozds.Client.State;

namespace Ozds.Client.Components.Layout;

public partial class UserAvatar : OzdsLayoutComponentBase
{

  [CascadingParameter]
  public UserState UserState { get; set; } = default!;

  protected override void OnInitialized()
  {
    base.OnInitialized();
  }

  protected static string GenerateUserAvatarHashFromName(string name) {
    return "Not implemented";
  }

  protected override Task OnInitializedAsync()
  {
    return base.OnInitializedAsync();
  }
}
