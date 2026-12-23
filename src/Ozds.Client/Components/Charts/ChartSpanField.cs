using System.Globalization;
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
  private ResolutionModel? _scaleResolution;
  private IReadOnlyList<ScaleTick> _ticks = [];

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

    if (_scaleResolution != Resolution)
    {
      _scaleResolution = Resolution;
      _ticks = BuildTicks(Resolution);
    }
  }

  private static IReadOnlyList<ScaleTick> BuildTicks(ResolutionModel resolution)
  {
    var max = resolution.MaxMultiplier();
    var (major, minor) = ScaleSteps(resolution);

    return Enumerable
      .Range(1, max)
      .Where(value => value == 1 || value % minor == 0)
      .Select(value => new ScaleTick(
        value,
        value == 1 || value % major == 0,
        TickStyle(value, max)
      ))
      .ToList();
  }

  private static (int Major, int Minor) ScaleSteps(
    ResolutionModel resolution
  ) =>
    resolution switch
    {
      ResolutionModel.Minute => (15, 5),
      ResolutionModel.Hour => (6, 1),
      ResolutionModel.Day => (5, 1),
      ResolutionModel.Month => (3, 1),
      _ => (1, 1),
    };

  private static string TickStyle(int value, int max)
  {
    var fraction = max > 1 ? (double)(value - 1) / (max - 1) : 0;
    return string.Create(
      CultureInfo.InvariantCulture,
      $"left:calc(2px + (100% - 4px) * {fraction:0.####});"
    );
  }

  private string TickClass(ScaleTick tick)
  {
    var css = "ozds-span-field__tick";
    if (tick.Major)
    {
      css += " ozds-span-field__tick--major";
    }
    if (tick.Value <= _multiplier)
    {
      css += " ozds-span-field__tick--active";
    }
    if (tick.Value == _multiplier)
    {
      css += " ozds-span-field__tick--current";
    }
    return css;
  }

  private void Toggle()
  {
    if (!Disabled)
    {
      _expanded = !_expanded;
    }
  }

  private void Close()
  {
    _expanded = false;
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

  private readonly record struct ScaleTick(int Value, bool Major, string Style);
}
