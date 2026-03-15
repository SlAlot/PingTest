namespace PingTest.Resources;

/// <summary>
/// 中文界面文本资源
/// </summary>
public sealed class Strings
{
    private static Strings? _instance;
    public static Strings Instance => _instance ??= new Strings();

    private Strings()
    {
    }

    public string AppTitle => "PingTest";
    public string Title => "PingTest";
    public string ByAuthor => "作者 SlAlot";

    public string TargetAddress => "目标地址";
    public string StartTest => "开始";
    public string StopTest => "停止";
    public string ExportData => "导出";
    public string ClearData => "清除";

    public string QuickNodes => "快速选择节点";

    public string CurrentLatencyLabel => "当前 (ms)";
    public string AvgLatencyLabel => "平均 (ms)";
    public string MaxLatencyLabel => "最大 (ms)";
    public string MinLatencyLabel => "最小 (ms)";
    public string PacketLoss => "丢包率 (%)";
    public string PacketLossCount => "丢包次数";
    public string TotalPings => "测试次数";
    public string TestStartTime => "开始测试时间";
    public string TestDuration => "测试时长";

    public string LatencyTrend => "延迟趋势图";
    public string Last60Seconds => "（最近60秒）";

    public string Ready => "就绪";
    public string Testing => "测试中...";
    public string Stopped => "已停止";
    public string Connecting => "正在连接...";
    public string Live => "实时";

    public string ExportTime => "导出时间";
    public string StartTime => "开始测试时间";
    public string Target => "目标地址";
    public string Statistics => "统计信息";
    public string AverageLatency => "平均延迟 (ms)";
    public string MaxLatency => "最大延迟 (ms)";
    public string MinLatency => "最小延迟 (ms)";
    public string PacketLossRate => "丢包百分比 (%)";
    public string TotalTests => "测试次数";
    public string Duration => "测试时长";
    public string Time => "时间";
    public string Latency => "延迟 (ms)";
    public string Status => "状态";
    public string Success => "成功";
    public string Timeout => "超时";
}
