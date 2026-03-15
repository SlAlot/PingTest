using System.Windows;

namespace PingTest.Resources;

/// <summary>
/// 主题管理器
/// </summary>
public static class ThemeManager
{
    // 当前是否为深色主题
    public static bool IsDarkTheme { get; set; } = false;

    // 深色主题颜色
    public static class Dark
    {
        public static string Background => "#0B1220";
        public static string CardBackground => "#121A29";
        public static string Border => "#223048";
        public static string PrimaryText => "#F8FAFC";
        public static string SecondaryText => "#93A4BD";
        public static string AccentText => "#8AB4FF";
        public static string Success => "#60A5FA";
        public static string Error => "#FB7185";
        public static string Muted => "#5F7290";
        
        // 按钮渐变
        public static string PrimaryGradientStart => "#3B82F6";
        public static string PrimaryGradientEnd => "#3B82F6";
        public static string StopGradientStart => "#1D4ED8";
        public static string StopGradientEnd => "#2563EB";
        public static string ExportGradientStart => "#1E3A8A";
        public static string ExportGradientEnd => "#2563EB";
    }

    // 浅色主题颜色
    public static class Light
    {
        public static string Background => "#F4F8FF";
        public static string CardBackground => "#FFFFFF";
        public static string Border => "#D7E3F3";
        public static string PrimaryText => "#10233C";
        public static string SecondaryText => "#6B7B93";
        public static string AccentText => "#2F6BFF";
        public static string Success => "#2563EB";
        public static string Error => "#E11D48";
        public static string Muted => "#8A9AB2";
        
        // 按钮渐变
        public static string PrimaryGradientStart => "#2563EB";
        public static string PrimaryGradientEnd => "#2563EB";
        public static string StopGradientStart => "#DCEAFE";
        public static string StopGradientEnd => "#DCEAFE";
        public static string ExportGradientStart => "#EAF2FF";
        public static string ExportGradientEnd => "#EAF2FF";
    }

    // 获取当前主题颜色
    public static string GetBackground() => IsDarkTheme ? Dark.Background : Light.Background;
    public static string GetCardBackground() => IsDarkTheme ? Dark.CardBackground : Light.CardBackground;
    public static string GetBorder() => IsDarkTheme ? Dark.Border : Light.Border;
    public static string GetPrimaryText() => IsDarkTheme ? Dark.PrimaryText : Light.PrimaryText;
    public static string GetSecondaryText() => IsDarkTheme ? Dark.SecondaryText : Light.SecondaryText;
    public static string GetAccentText() => IsDarkTheme ? Dark.AccentText : Light.AccentText;
    public static string GetSuccess() => IsDarkTheme ? Dark.Success : Light.Success;
    public static string GetError() => IsDarkTheme ? Dark.Error : Light.Error;
    public static string GetMuted() => IsDarkTheme ? Dark.Muted : Light.Muted;

    public static string GetPrimaryGradientStart() => IsDarkTheme ? Dark.PrimaryGradientStart : Light.PrimaryGradientStart;
    public static string GetPrimaryGradientEnd() => IsDarkTheme ? Dark.PrimaryGradientEnd : Light.PrimaryGradientEnd;
    public static string GetStopGradientStart() => IsDarkTheme ? Dark.StopGradientStart : Light.StopGradientStart;
    public static string GetStopGradientEnd() => IsDarkTheme ? Dark.StopGradientEnd : Light.StopGradientEnd;
    public static string GetExportGradientStart() => IsDarkTheme ? Dark.ExportGradientStart : Light.ExportGradientStart;
    public static string GetExportGradientEnd() => IsDarkTheme ? Dark.ExportGradientEnd : Light.ExportGradientEnd;

    // 切换主题
    public static void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        ApplyTheme();
    }

    // 应用主题
    public static void ApplyTheme()
    {
        var app = Application.Current;
        if (app?.MainWindow == null) return;

        // 通过发送自定义消息来触发主题更新
        app.MainWindow.Tag = IsDarkTheme ? "Dark" : "Light";
    }
}
