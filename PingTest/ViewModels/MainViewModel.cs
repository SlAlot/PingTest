using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using PingTest.Resources;
using PingTest.Services;

namespace PingTest.ViewModels;

public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private const string DisabledAutoStopText = "未启用";
    private const string InvalidAutoStopText = "格式错误";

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
    private string _statusText = string.Empty;
    private string _autoStopCountdown = DisabledAutoStopText;
    private string _autoStopHours = "00";
    private string _autoStopMinutes = "30";
    private string _autoStopSeconds = "00";

    private bool _isRunning;
    private bool _isDarkTheme;
    private bool _isAutoStopEnabled;
    private bool _autoExportOnTimedStop;
    private bool _timedStopTriggered;
    private bool _isStopping;
    private bool _isTimerMenuOpen;

    private DateTime? _testStartAt;
    private TimeSpan? _activeAutoStopDuration;

    public MainViewModel()
    {
        _pingService = new PingService();

        StartCommand = new RelayCommand(StartPing, () => CanStart);
        StopCommand = new RelayCommand(StopPing, () => CanStop);
        ClearCommand = new RelayCommand(ClearData, () => CanClear);
        ExportCommand = new RelayCommand(ExportData, () => CanExport);
        ToggleThemeCommand = new RelayCommand(ToggleTheme);

        LatencyValues = new ObservableCollection<double>();
        PacketLossValues = new ObservableCollection<double>();

        _updateTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _updateTimer.Tick += (s, e) => UpdateStatistics();

        _testStopwatch = new Stopwatch();
        _durationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _durationTimer.Tick += (s, e) => UpdateDuration();

        StatusText = Strings.Instance.Ready;
        RefreshAutoStopPreview();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string WindowTitle => "PingTest";

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (_isDarkTheme == value)
            {
                return;
            }

            _isDarkTheme = value;
            ThemeManager.IsDarkTheme = value;
            OnPropertyChanged();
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

    public Strings Strings => Strings.Instance;

    public string TargetAddress
    {
        get => _targetAddress;
        set
        {
            if (_targetAddress == value)
            {
                return;
            }

            _targetAddress = value;
            OnPropertyChanged();
        }
    }

    public string CurrentLatency
    {
        get => _currentLatency;
        set
        {
            _currentLatency = value;
            OnPropertyChanged();
        }
    }

    public string AverageLatency
    {
        get => _averageLatency;
        set
        {
            _averageLatency = value;
            OnPropertyChanged();
        }
    }

    public string MinLatency
    {
        get => _minLatency;
        set
        {
            _minLatency = value;
            OnPropertyChanged();
        }
    }

    public string MaxLatency
    {
        get => _maxLatency;
        set
        {
            _maxLatency = value;
            OnPropertyChanged();
        }
    }

    public string PacketLoss
    {
        get => _packetLoss;
        set
        {
            _packetLoss = value;
            OnPropertyChanged();
        }
    }

    public string PacketLossCount
    {
        get => _packetLossCount;
        set
        {
            _packetLossCount = value;
            OnPropertyChanged();
        }
    }

    public string TotalPings
    {
        get => _totalPings;
        set
        {
            _totalPings = value;
            OnPropertyChanged();
        }
    }

    public string TestStartTime
    {
        get => _testStartTime;
        set
        {
            _testStartTime = value;
            OnPropertyChanged();
        }
    }

    public string TestDuration
    {
        get => _testDuration;
        set
        {
            _testDuration = value;
            OnPropertyChanged();
        }
    }

    public string AutoStopHours
    {
        get => _autoStopHours;
        set => SetAutoStopTimePart(ref _autoStopHours, NormalizeTimePart(value), nameof(AutoStopHours));
    }

    public string AutoStopMinutes
    {
        get => _autoStopMinutes;
        set => SetAutoStopTimePart(ref _autoStopMinutes, NormalizeTimePart(value), nameof(AutoStopMinutes));
    }

    public string AutoStopSeconds
    {
        get => _autoStopSeconds;
        set => SetAutoStopTimePart(ref _autoStopSeconds, NormalizeTimePart(value), nameof(AutoStopSeconds));
    }

    public string AutoStopCountdown
    {
        get => _autoStopCountdown;
        set
        {
            if (_autoStopCountdown == value)
            {
                return;
            }

            _autoStopCountdown = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AutoStopSummary));
        }
    }

    public bool IsAutoStopEnabled
    {
        get => _isAutoStopEnabled;
        set
        {
            if (_isAutoStopEnabled == value)
            {
                return;
            }

            _isAutoStopEnabled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanEditAutoExportOption));
            OnPropertyChanged(nameof(AutoStopSummary));

            if (!value)
            {
                AutoExportOnTimedStop = false;
            }

            if (!IsRunning)
            {
                RefreshAutoStopPreview();
            }
        }
    }

    public bool AutoExportOnTimedStop
    {
        get => _autoExportOnTimedStop;
        set
        {
            if (_autoExportOnTimedStop == value)
            {
                return;
            }

            _autoExportOnTimedStop = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AutoStopSummary));
        }
    }

    public bool IsTimerMenuOpen
    {
        get => _isTimerMenuOpen;
        set
        {
            if (_isTimerMenuOpen == value)
            {
                return;
            }

            _isTimerMenuOpen = value;
            OnPropertyChanged();
        }
    }

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (_isRunning == value)
            {
                return;
            }

            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanStart));
            OnPropertyChanged(nameof(CanStop));
            OnPropertyChanged(nameof(CanClear));
            OnPropertyChanged(nameof(CanExport));
            OnPropertyChanged(nameof(CanEditAutoStopSettings));
            OnPropertyChanged(nameof(CanEditAutoExportOption));
            OnPropertyChanged(nameof(StartButtonText));
            OnPropertyChanged(nameof(StopButtonText));
            OnPropertyChanged(nameof(AutoStopSummary));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string StatusText
    {
        get => _statusText;
        set
        {
            _statusText = value;
            OnPropertyChanged();
        }
    }

    public bool CanStart => !IsRunning;
    public bool CanStop => IsRunning;
    public bool CanClear => !IsRunning;
    public bool CanExport => !IsRunning;
    public bool CanEditAutoStopSettings => !IsRunning;
    public bool CanEditAutoExportOption => !IsRunning && IsAutoStopEnabled;

    public string StartButtonText => Strings.Instance.StartTest;
    public string StopButtonText => Strings.Instance.StopTest;

    public string AutoStopSummary
    {
        get
        {
            if (!IsAutoStopEnabled)
            {
                return DisabledAutoStopText;
            }

            if (!TryGetConfiguredAutoStopDuration(out var configuredDuration))
            {
                return InvalidAutoStopText;
            }

            var primaryText = IsRunning && _activeAutoStopDuration.HasValue
                ? AutoStopCountdown
                : FormatTimeSpan(configuredDuration);

            var modeText = AutoExportOnTimedStop ? "自动导出" : "仅停止";
            return $"{primaryText} · {modeText}";
        }
    }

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

        if (!TryPrepareAutoStop(out var autoStopDuration, out var validationMessage))
        {
            StatusText = validationMessage;
            return;
        }

        try
        {
            IsTimerMenuOpen = false;
            StatusText = Strings.Instance.Connecting;
            _testStartAt = DateTime.Now;
            TestStartTime = _testStartAt.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            ResetSessionStatistics();
            LatencyValues.Clear();
            PacketLossValues.Clear();

            _activeAutoStopDuration = autoStopDuration;
            _timedStopTriggered = false;
            _isStopping = false;

            await _pingService.StartPingAsync(TargetAddress);

            IsRunning = true;
            StatusText = Strings.Instance.Testing;
            _testStopwatch.Restart();
            TestDuration = "00:00:00";
            RefreshAutoStopPreview();

            _updateTimer.Start();
            _durationTimer.Start();
        }
        catch (Exception ex)
        {
            _testStartAt = null;
            _activeAutoStopDuration = null;
            TestStartTime = "--";
            TestDuration = "00:00:00";
            RefreshAutoStopPreview();
            StatusText = $"错误: {ex.Message}";
        }
    }

    private async void StopPing()
    {
        await StopPingCoreAsync(autoTriggered: false);
    }

    private async Task StopPingCoreAsync(bool autoTriggered)
    {
        if (_isStopping)
        {
            return;
        }

        _isStopping = true;

        try
        {
            _testStopwatch.Stop();
            _durationTimer.Stop();
            _updateTimer.Stop();

            await _pingService.StopPingAsync();
            UpdateStatistics();

            IsRunning = false;
            _activeAutoStopDuration = null;
            _timedStopTriggered = false;
            RefreshAutoStopPreview();

            if (!autoTriggered)
            {
                StatusText = Strings.Instance.Stopped;
                return;
            }

            if (!AutoExportOnTimedStop)
            {
                StatusText = "已到达设定时长，已自动停止记录";
                return;
            }

            try
            {
                var filePath = ExportCurrentSessionData();
                StatusText = $"已到达设定时长，已自动停止并导出到：{filePath}";
            }
            catch (Exception ex)
            {
                StatusText = $"已自动停止，但导出失败：{ex.Message}";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"错误: {ex.Message}";
        }
        finally
        {
            _isStopping = false;
        }
    }

    private void ClearData()
    {
        if (IsRunning)
        {
            return;
        }

        _pingService.ClearResults();
        LatencyValues.Clear();
        PacketLossValues.Clear();
        ResetSessionStatistics();
        _testStopwatch.Reset();
        _testStartAt = null;
        _activeAutoStopDuration = null;
        _timedStopTriggered = false;
        TestStartTime = "--";
        TestDuration = "00:00:00";
        RefreshAutoStopPreview();
        StatusText = Strings.Instance.Ready;
    }

    private void ExportData()
    {
        try
        {
            var filePath = ExportCurrentSessionData();
            StatusText = $"已导出到：{filePath}";
        }
        catch (Exception ex)
        {
            StatusText = $"导出失败：{ex.Message}";
        }
    }

    private string ExportCurrentSessionData()
    {
        return _pingService.ExportToCsv(_testStopwatch.Elapsed, 0, _testStartAt);
    }

    private void UpdateDuration()
    {
        TestDuration = FormatTimeSpan(_testStopwatch.Elapsed);

        if (!_activeAutoStopDuration.HasValue)
        {
            return;
        }

        var remaining = _activeAutoStopDuration.Value - _testStopwatch.Elapsed;
        if (remaining <= TimeSpan.Zero)
        {
            AutoStopCountdown = "00:00:00";

            if (!_timedStopTriggered)
            {
                _timedStopTriggered = true;
                _ = StopPingCoreAsync(autoTriggered: true);
            }

            return;
        }

        AutoStopCountdown = FormatTimeSpan(remaining);
    }

    private void UpdateStatistics()
    {
        try
        {
            var stats = _testStartAt.HasValue
                ? _pingService.GetStatisticsSince(_testStartAt.Value)
                : _pingService.GetStatistics();

            var results = _testStartAt.HasValue
                ? _pingService.GetResultsSince(_testStartAt.Value)
                : _pingService.GetRecentResults();

            if (stats.TotalPings == 0)
            {
                ResetSessionStatistics();
                return;
            }

            TotalPings = stats.TotalPings.ToString(CultureInfo.InvariantCulture);
            PacketLoss = $"{stats.PacketLossRate:F1}%";
            PacketLossCount = stats.TimeoutCount.ToString(CultureInfo.InvariantCulture);

            if (stats.SuccessfulPings > 0)
            {
                AverageLatency = $"{stats.AverageLatency:F0}";
                MinLatency = stats.MinLatency.ToString(CultureInfo.InvariantCulture);
                MaxLatency = stats.MaxLatency.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                AverageLatency = "--";
                MinLatency = "--";
                MaxLatency = "--";
            }

            if (results.Count == 0)
            {
                CurrentLatency = "--";
                LatencyValues.Clear();
                PacketLossValues.Clear();
                return;
            }

            var latest = results.Last();
            CurrentLatency = latest.IsTimeout ? Strings.Instance.Timeout : latest.Latency.ToString(CultureInfo.InvariantCulture);

            var chartData = results.TakeLast(60).ToList();
            var latencyData = chartData.Select(r => r.IsTimeout ? 0.0 : r.Latency).Select(v => (double)v).ToList();
            var packetLossData = chartData.Select(r => r.IsTimeout ? 100.0 : 0.0).ToList();

            LatencyValues.Clear();
            foreach (var value in latencyData)
            {
                LatencyValues.Add(value);
            }

            PacketLossValues.Clear();
            foreach (var value in packetLossData)
            {
                PacketLossValues.Add(value);
            }
        }
        catch
        {
        }
    }

    private bool TryPrepareAutoStop(out TimeSpan? autoStopDuration, out string validationMessage)
    {
        autoStopDuration = null;
        validationMessage = string.Empty;

        if (!IsAutoStopEnabled)
        {
            return true;
        }

        if (!TryGetConfiguredAutoStopDuration(out var parsedDuration))
        {
            validationMessage = "自动停止时间无效，分钟和秒请填写 0-59，且总时长必须大于 0";
            return false;
        }

        autoStopDuration = parsedDuration;
        return true;
    }

    private void RefreshAutoStopPreview()
    {
        if (!IsAutoStopEnabled)
        {
            AutoStopCountdown = DisabledAutoStopText;
            return;
        }

        if (IsRunning && _activeAutoStopDuration.HasValue)
        {
            var remaining = _activeAutoStopDuration.Value - _testStopwatch.Elapsed;
            AutoStopCountdown = FormatTimeSpan(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
            return;
        }

        if (TryGetConfiguredAutoStopDuration(out var parsedDuration))
        {
            AutoStopCountdown = FormatTimeSpan(parsedDuration);
            return;
        }

        AutoStopCountdown = InvalidAutoStopText;
    }

    private bool TryGetConfiguredAutoStopDuration(out TimeSpan duration)
    {
        duration = TimeSpan.Zero;

        if (!TryParseTimePart(_autoStopHours, out var hours, 99))
        {
            return false;
        }

        if (!TryParseTimePart(_autoStopMinutes, out var minutes, 59))
        {
            return false;
        }

        if (!TryParseTimePart(_autoStopSeconds, out var seconds, 59))
        {
            return false;
        }

        duration = new TimeSpan(hours, minutes, seconds);
        return duration > TimeSpan.Zero;
    }

    private void SetAutoStopTimePart(ref string backingField, string value, string propertyName)
    {
        if (backingField == value)
        {
            return;
        }

        backingField = value;
        OnPropertyChanged(propertyName);
        OnPropertyChanged(nameof(AutoStopSummary));

        if (!IsRunning)
        {
            RefreshAutoStopPreview();
        }
    }

    private static string NormalizeTimePart(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var digits = new string(value.Where(char.IsDigit).Take(2).ToArray());
        return digits;
    }

    private static bool TryParseTimePart(string? text, out int value, int maxValue)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            value = 0;
            return true;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        return value >= 0 && value <= maxValue;
    }

    private static string FormatTimeSpan(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            duration = TimeSpan.Zero;
        }

        var totalHours = (int)duration.TotalHours;
        return $"{totalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}";
    }

    private void ResetSessionStatistics()
    {
        CurrentLatency = "--";
        AverageLatency = "--";
        MinLatency = "--";
        MaxLatency = "--";
        PacketLoss = "--";
        PacketLossCount = "0";
        TotalPings = "0";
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
