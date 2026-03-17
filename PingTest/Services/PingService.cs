using System.IO;
using System.Net.NetworkInformation;
using System.Text.Json;
using PingTest.Models;
using PingTest.Resources;

namespace PingTest.Services;

public class PingService : IDisposable
{
    private readonly List<PingResult> _results = [];
    private readonly object _lock = new();
    private readonly string _dataFilePath;
    private readonly System.Timers.Timer _saveTimer;
    private readonly ManualResetEventSlim _pauseEvent = new(true);

    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _pingTask;
    private bool _isRunning;
    private bool _isPaused;
    private string _targetAddress = string.Empty;
    private int _pingInterval = 1000;

    public bool IsRunning => _isRunning;
    public bool IsPaused => _isPaused;
    public string TargetAddress => _targetAddress;

    public int PingInterval
    {
        get => _pingInterval;
        set => _pingInterval = Math.Max(100, value);
    }

    public PingService()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var pingTestFolder = Path.Combine(appDataPath, "PingTest");
        Directory.CreateDirectory(pingTestFolder);
        _dataFilePath = Path.Combine(pingTestFolder, "ping_data.json");

        LoadData();

        _saveTimer = new System.Timers.Timer(60000);
        _saveTimer.Elapsed += (s, e) => SaveData();
        _saveTimer.Start();
    }

    private void LoadData()
    {
        try
        {
            if (!File.Exists(_dataFilePath))
            {
                return;
            }

            var json = File.ReadAllText(_dataFilePath);
            var data = JsonSerializer.Deserialize<List<PingResult>>(json);
            if (data == null)
            {
                return;
            }

            var cutoff = DateTime.Now.AddHours(-24);
            _results.AddRange(data.Where(r => r.Timestamp >= cutoff));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"加载数据失败: {ex.Message}");
        }
    }

    public void SaveData()
    {
        try
        {
            lock (_lock)
            {
                var json = JsonSerializer.Serialize(_results, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_dataFilePath, json);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"保存数据失败: {ex.Message}");
        }
    }

    public string ExportToCsv(TimeSpan duration, int pauseCount, DateTime? startTime = null, string? filePath = null)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            filePath = Path.Combine(documentsPath, $"PingTest_{timestamp}.csv");
        }

        var results = startTime.HasValue ? GetResultsSince(startTime.Value) : GetResults();
        var stats = BuildStatistics(results);
        var lines = new List<string>();
        var actualStartTime = startTime ?? results.OrderBy(r => r.Timestamp).FirstOrDefault()?.Timestamp;

        lines.Add("# PingTest 导出数据");
        lines.Add($"# {Strings.Instance.ExportTime}: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        lines.Add($"# {Strings.Instance.StartTime}: {(actualStartTime.HasValue ? actualStartTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "--")}");
        lines.Add($"# {Strings.Instance.Target}: {TargetAddress}");
        lines.Add($"# {Strings.Instance.Duration}: {duration:hh\\:mm\\:ss}");
        lines.Add("#");
        lines.Add($"# --- {Strings.Instance.Statistics} ---");
        lines.Add($"# {Strings.Instance.TotalTests}: {stats.TotalPings}");
        lines.Add($"# {Strings.Instance.AverageLatency}: {stats.AverageLatency:F1}");
        lines.Add($"# {Strings.Instance.MaxLatency}: {stats.MaxLatency}");
        lines.Add($"# {Strings.Instance.MinLatency}: {stats.MinLatency}");
        lines.Add($"# {Strings.Instance.PacketLossRate}: {stats.PacketLossRate:F1}%");
        lines.Add($"# {Strings.Instance.PacketLossCount}: {stats.TimeoutCount}");
        lines.Add("#");
        lines.Add($"{Strings.Instance.Time},{Strings.Instance.Target},{Strings.Instance.Latency},{Strings.Instance.Status}");

        foreach (var result in results)
        {
            var status = result.IsTimeout ? Strings.Instance.Timeout : Strings.Instance.Success;
            lines.Add($"{result.Timestamp:yyyy-MM-dd HH:mm:ss},{result.Target},{result.Latency},{status}");
        }

        File.WriteAllLines(filePath, lines);
        return filePath;
    }

    public IReadOnlyList<PingResult> GetResults()
    {
        lock (_lock)
        {
            return _results.ToList();
        }
    }

    public IReadOnlyList<PingResult> GetResultsSince(DateTime startTime)
    {
        lock (_lock)
        {
            return _results.Where(r => r.Timestamp >= startTime).ToList();
        }
    }

    public IReadOnlyList<PingResult> GetRecentResults()
    {
        var cutoff = DateTime.Now.AddHours(-24);
        lock (_lock)
        {
            return _results.Where(r => r.Timestamp >= cutoff).ToList();
        }
    }

    public void ClearResults()
    {
        lock (_lock)
        {
            _results.Clear();
        }

        try
        {
            if (File.Exists(_dataFilePath))
            {
                File.Delete(_dataFilePath);
            }
        }
        catch
        {
        }
    }

    public void PausePing()
    {
        if (!_isRunning || _isPaused)
        {
            return;
        }

        _isPaused = true;
        _pauseEvent.Reset();
    }

    public void ResumePing()
    {
        if (!_isRunning || !_isPaused)
        {
            return;
        }

        _isPaused = false;
        _pauseEvent.Set();
    }

    public async Task StartPingAsync(string targetAddress)
    {
        if (_isRunning)
        {
            await StopPingAsync();
        }

        _targetAddress = targetAddress;
        _cancellationTokenSource = new CancellationTokenSource();
        _isRunning = true;
        _isPaused = false;
        _pauseEvent.Set();

        _pingTask = Task.Run(() => PingLoopAsync(_cancellationTokenSource.Token));
    }

    public async Task StopPingAsync()
    {
        _isPaused = false;
        _pauseEvent.Set();
        _cancellationTokenSource?.Cancel();

        if (_pingTask != null)
        {
            try
            {
                await _pingTask;
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _pingTask = null;
            }
        }

        _isRunning = false;
        SaveData();
    }

    private async Task PingLoopAsync(CancellationToken cancellationToken)
    {
        using var ping = new Ping();

        while (!cancellationToken.IsCancellationRequested)
        {
            _pauseEvent.Wait(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var result = new PingResult
            {
                Target = _targetAddress,
                Timestamp = DateTime.Now
            };

            try
            {
                var reply = await ping.SendPingAsync(_targetAddress, 3000);
                result.Latency = reply.Status == IPStatus.Success ? (int)reply.RoundtripTime : -1;
            }
            catch (PingException)
            {
                result.Latency = -1;
            }
            catch (Exception)
            {
                result.Latency = -1;
            }

            lock (_lock)
            {
                _results.Add(result);
                var cutoff = DateTime.Now.AddHours(-24);
                _results.RemoveAll(r => r.Timestamp < cutoff);
            }

            try
            {
                await Task.Delay(_pingInterval, cancellationToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    public PingStatistics GetStatistics()
    {
        return BuildStatistics(GetRecentResults());
    }

    public PingStatistics GetStatisticsSince(DateTime startTime)
    {
        return BuildStatistics(GetResultsSince(startTime));
    }

    private static PingStatistics BuildStatistics(IReadOnlyCollection<PingResult> results)
    {
        var stats = new PingStatistics();
        if (results.Count == 0)
        {
            return stats;
        }

        var validResults = results.Where(r => !r.IsTimeout).ToList();
        var timeoutResults = results.Where(r => r.IsTimeout).ToList();

        stats.TotalPings = results.Count;
        stats.SuccessfulPings = validResults.Count;
        stats.TimeoutCount = timeoutResults.Count;

        if (validResults.Count > 0)
        {
            stats.AverageLatency = validResults.Average(r => r.Latency);
            stats.MinLatency = validResults.Min(r => r.Latency);
            stats.MaxLatency = validResults.Max(r => r.Latency);
        }

        stats.PacketLossRate = (double)timeoutResults.Count / results.Count * 100;
        return stats;
    }

    public void Dispose()
    {
        SaveData();
        _saveTimer.Stop();
        _saveTimer.Dispose();
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _pauseEvent.Dispose();
    }
}

public class PingStatistics
{
    public int TotalPings { get; set; }
    public int SuccessfulPings { get; set; }
    public int TimeoutCount { get; set; }
    public double AverageLatency { get; set; }
    public int MinLatency { get; set; }
    public int MaxLatency { get; set; }
    public double PacketLossRate { get; set; }
}
