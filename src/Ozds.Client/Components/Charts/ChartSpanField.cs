using Microsoft.AspNetCore.Components;
using Ozds.Business.Models.Enums;
using Ozds.Client.Components.Base;

namespace Ozds.Client.Components.Charts;

public partial class ChartSpanField : OzdsComponentBase
{
  private const int CommitDelayMs = 300;

  private bool _expanded;
  private int _multiplier;
  private int _pending;

  [Parameter]
  public ResolutionModel Resolution { get; set; }

  [Parameter]
  public int Multiplier { get; set; }

  [Parameter]
  public EventCallback<(
    ResolutionModel Resolution,
    int Multiplier
  )> SpanChanged { get; set; }

  [Parameter]
  public bool Disabled { get; set; }

  private bool IsOpen => _expanded && !Disabled;

  private int MaxMultiplier => Resolution.MaxMultiplier();

  protected override void OnParametersSet()
  {
    _multiplier = Multiplier;
  }

  private void Toggle()
  {
    if (!Disabled)
    {
      _expanded = !_expanded;
    }
  }

  private async Task OnResolutionChanged(ResolutionModel resolution)
  {
    await SpanChanged.InvokeAsync(
      (resolution, Math.Min(_multiplier, resolution.MaxMultiplier()))
    );
  }

  private async Task OnMultiplierChanged(int multiplier)
  {
    _multiplier = multiplier;
    var pending = ++_pending;
    await Task.Delay(CommitDelayMs);
    if (pending == _pending && !IsDisposed)
    {
      await SpanChanged.InvokeAsync((Resolution, multiplier));
    }
  }
}
