namespace PingTest.Models;

/// <summary>
/// Ping 测试结果数据模型
/// </summary>
public class PingResult
{
    /// <summary>
    /// 时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// 延迟（毫秒），-1 表示超时/丢包
    /// </summary>
    public int Latency { get; set; }

    /// <summary>
    /// 是否丢包
    /// </summary>
    public bool IsTimeout => Latency < 0;

    /// <summary>
    /// 目标地址
    /// </summary>
    public string Target { get; set; } = string.Empty;
}
