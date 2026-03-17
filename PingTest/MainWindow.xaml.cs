using System.Windows;
using System.ComponentModel;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using PingTest.ViewModels;
using SkiaSharp;

namespace PingTest;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeLegacy = 19;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;
    private const int VisiblePointCount = 60;
    private const double XAxisEdgePadding = 0;
    private LineSeries<double>? _latencySeries;
    private LineSeries<double>? _packetLossSeries;
    private readonly SKTypeface? _chartTypeface;
    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _chartTypeface = GetChartTypeface();
        SourceInitialized += MainWindow_SourceInitialized;
        
        // 设置图表
        SetupChart();
        
        // 窗口关闭时清理资源
        Closed += MainWindow_Closed;
    }

    // 关闭通知横幅
    private void CloseNotificationBtn_Click(object sender, RoutedEventArgs e)
    {
        NotificationBanner.Visibility = Visibility.Collapsed;
    }

    private void SetupChart()
    {
        _latencySeries = new LineSeries<double>
        {
            Values = new List<double>(),
            GeometrySize = 4,
            LineSmoothness = 0.3,
            Name = "延迟"
        };

        _packetLossSeries = new LineSeries<double>
        {
            Values = new List<double>(),
            GeometrySize = 4,
            LineSmoothness = 0.3,
            Name = "丢包"
        };

        LatencyChart.Series = new ISeries[] { _latencySeries, _packetLossSeries };
        LatencyChart.LegendPosition = LiveChartsCore.Measure.LegendPosition.Hidden;
        LatencyChart.DrawMargin = new LiveChartsCore.Measure.Margin(78, 18, 38, 12);

        var yAxis = new Axis
        {
            MinLimit = 0,
            MaxLimit = 100,
            MinStep = 20,
            Position = AxisPosition.Start,
            LabelsAlignment = Align.Middle,
            Name = string.Empty,
            NameTextSize = 0,
            NamePadding = new Padding(0),
            Padding = new Padding(18, 0, 0, 0)
        };
        ((LiveChartsCore.Kernel.Sketches.ICartesianAxis)yAxis).LabelsDesiredSize =
            new LvcRectangle(new LvcPoint(0, 0), new LvcSize(78, 0));

        LatencyChart.YAxes = new Axis[]
        {
            yAxis
        };

        LatencyChart.XAxes = new Axis[]
        {
            new Axis
            {
                Name = string.Empty,
                ShowSeparatorLines = false,
                Labeler = _ => string.Empty
            }
        };

        if (DataContext is MainViewModel viewModel)
        {
            ApplyChartTheme(viewModel.IsDarkTheme);
        }

        Loaded += MainWindow_Loaded;
    }

    private SolidColorPaint CreateTextPaint(SKColor color)
    {
        var paint = new SolidColorPaint(color);
        if (_chartTypeface != null)
        {
            paint.SKTypeface = _chartTypeface;
        }

        return paint;
    }

    private static SKTypeface? GetChartTypeface()
    {
        var fontFamilies = new[]
        {
            "Microsoft YaHei UI",
            "Microsoft YaHei",
            "微软雅黑",
            "SimHei",
            "SimSun",
            "Segoe UI"
        };

        foreach (var fontFamily in fontFamilies)
        {
            var typeface = SKTypeface.FromFamilyName(fontFamily, SKFontStyle.Normal);
            if (typeface != null && typeface.FamilyName.Contains(fontFamily, StringComparison.OrdinalIgnoreCase))
            {
                return typeface;
            }
        }

        return SKFontManager.Default.MatchCharacter('中');
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            _viewModel = viewModel;
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            ApplyChartTheme(viewModel.IsDarkTheme);
            ApplyWindowChromeTheme(viewModel.IsDarkTheme);

            // 订阅延迟数据变化
            viewModel.LatencyValues.CollectionChanged += (s, args) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (_latencySeries != null)
                    {
                        // 直接更新数据，不需要重新赋值整个Series
                        _latencySeries.Values = viewModel.LatencyValues.ToList();
                        
                        // 动态调整Y轴上限
                        UpdateYAxisLimit(viewModel.LatencyValues.ToList());
                        UpdateXAxisViewport(viewModel.LatencyValues.Count);
                    }
                });
            };

            // 订阅丢包数据变化
            viewModel.PacketLossValues.CollectionChanged += (s, args) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (_packetLossSeries != null)
                    {
                        _packetLossSeries.Values = viewModel.PacketLossValues.ToList();
                    }
                });
            };
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsDarkTheme) && sender is MainViewModel viewModel)
        {
            Dispatcher.Invoke(() =>
            {
                ApplyChartTheme(viewModel.IsDarkTheme);
                ApplyWindowChromeTheme(viewModel.IsDarkTheme);
            });
        }
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            ApplyWindowChromeTheme(viewModel.IsDarkTheme);
        }
    }

    private void ApplyChartTheme(bool isDarkTheme)
    {
        if (_latencySeries == null || _packetLossSeries == null)
        {
            return;
        }

        var axisLabelColor = isDarkTheme ? new SKColor(172, 186, 207) : new SKColor(107, 123, 147);
        var axisTitleColor = isDarkTheme ? new SKColor(248, 250, 252) : new SKColor(16, 35, 60);
        var separatorColor = isDarkTheme ? new SKColor(60, 74, 96, 105) : new SKColor(222, 229, 238, 160);
        var tooltipTextColor = isDarkTheme ? new SKColor(248, 250, 252) : new SKColor(16, 35, 60);
        var tooltipBackgroundColor = isDarkTheme ? new SKColor(16, 24, 38, 240) : new SKColor(255, 255, 255, 245);
        var drawMarginFillColor = isDarkTheme ? new SKColor(15, 23, 36, 90) : new SKColor(255, 255, 255, 0);
        var drawMarginStrokeColor = isDarkTheme ? new SKColor(49, 62, 82, 110) : new SKColor(0, 0, 0, 0);

        var latencyStrokeColor = isDarkTheme ? new SKColor(96, 165, 250) : new SKColor(37, 99, 235);
        var latencyFillColor = isDarkTheme ? new SKColor(96, 165, 250, 30) : new SKColor(37, 99, 235, 38);
        var geometryStrokeColor = isDarkTheme ? new SKColor(248, 250, 252) : new SKColor(255, 255, 255);

        var packetStrokeColor = isDarkTheme ? new SKColor(125, 211, 252) : new SKColor(96, 165, 250);
        var packetFillColor = isDarkTheme ? new SKColor(125, 211, 252, 24) : new SKColor(96, 165, 250, 24);

        _latencySeries.Fill = new SolidColorPaint(latencyFillColor);
        _latencySeries.Stroke = new SolidColorPaint(latencyStrokeColor, 2.2f);
        _latencySeries.GeometryFill = new SolidColorPaint(latencyStrokeColor);
        _latencySeries.GeometryStroke = new SolidColorPaint(geometryStrokeColor, 2);

        _packetLossSeries.Fill = new SolidColorPaint(packetFillColor);
        _packetLossSeries.Stroke = new SolidColorPaint(packetStrokeColor, 2f);
        _packetLossSeries.GeometryFill = new SolidColorPaint(packetStrokeColor);
        _packetLossSeries.GeometryStroke = new SolidColorPaint(geometryStrokeColor, 2);

        LatencyChart.TooltipTextPaint = CreateTextPaint(tooltipTextColor);
        LatencyChart.TooltipBackgroundPaint = new SolidColorPaint(tooltipBackgroundColor);
        LatencyChart.LegendTextPaint = CreateTextPaint(axisLabelColor);
        LatencyChart.DrawMarginFrame = new DrawMarginFrame
        {
            Fill = new SolidColorPaint(drawMarginFillColor),
            Stroke = new SolidColorPaint(drawMarginStrokeColor, 1)
        };

        if (LatencyChart.YAxes?.FirstOrDefault() is Axis yAxis)
        {
            yAxis.NamePaint = CreateTextPaint(axisTitleColor);
            yAxis.LabelsPaint = CreateTextPaint(axisLabelColor);
            yAxis.SeparatorsPaint = new SolidColorPaint(separatorColor);
        }

        if (LatencyChart.XAxes?.FirstOrDefault() is Axis xAxis)
        {
            xAxis.NamePaint = CreateTextPaint(axisTitleColor);
            xAxis.LabelsPaint = CreateTextPaint(axisLabelColor);
        }
    }

    private void ApplyWindowChromeTheme(bool isDarkTheme)
    {
        var windowHandle = new WindowInteropHelper(this).Handle;
        if (windowHandle == IntPtr.Zero)
        {
            return;
        }

        var immersiveDarkMode = isDarkTheme ? 1 : 0;
        var captionColor = ToColorRef(isDarkTheme
            ? System.Windows.Media.Color.FromRgb(11, 18, 32)
            : System.Windows.Media.Color.FromRgb(244, 248, 255));
        var borderColor = ToColorRef(isDarkTheme
            ? System.Windows.Media.Color.FromRgb(34, 48, 72)
            : System.Windows.Media.Color.FromRgb(215, 227, 243));
        var textColor = ToColorRef(isDarkTheme
            ? System.Windows.Media.Color.FromRgb(248, 250, 252)
            : System.Windows.Media.Color.FromRgb(16, 35, 60));

        _ = DwmSetWindowAttribute(windowHandle, DwmwaUseImmersiveDarkMode, ref immersiveDarkMode, sizeof(int));
        _ = DwmSetWindowAttribute(windowHandle, DwmwaUseImmersiveDarkModeLegacy, ref immersiveDarkMode, sizeof(int));
        _ = DwmSetWindowAttribute(windowHandle, DwmwaCaptionColor, ref captionColor, sizeof(int));
        _ = DwmSetWindowAttribute(windowHandle, DwmwaBorderColor, ref borderColor, sizeof(int));
        _ = DwmSetWindowAttribute(windowHandle, DwmwaTextColor, ref textColor, sizeof(int));
    }

    private static int ToColorRef(System.Windows.Media.Color color)
    {
        return color.R | (color.G << 8) | (color.B << 16);
    }

    // 动态调整Y轴上限，使图表显示更稳定
    private void UpdateYAxisLimit(List<double> values)
    {
        if (values == null || values.Count == 0) return;

        var maxValue = values.Max();
        var yAxis = LatencyChart.YAxes?.FirstOrDefault() as Axis;
        
        if (yAxis == null) return;

        // 计算合理的上限
        double newMax;
        if (maxValue <= 20)
        {
            newMax = 50;
        }
        else if (maxValue <= 100)
        {
            newMax = Math.Ceiling(maxValue * 1.5 / 20) * 20;
        }
        else if (maxValue <= 300)
        {
            newMax = Math.Ceiling(maxValue * 1.3 / 50) * 50;
        }
        else
        {
            newMax = Math.Ceiling(maxValue * 1.2 / 100) * 100;
        }

        // 只有当新上限变化超过20%时才更新
        if (yAxis.MaxLimit == null || Math.Abs((double)yAxis.MaxLimit - newMax) > newMax * 0.2)
        {
            yAxis.MaxLimit = newMax;
        }
    }

    private void UpdateXAxisViewport(int pointCount)
    {
        var xAxis = LatencyChart.XAxes?.FirstOrDefault() as Axis;
        if (xAxis == null)
        {
            return;
        }

        if (pointCount <= 0)
        {
            xAxis.MinLimit = null;
            xAxis.MaxLimit = null;
            return;
        }

        if (pointCount == 1)
        {
            xAxis.MinLimit = 0;
            xAxis.MaxLimit = 1;
            return;
        }

        var lastIndex = pointCount - 1d;
        var firstVisibleIndex = pointCount > VisiblePointCount
            ? pointCount - VisiblePointCount
            : 0d;

        xAxis.MinLimit = Math.Max(0, firstVisibleIndex - XAxisEdgePadding);
        xAxis.MaxLimit = lastIndex + XAxisEdgePadding;
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        }

        if (DataContext is MainViewModel vm)
        {
            vm.Dispose();
        }
    }

    // 节点按钮点击事件
    private void NodeButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string address)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.TargetAddress = address;
            }
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int dwAttribute,
        ref int pvAttribute,
        int cbAttribute);
}
