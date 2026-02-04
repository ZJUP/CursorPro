using System;
using System.IO;
using System.Text.Json;

namespace CursorTrackerPro.Services
{
    public class AppSettings
    {
        private static readonly string ConfigPath = "settings.json";

        // --- 核心 ---
        public bool UseTextMode { get; set; } = false;
        public int OffsetX { get; set; } = 15;
        public int OffsetY { get; set; } = 15;

        // --- 图片模式 (升级为三态) ---
        public string IconCn { get; set; } = "";        // 中文
        public string IconEnSmall { get; set; } = "";   // 英文小写
        public string IconEnCaps { get; set; } = "";    // 英文大写
        public double ImageScale { get; set; } = 1.0;

        // --- 文字模式 (升级为三态) ---
        public string TxtCn { get; set; } = "中";
        public string TxtEnSmall { get; set; } = "en";
        public string TxtEnCaps { get; set; } = "EN";

        public string ColorCn { get; set; } = "#FF0000";     // 红
        public string ColorEnSmall { get; set; } = "#0000FF"; // 蓝
        public string ColorEnCaps { get; set; } = "#800080";  // 紫 (大写默认紫色区分)

        public double FontSize { get; set; } = 16.0;
        public bool EnableBlink { get; set; } = false;
        public double BlinkSpeed { get; set; } = 1.0;

        public bool FontBold { get; set; } = true;
        public bool FontItalic { get; set; } = false;
        public bool FontShadow { get; set; } = true;
        public string FontFamily { get; set; } = "Microsoft YaHei";

        public void Save() { try { File.WriteAllText(ConfigPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); } catch { } }
        public static AppSettings Load() { if (!File.Exists(ConfigPath)) return new AppSettings(); try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigPath)) ?? new AppSettings(); } catch { return new AppSettings(); } }
    }
}