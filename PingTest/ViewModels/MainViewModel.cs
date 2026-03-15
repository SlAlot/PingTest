using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using PingTest.Resources;
using PingTest.Services;

namespace PingTest.ViewModels;

/// <summary>
/// 主窗口 ViewModel
/// </summary>
public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly PingService _pingService;
    private readonly DispatcherTimer _updateTimer;
    private readonly DispatcherTimer _durationTimer;
    private readonly Stopwatch _testStopwatch;
    
    private string _targetAddress = "baidu.com";
    private string _currentLatency = "--";
    private string _averageLatency = "--";
    private string _minLatency = "--";
    private string _maxLatency = "--";
    private string _packetLoss = "--";
    private string _packetLossCount = "0";
    private string _totalPings = "0";
    private string _testStartTime = "--";
    private string _testDuration = "00:00:00";
    
    private bool _isRunning;
    private string _statusText = "";
    private DateTime? _testStartAt;

    public MainViewModel()
    {
        _pingService = new PingService();
        
        // 初始化命令 - 开始按钮根据 CanStart 决定是否可用
        StartCommand = new RelayCommand(StartPing, () => CanStart);
        StopCommand = new RelayCommand(StopPing, () => CanStop);
        ClearCommand = new RelayCommand(ClearData, () => CanClear);
        ExportCommand = new RelayCommand(ExportData, () => CanExport);
        ToggleThemeCommand = new RelayCommand(ToggleTheme);

        // 创建延迟数据点集合（用于图表）
        LatencyValues = new ObservableCollection<double>();
        PacketLossValues = new ObservableCollection<double>();

        // 启动定时更新 UI
        _updateTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _updateTimer.Tick += (s, e) => UpdateStatistics();

        // 测试计时器
        _testStopwatch = new Stopwatch();
        _durationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _durationTimer.Tick += (s, e) => UpdateDuration();

        // 初始化状态文本
        StatusText = Strings.Instance.Ready;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // 窗口标题 - 固定为 PingTest
    public string WindowTitle => "PingTest";

    // 主题切换
    private bool _isDarkTheme = false;
    
    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (_isDarkTheme != value)
            {
                _isDarkTheme = value;
                ThemeManager.IsDarkTheme = value;
                OnPropertyChanged();
                // 通知所有主题相关属性
                OnPropertyChanged(nameof(ThemeBackground));
                OnPropertyChanged(nameof(ThemeCardBackground));
                OnPropertyChanged(nameof(ThemeBorder));
                OnPropertyChanged(nameof(ThemePrimaryText));
                OnPropertyChanged(nameof(ThemeSecondaryText));
                OnPropertyChanged(nameof(ThemeAccentText));
                OnPropertyChanged(nameof(ThemeInputBackground));
                OnPropertyChanged(nameof(ThemeButtonStart));
                OnPropertyChanged(nameof(ThemeButtonStop));
                OnPropertyChanged(nameof(ThemeButtonExport));
                OnPropertyChanged(nameof(ThemeButtonClear));
                OnPropertyChanged(nameof(ThemeToggleText));
            }
        }
    }

    // 主题颜色属性
    public string ThemeBackground => _isDarkTheme ? "#0B1220" : "#F4F8FF";
    public string ThemeCardBackground => _isDarkTheme ? "#121A29" : "#FFFFFF";
    public string ThemeBorder => _isDarkTheme ? "#223048" : "#D7E3F3";
    public string ThemePrimaryText => _isDarkTheme ? "#F8FAFC" : "#10233C";
    public string ThemeSecondaryText => _isDarkTheme ? "#93A4BD" : "#6B7B93";
    public string ThemeAccentText => _isDarkTheme ? "#8AB4FF" : "#2F6BFF";
    public string ThemeInputBackground => _isDarkTheme ? "#0F1726" : "#FFFFFF";
    public string ThemeButtonStart => _isDarkTheme ? "#3B82F6" : "#2563EB";
    public string ThemeButtonStop => _isDarkTheme ? "#1D4ED8" : "#DCEAFE";
    public string ThemeButtonExport => _isDarkTheme ? "#1E3A8A" : "#EAF2FF";
    public string ThemeButtonClear => _isDarkTheme ? "#101928" : "#FFFFFF";
    
    public string ThemeToggleText => IsDarkTheme ? "浅色模式" : "深色模式";

    // 引用 Strings 单例
    public Strings Strings => Strings.Instance;

    public string TargetAddress
    {
        get => _targetAddress;
        set
        {
            if (_targetAddress != value)
            {
                _targetAddress = value;
                OnPropertyChanged();
            }
        }
    }

    public string CurrentLatency
    {
        get => _currentLatency;
        set { _currentLatency = value; OnPropertyChanged(); }
    }

    public string AverageLatency
    {
        get => _averageLatency;
        set { _averageLatency = value; OnPropertyChanged(); }
    }

    public string MinLatency
    {
        get => _minLatency;
        set { _minLatency = value; OnPropertyChanged(); }
    }

    public string MaxLatency
    {
        get => _maxLatency;
        set { _maxLatency = value; OnPropertyChanged(); }
    }

    public string PacketLoss
    {
        get => _packetLoss;
        set { _packetLoss = value; OnPropertyChanged(); }
    }

    public string PacketLossCount
    {
        get => _packetLossCount;
        set { _packetLossCount = value; OnPropertyChanged(); }
    }

    public string TotalPings
    {
        get => _totalPings;
        set { _totalPings = value; OnPropertyChanged(); }
    }

    public string TestStartTime
    {
        get => _testStartTime;
        set { _testStartTime = value; OnPropertyChanged(); }
    }

    public string TestDuration
    {
        get => _testDuration;
        set { _testDuration = value; OnPropertyChanged(); }
    }

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanStart));
            OnPropertyChanged(nameof(CanStop));
            OnPropertyChanged(nameof(CanClear));
            OnPropertyChanged(nameof(CanExport));
            OnPropertyChanged(nameof(StartButtonText));
            OnPropertyChanged(nameof(StopButtonText));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPropertyChanged(); }
    }

    public bool CanStart => !IsRunning;
    public bool CanStop => IsRunning;
    public bool CanClear => !IsRunning;
    public bool CanExport => !IsRunning;

    public string StartButtonText => Strings.Instance.StartTest;
    public string StopButtonText => Strings.Instance.StopTest;

    public ObservableCollection<double> LatencyValues { get; }
    public ObservableCollection<double> PacketLossValues { get; }

    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand ExportCommand { get; }
    public ICommand ToggleThemeCommand { get; }

    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
    }

    private async void StartPing()
    {
        if (string.IsNullOrWhiteSpace(TargetAddress))
        {
            StatusText = "请输入目标地址";
            return;
        }

        try
        {
            StatusText = Strings.Instance.Connecting;
            _testStartAt = DateTime.Now;
            TestStartTime = _testStartAt.Value.ToString("yyyy-MM-dd HH:mm:ss");

            await _pingService.StartPingAsync(TargetAddress);
            IsRunning = true;
            StatusText = Strings.Instance.Testing;
            LatencyValues.Clear();
            
            // 重置计时器
            _testStopwatch.Restart();
            TestDuration = "00:00:00";
            
            _updateTimer.Start();
            _durationTimer.Start();
        }
        catch (Exception ex)
        {
            StatusText = $"错误：{ex.Message}";
        }
    }

    private async void StopPing()
    {
        try
        {
            _testStopwatch.Stop();
            _durationTimer.Stop();
            
            await _pingService.StopPingAsync();
            IsRunning = false;
            StatusText = Strings.Instance.Stopped;
        }
        catch (Exception ex)
        {
            StatusText = $"错误：{ex.Message}";
        }
    }

    private void ClearData()
    {
        if (IsRunning) return; // 运行中不能清除
        
        _pingService.ClearResults();
        LatencyValues.Clear();
        PacketLossValues.Clear();
        ResetStatistics();
        _testStopwatch.Reset();
        _testStartAt = null;
        TestStartTime = "--";
        TestDuration = "00:00:00";
        StatusText = Strings.Instance.Ready;
    }

    private void ExportData()
    {
        try
        {
            var filePath = _pingService.ExportToCsv(_testStopwatch.Elapsed, 0, _testStartAt);
            StatusText = $"已导出到：{filePath}";
        }
        catch (Exception ex)
        {
            StatusText = $"导出失败：{ex.Message}";
        }
    }

    private void UpdateDuration()
    {
        TestDuration = _testStopwatch.Elapsed.ToString(@"hh\:mm\:ss");
    }

    private void UpdateStatistics()
    {
        try
        {
            var stats = _pingService.GetStatistics();
            var results = _pingService.GetRecentResults();

            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                // 更新统计数据
                if (stats.TotalPings > 0)
                {
                    TotalPings = stats.TotalPings.ToString();
                    PacketLoss = $"{stats.PacketLossRate:F1}%";
                    PacketLossCount = stats.TimeoutCount.ToString();
                    
                    if (stats.SuccessfulPings > 0)
                    {
                        AverageLatency = $"{stats.AverageLatency:F0}";
                        MinLatency = $"{stats.MinLatency}";
                        MaxLatency = $"{stats.MaxLatency}";
                    }
                }

                // 更新当前延迟（最新的一条）
                if (results.Count > 0)
                {
                    var latest = results.Last();
                    CurrentLatency = latest.IsTimeout ? Strings.Instance.Timeout : $"{latest.Latency}";

                    // 更新图表数据（保留最近 60 个点）
                    var chartData = results.TakeLast(60).ToList();
                    
                    // 延迟数据
                    var latencyData = chartData.Select(r => r.IsTimeout ? 0.0 : (double)r.Latency).ToList();
                    
                    LatencyValues.Clear();
                    foreach (var value in latencyData)
                    {
                        LatencyValues.Add(value);
                    }

                    // 丢包率数据 - 计算每次ping的丢包(1=丢包, 0=成功)
                    var packetLossData = chartData.Select(r => r.IsTimeout ? 100.0 : 0.0).ToList();
                    
                    PacketLossValues.Clear();
                    foreach (var value in packetLossData)
                    {
                        PacketLossValues.Add(value);
                    }
                }
            });
        }
        catch
        {
            // 忽略更新错误
        }
    }

    private void ResetStatistics()
    {
        CurrentLatency = "--";
        AverageLatency = "--";
        MinLatency = "--";
        MaxLatency = "--";
        PacketLoss = "--";
        PacketLossCount = "0";
        TotalPings = "0";
        TestStartTime = "--";
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        _updateTimer.Stop();
        _durationTimer.Stop();
        _testStopwatch.Stop();
        _pingService.Dispose();
    }
}

/// <summary>
/// 简单命令实现
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _execute();
}
