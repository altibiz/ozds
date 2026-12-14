using Microsoft.AspNetCore.Components;
using Ozds.Client.Components.Base;
using Ozds.Client.State;

namespace Ozds.Client.Components.Layout;

public partial class UserAvatar : OzdsLayoutComponentBase
{
  [CascadingParameter]
  public UserState UserState { get; set; } = default!;

  protected static string GenerateUserAvatarHashFromName(string name)
  {
    return "Not implemented";
  }
}
