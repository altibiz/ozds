using System.Text.Json;
using ApexCharts;
using Ozds.Client.State;

namespace Ozds.Client.Extensions;

// TODO: multi power annotation
// TODO: date (time) format

public static class ApexChartOptionsExtensions
{
  public static ApexChartOptions<T> WithFixedScriptPath<T>(
    this ApexChartOptions<T> options
  )
    where T : class
  {
    var version = typeof(ApexChartOptions<T>)
      .Assembly.GetName()
      .Version?.ToString(3);
    options.Blazor = new ApexChartsBlazorOptions
    {
      JavascriptPath =
        $"/_content/Blazor-ApexCharts/js/blazor-apexcharts.js?ver={version}",
    };
    return options;
  }

  public static ApexChartOptions<T> WithColorMode<T>(
    this ApexChartOptions<T> options,
    ThemeState themeState
  )
    where T : class
  {
    MudBlazor.Palette palette = themeState.IsDarkMode
      ? themeState.Theme.PaletteDark
      : themeState.Theme.PaletteLight;

    var lines = palette.LinesDefault.ToString();

    options.Theme ??= new Theme();
    options.Theme.Mode = themeState.IsDarkMode ? Mode.Dark : Mode.Light;
    options.Chart.Background = "transparent";
    options.Chart.ForeColor = palette.TextSecondary.ToString();
    options.Chart.FontFamily = string.Join(
      ", ",
      themeState.Theme.Typography.Default.FontFamily ?? []
    );
    options.Grid ??= new Grid();
    options.Grid.BorderColor = lines;
    options.Grid.StrokeDashArray = 4;
    options.Xaxis ??= new XAxis();
    options.Xaxis.AxisBorder = new AxisBorder { Color = lines };
    options.Xaxis.AxisTicks = new AxisTicks { Color = lines };
    return options;
  }

  public static ApexChartOptions<T> WithArea<T>(
    this ApexChartOptions<T> options
  )
    where T : class
  {
    options.Chart.Type = ChartType.Area;
    options.Fill = new Fill
    {
      Type = FillType.Gradient,
      Gradient = new FillGradient
      {
        OpacityFrom = 0.35,
        OpacityTo = 0.05,
        Stops = [0, 100],
      },
    };
    return options;
  }

  public static ApexChartOptions<T> WithShortDate<T>(
    this ApexChartOptions<T> options
  )
    where T : class
  {
    options.Tooltip ??= new Tooltip();
    options.Tooltip.X = new TooltipX { Format = @"dd.MM. HH:mm" };
    return options;
  }

  public static ApexChartOptions<T> WithLongDate<T>(
    this ApexChartOptions<T> options
  )
    where T : class
  {
    options.Tooltip ??= new Tooltip();
    options.Tooltip.X = new TooltipX { Format = @"dd.MM. HH:mm:ss" };
    return options;
  }

  public static ApexChartOptions<T> WithBrush<T>(
    this ApexChartOptions<T> options,
    string target
  )
    where T : class
  {
    options.Chart = new Chart
    {
      Height = 130,
      Brush = new Brush { Target = target, Enabled = true },
      Selection = new Selection { Enabled = true },
    };
    options.Xaxis = new XAxis
    {
      Type = XAxisType.Datetime,
      Labels = new XAxisLabels { Format = @"dd.MM." },
      Tooltip = new XAxisTooltip { Enabled = false },
    };
    options.Yaxis = new List<YAxis>();
    options.Yaxis.Add(
      new YAxis
      {
        Labels = new YAxisLabels
        {
          Formatter = "function(val, index) { return (val ?? 0).toFixed(0); }",
        },
      }
    );
    return options;
  }

  public static ApexChartOptions<T> WithGauge<T>(
    this ApexChartOptions<T> options
  )
    where T : class
  {
    options.PlotOptions = new PlotOptions
    {
      RadialBar = new PlotOptionsRadialBar { StartAngle = -90, EndAngle = 90 },
    };
    return options;
  }

  public static ApexChartOptions<T> WithSmAndDown<T>(
    this ApexChartOptions<T> options,
    string? measure
  )
    where T : class
  {
    options.Chart.Toolbar = new Toolbar { Show = false };

    options.Tooltip = CreateTooltip(measure);

    options.Yaxis =
    [
      new YAxis
      {
        Labels = new YAxisLabels
        {
          Formatter = "function(val, index) { return (val ?? 0).toFixed(2); }",
        },
      },
    ];

    options.Xaxis = new XAxis { Labels = new XAxisLabels { Show = false } };

    return options;
  }

