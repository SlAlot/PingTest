using System;
using System.Windows;
using System.Windows.Media;

namespace PingTest;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ConfigureDefaultFont();
    }

    private void ConfigureDefaultFont()
    {
        try
        {
            var preferredFonts = new[]
            {
                "Microsoft YaHei UI",
                "Microsoft YaHei",
                "微软雅黑",
                "Segoe UI",
                "SimHei"
            };

            foreach (var fontName in preferredFonts)
            {
                var font = new FontFamily(fontName);
                if (font.FamilyNames.Count > 0)
                {
                    Resources["DefaultFont"] = font;
                    return;
                }
            }
        }
        catch
        {
        }
    }
}

