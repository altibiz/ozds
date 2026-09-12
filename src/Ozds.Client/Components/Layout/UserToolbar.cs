using Microsoft.AspNetCore.Components;
using Ozds.Client.Components.Base;
using Ozds.Client.State;

namespace Ozds.Client.Components.Layout;

public partial class UserToolbar : OzdsComponentBase
{
  private const string Foreground = "rgba(255, 255, 255, 0.6980392156862745)";

  private const string Divider = "rgba(255, 255, 255, 0.32)";

  private static string AppNameStyle
  {
    get
    {
      return $"color: {Foreground}; border-left: 1px solid {Divider}; "
        + "align-self: center; height: 28px;";
    }
  }

  [CascadingParameter]
  public LayoutState LayoutState { get; set; } = default!;

  [CascadingParameter]
  public UserState UserState { get; set; } = default!;

  [CascadingParameter]
  public ThemeState ThemeState { get; set; } = default!;

  [CascadingParameter]
  public LocationState? LocationState { get; set; }

  [CascadingParameter]
  public RepresentativeState? RepresentativeState { get; set; }

  private string CultureName
  {
    get { return GetCultureString(); }
  }

  private string UserName
  {
    get
    {
      return RepresentativeState?.Representative.PhysicalPerson.Name
        ?? UserState.Account.UserName;
    }
  }

  private bool IsDarkMode
  {
    get { return ThemeState.IsDarkMode; }
  }

  private Task ExitLocation()
  {
    return LocationState?.UnsetLocation() ?? Task.CompletedTask;
  }

  private Task ToggleDarkMode()
  {
    return ThemeState.SetDarkMode(!ThemeState.IsDarkMode);
  }

  private void ToggleLocalizationDrawer()
  {
    LayoutState.SetLocalizationDrawerOpen(
      !LayoutState.IsLocalizationDrawerOpen
    );
  }

  private void ToggleUserDrawer()
  {
    LayoutState.SetUserDrawerOpen(!LayoutState.IsUserDrawerOpen);
  }
}
