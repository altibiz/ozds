using ApexCharts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Ozds.Business.Models.Abstractions;
using Ozds.Business.Models.Enums;
using Ozds.Business.Queries;
using Ozds.Client.Components.Base;
using Ozds.Client.Extensions;
using Ozds.Client.State;

namespace Ozds.Client.Components.Charts;

public partial class MeasurementLineChart : OzdsComponentBase
{
  private const string ModulePath =
    "/js/components/measurement-line-chart/measurement-line-chart.js";

  private readonly string _id = Guid.NewGuid().ToString();

  private ApexChart<IMeasurement>? _chart;

  private ElementReference _chartHost;

  private ElementReference _cursorLine;

  private ApexChartOptions<IMeasurement> _options =
    new ApexChartOptions<IMeasurement>().WithFixedScriptPath();

  private string? _optionsKey;

  [CascadingParameter]
  public Breakpoint Breakpoint { get; set; }

  [CascadingParameter]
  public ThemeState ThemeState { get; set; } = default!;

  [Inject]
  private ClockQueries ClockQueries { get; set; } = default!;

  [Inject]
  private TimeQueries TimeQueries { get; set; } = default!;

  [Inject]
  private IJSRuntime JS { get; set; } = default!;

  [Parameter]
  public MeasurementChartParameters Parameters { get; set; } = default!;

  [Parameter]
  public bool Area { get; set; }

  [Parameter]
  public bool Brush { get; set; }

  [Parameter]
  public int Height { get; set; } = 300;

  private bool PointHover => Breakpoint > Breakpoint.Sm;

  protected override void OnInitialized()
  {
    _options = CreateGraphOptions();
  }

  protected override async Task OnParametersSetAsync()
  {
    _options = CreateGraphOptions();
    if (_chart is not { } chart || GetItems().Count == 0)
    {
      return;
    }

    var optionsKey = CreateOptionsKey();
    if (optionsKey != _optionsKey)
    {
      _optionsKey = optionsKey;
      await chart.UpdateOptionsAsync(false, true, false);
    }
    else
    {
      await chart.UpdateSeriesAsync();
    }
  }

  protected override async Task OnAfterRenderAsync(bool firstRender)
  {
    if (!firstRender)
    {
      return;
    }

    await using var module = await JS.InvokeAsync<IJSObjectReference>(
      "import",
      CancellationToken,
      ModulePath
    );
    await module.InvokeVoidAsync(
      "attachCursorLine",
      CancellationToken,
      _chartHost,
      _cursorLine
    );
  }

  private string CreateOptionsKey()
  {
    return string.Join(
      '|',
      Parameters.Measure,
      Parameters.Resolution,
      Parameters.Multiplier,
      Parameters.Refresh,
      Parameters.FromDate.ToUnixTimeMilliseconds(),
      Parameters.ToDate.ToUnixTimeMilliseconds(),
      Breakpoint <= Breakpoint.Sm,
      ThemeState.IsDarkMode,
      GetCultureString(),
      Area,
      Parameters.Measurements.Items.Count == 0,
      string.Join(
        ',',
        GetItems().Select(x => x.Meter?.Id ?? x.MeasurementLocation?.Id)
      ),
      string.Join(',', Parameters.Phases.OrderBy(x => x))
    );
  }

  private ApexChartOptions<IMeasurement> CreateGraphOptions()
  {
    var options = _options;
    options.Chart.Id = _id;

    var maxPower = Parameters
      .Measurements.Items.Select(x =>
        x.ActivePower_W.TariffUnary().DuplexImport().PhaseSum()
      )
      .OrderByDescending(x => x)
      .Cast<decimal?>()
      .FirstOrDefault();
    if (
      Parameters.Measure == MeasureModel.ActivePower
      && Parameters.Meters.Count == 1
    )
    {
      options = _options.WithActivePower(
        $"{Parameters.Meters.First().Id} {Translate("CONNECTION POWER")}",
        Parameters.Meters.First().ConnectionPower_W,
        maxPower
      );
    }

    var measure =
      $"{Translate(Parameters.Measure.ToTitle())}"
      + $" ({Parameters.Measure.ToUnit()})";
    options =
      Breakpoint <= Breakpoint.Sm
        ? options.WithSmAndDown(measure)
        : options.WithMdAndUp(measure);

    options = options
      .WithZoom(enabled: !Parameters.Refresh)
      .WithLargeData(reduce: Parameters.Measure != MeasureModel.ActivePower)
      .WithPointHover(enabled: PointHover)
      .WithStraightLines()
      .WithTimeWindow(
        DateTimeApplyOffset(Parameters.FromDate),
        DateTimeApplyOffset(Parameters.ToDate)
      )
      .WithNoData(Translate("No data for the selected period"));

    if (Area)
    {
      options = options.WithArea();
    }

    var now = ClockQueries.Now();
    var timeSpan = TimeQueries.ResolutionTimeSpan(
      Parameters.Resolution,
      now,
      Parameters.Multiplier
    );
    if (timeSpan.TotalDays > 1)
    {
      options = options.WithShortDate();
    }
    else
    {
      options = options.WithLongDate();
    }

    options = options.WithColorMode(ThemeState);

    return options;
  }
}
