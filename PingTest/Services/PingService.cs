using System.IO;
using System.Net.NetworkInformation;
using System.Text.Json;
using PingTest.Models;
using PingTest.Resources;

namespace PingTest.Services;

/// <summary>
/// Ping 测试服务
/// </summary>
public class PingService : IDisposable
{
    private readonly List<PingResult> _results = new();
    private readonly object _lock = new();
    private CancellationTokenSource? _cancellationTokenSource;
    private bool _isRunning;
    private bool _isPaused;
    private string _targetAddress = string.Empty;
    private int _pingInterval = 1000; // 默认 1 秒
    private readonly string _dataFilePath;
    private readonly System.Timers.Timer _saveTimer;
    private readonly ManualResetEventSlim _pauseEvent = new(true);

    /// <summary>
    /// 是否正在运行
    /// </summary>
    public bool IsRunning => _isRunning;

    /// <summary>
    /// 是否已暂停
    /// </summary>
    public bool IsPaused => _isPaused;

    /// <summary>
    /// 当前目标地址
    /// </summary>
    public string TargetAddress => _targetAddress;

    /// <summary>
    /// Ping 间隔（毫秒）
    /// </summary>
    public int PingInterval
    {
        get => _pingInterval;
        set => _pingInterval = Math.Max(100, value); // 最小 100ms
    }

    public PingService()
    {
        // 设置数据文件路径到用户文档目录
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var pingTestFolder = Path.Combine(appDataPath, "PingTest");
        Directory.CreateDirectory(pingTestFolder);
        _dataFilePath = Path.Combine(pingTestFolder, "ping_data.json");

        // 加载保存的数据
        LoadData();

        // 每分钟自动保存数据
        _saveTimer = new System.Timers.Timer(60000);
        _saveTimer.Elapsed += (s, e) => SaveData();
        _saveTimer.Start();
    }

    /// <summary>
    /// 加载保存的数据
    /// </summary>
    private void LoadData()
    {
        try
        {
            if (File.Exists(_dataFilePath))
            {
                var json = File.ReadAllText(_dataFilePath);
                var data = JsonSerializer.Deserialize<List<PingResult>>(json);
                if (data != null)
                {
                    // 只保留最近24小时的数据
                    var cutoff = DateTime.Now.AddHours(-24);
                    _results.AddRange(data.Where(r => r.Timestamp >= cutoff));
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"加载数据失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 保存数据到文件
    /// </summary>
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

    /// <summary>
    /// 导出数据到 CSV 文件
    /// </summary>
    public string ExportToCsv(TimeSpan duration, int pauseCount, DateTime? startTime = null, string? filePath = null)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            filePath = Path.Combine(documentsPath, $"PingTest_{timestamp}.csv");
        }

        var results = GetResults();
        var stats = GetStatistics();
        var lines = new List<string>();
        var actualStartTime = startTime ?? results.OrderBy(r => r.Timestamp).FirstOrDefault()?.Timestamp;

        // 添加统计信息头部
        lines.Add("# PingTest 导出数据");
        lines.Add($"# {Strings.Instance.ExportTime}: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        lines.Add($"# {Strings.Instance.StartTime}: {(actualStartTime.HasValue ? actualStartTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "--")}");
        lines.Add($"# {Strings.Instance.Target}: {TargetAddress}");
        lines.Add($"# {Strings.Instance.Duration}: {duration:hh\\:mm\\:ss}");
        lines.Add($"#");
        lines.Add($"# --- {Strings.Instance.Statistics} ---");
        lines.Add($"# {Strings.Instance.TotalTests}: {stats.TotalPings}");
        lines.Add($"# {Strings.Instance.AverageLatency}: {stats.AverageLatency:F1}");
        lines.Add($"# {Strings.Instance.MaxLatency}: {stats.MaxLatency}");
        lines.Add($"# {Strings.Instance.MinLatency}: {stats.MinLatency}");
        lines.Add($"# {Strings.Instance.PacketLossRate}: {stats.PacketLossRate:F1}%");
        lines.Add($"# {Strings.Instance.PacketLossCount}: {stats.TimeoutCount}");
        lines.Add($"#");
        
        // 添加 CSV 表头
        lines.Add($"{Strings.Instance.Time},{Strings.Instance.Target},{Strings.Instance.Latency},{Strings.Instance.Status}");

        foreach (var result in results)
        {
            var status = result.IsTimeout ? Strings.Instance.Timeout : Strings.Instance.Success;
            lines.Add($"{result.Timestamp:yyyy-MM-dd HH:mm:ss},{result.Target},{result.Latency},{status}");
        }

        File.WriteAllLines(filePath, lines);
        return filePath;
    }

    /// <summary>
    /// 获取所有测试结果
    /// </summary>
    public IReadOnlyList<PingResult> GetResults()
    {
        lock (_lock)
        {
            return _results.ToList();
        }
    }

    /// <summary>
    /// 获取最近24小时的数据
    /// </summary>
    public IReadOnlyList<PingResult> GetRecentResults()
    {
        var cutoff = DateTime.Now.AddHours(-24);
        lock (_lock)
        {
            return _results.Where(r => r.Timestamp >= cutoff).ToList();
        }
    }

    /// <summary>
    /// 清空所有数据
    /// </summary>
    public void ClearResults()
    {
        lock (_lock)
        {
            _results.Clear();
        }
        // 删除保存的数据文件
        try
        {
            if (File.Exists(_dataFilePath))
            {
                File.Delete(_dataFilePath);
            }
        }
        catch { }
    }

    /// <summary>
    /// 暂停 Ping 测试
    /// </summary>
    public void PausePing()
    {
        if (_isRunning && !_isPaused)
        {
            _isPaused = true;
            _pauseEvent.Reset();
        }
    }

    /// <summary>
    /// 恢复 Ping 测试
    /// </summary>
    public void ResumePing()
    {
        if (_isRunning && _isPaused)
        {
            _isPaused = false;
            _pauseEvent.Set();
        }
    }

    /// <summary>
    /// 开始 Ping 测试
    /// </summary>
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

        _ = Task.Run(async () => await PingLoopAsync(_cancellationTokenSource.Token));
    }

    /// <summary>
    /// 停止 Ping 测试
    /// </summary>
    public async Task StopPingAsync()
    {
        _isPaused = false;
        _pauseEvent.Set();
        _cancellationTokenSource?.Cancel();
        _isRunning = false;
        SaveData(); // 停止时保存数据
        await Task.CompletedTask;
    }

    /// <summary>
    /// Ping 循环
    /// </summary>
    private async Task PingLoopAsync(CancellationToken cancellationToken)
    {
        using var ping = new Ping();

        while (!cancellationToken.IsCancellationRequested)
        {
            // 等待恢复信号（如果已暂停）
            _pauseEvent.Wait(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                break;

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
                // 清理超过24小时的数据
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

    /// <summary>
    /// 获取统计信息
    /// </summary>
    public PingStatistics GetStatistics()
    {
        var stats = new PingStatistics();
        var results = GetRecentResults();

        if (results.Count == 0)
            return stats;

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

        stats.PacketLossRate = results.Count > 0 
            ? (double)timeoutResults.Count / results.Count * 100 
            : 0;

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

/// <summary>
/// Ping 统计数据
/// </summary>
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