  public static ApexChartOptions<T> WithMdAndUp<T>(
    this ApexChartOptions<T> options,
    string? measure
  )
    where T : class
  {
    options.Chart.Toolbar = new Toolbar
    {
      Tools = new Tools
      {
        Zoomin = false,
        Zoomout = false,
        Zoom = false,
        Download = false,
        Pan = false,
        Selection = false,
        Reset = false,
      },
    };

    options.Tooltip = CreateTooltip(measure);

    options.Yaxis =
    [
      new YAxis
      {
        Labels = new YAxisLabels
        {
          Formatter = "function(val, index) { return (val ?? 0).toFixed(2); }",
        },
      },
    ];

    options.Xaxis = new XAxis
    {
      Type = XAxisType.Datetime,
      AxisTicks = new AxisTicks(),
      Labels = new XAxisLabels
      {
        DatetimeFormatter = new DatetimeFormatter
        {
          Year = "yyyy.",
          Month = "MM.yyyy.",
          Day = "dd.MM.",
          Hour = "HH:mm",
          Minute = "HH:mm",
        },
      },
    };

    return options;
  }

  public static ApexChartOptions<T> WithZoom<T>(
    this ApexChartOptions<T> options,
    bool enabled
  )
    where T : class
  {
    options.Chart.Zoom = new Zoom
    {
      Enabled = enabled,
      Type = AxisType.X,
      AutoScaleYaxis = true,
      AllowMouseWheelZoom = false,
    };
    return options;
  }

  public static ApexChartOptions<T> WithLargeData<T>(
    this ApexChartOptions<T> options,
    bool reduce
  )
    where T : class
  {
    options.Chart.Renderer = Renderer.Auto;
    options.Chart.RendererThreshold = 2000;
    options.Chart.DataReducer = new DataReducer
    {
      Enabled = reduce,
      Algorithm = DataReducerAlgorithm.Lttb,
      TargetPoints = 1500,
      Threshold = 3000,
    };
    return options;
  }

  public static ApexChartOptions<T> WithPointHover<T>(
    this ApexChartOptions<T> options,
    bool enabled
  )
    where T : class
  {
    options.Tooltip ??= new Tooltip();
    options.Tooltip.Shared = !enabled;
    options.Tooltip.Intersect = enabled;
    options.Markers ??= new Markers();
    options.Markers.Size = enabled ? 3 : 0;
    options.Markers.StrokeWidth = 0;
    options.Xaxis ??= new XAxis();
    options.Xaxis.Crosshairs = new AxisCrosshairs { Show = !enabled };
    options.Xaxis.Tooltip = new XAxisTooltip { Enabled = !enabled };
    return options;
  }

  public static ApexChartOptions<T> WithStraightLines<T>(
    this ApexChartOptions<T> options
  )
    where T : class
  {
    options.Stroke ??= new Stroke();
    options.Stroke.Curve = Curve.Straight;
    options.Stroke.LineCap = LineCap.Round;
    return options;
  }

  public static ApexChartOptions<T> WithTimeWindow<T>(
    this ApexChartOptions<T> options,
    DateTimeOffset from,
    DateTimeOffset to
  )
    where T : class
  {
    options.Xaxis ??= new XAxis();
    options.Xaxis.Min = from.ToUnixTimeMilliseconds();
    options.Xaxis.Max = to.ToUnixTimeMilliseconds();
    return options;
  }

  public static ApexChartOptions<T> WithNoData<T>(
    this ApexChartOptions<T> options,
    string text
  )
    where T : class
  {
    options.NoData = new NoData { Text = text };
    return options;
  }

  public static ApexChartOptions<T> ForBarSum<T>(
    this ApexChartOptions<T> options
  )
    where T : class
  {
    options.Yaxis[0].Title = new AxisTitle { Text = "kW" };
    options.Yaxis.Add(
      new YAxis
      {
        Title = new AxisTitle { Text = "kWh" },
        SeriesName = "Active Power",
        DecimalsInFloat = 0,
        Opposite = true,
      }
    );
    return options;
  }

  public static ApexChartOptions<T> WithActivePower<T>(
    this ApexChartOptions<T> options,
    string label,
    decimal connectionPower,
    decimal? maxPower
  )
    where T : class
  {
    if (maxPower is null)
    {
      options.Yaxis =
      [
        new YAxis
        {
          Max = maxPower * 1.5M,
          Labels = new YAxisLabels
          {
            Formatter =
              "function(val, index) { return (val ?? 0).toFixed(0); }",
          },
        },
      ];

      options.Annotations = new Annotations
      {
        Yaxis =
        [
          new AnnotationsYAxis
          {
            Label = new Label
            {
              Text = label,
              Style = new Style
              {
                Background = "red",
                Color = "white",
                FontSize = "12px",
              },
            },
            Y = connectionPower * 3,
            BorderColor = "red",
            StrokeDashArray = 0,
          },
        ],
      };
    }
    else
    {
      options.Annotations = new Annotations();

      options.Yaxis =
      [
        new YAxis
        {
          Labels = new YAxisLabels
          {
            Formatter =
              "function(val, index) { return (val ?? 0).toFixed(0); }",
          },
        },
      ];
    }

    return options;
  }

  private static Tooltip CreateTooltip(string? measure)
  {
    return new Tooltip
    {
      X = new TooltipX { Format = @"HH:mm:ss" },
      Y = measure is null
        ? null
        : new TooltipY
        {
          Title = new TooltipYTitle
          {
            Formatter =
              $"function(name) {{ return {JsonSerializer.Serialize(measure + " ")} + name; }}",
          },
        },
    };
  }
}
