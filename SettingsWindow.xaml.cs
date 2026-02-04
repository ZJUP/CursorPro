#pragma warning disable
using Microsoft.Win32;
using CursorTrackerPro.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using WpfAnimatedGif;
using System.Reflection;
using System.Diagnostics;
using WinForms = System.Windows.Forms;

namespace CursorTrackerPro
{
    public class ColorInfo { public string Name { get; set; } public Brush Brush { get; set; } }
    public class LibItem { public string Path { get; set; } }

    public partial class SettingsWindow : Window
    {
        private AppSettings _cfg;
        private WinForms.NotifyIcon _tray;
        private MainWindow _tracker;
        private string _libDir;
        private Storyboard _previewBlink;
        private Image _pvImgCn, _pvImgEnS, _pvImgEnC;
        private TextBlock _pvTxtCn, _pvTxtEnS, _pvTxtEnC;
        private WinForms.ToolStripMenuItem _menuPause;

        private string _logoPath;

        public SettingsWindow()
        {
            InitializeComponent();
            _cfg = AppSettings.Load();
            _libDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UserImages");
            if (!Directory.Exists(_libDir)) Directory.CreateDirectory(_libDir);

            // Logo 路径
            _logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.jpeg");

            // 设置窗口左上角图标 (WPF可以直接用大图，它会自动缩放)
            if (File.Exists(_logoPath))
            {
                try { this.Icon = new BitmapImage(new Uri(_logoPath)); } catch { }
            }

            _previewBlink = this.Resources["PreviewBlinkAnim"] as Storyboard;
            Storyboard.SetTarget(_previewBlink, PreviewCanvas);

            CreatePreviewElements();
            InitColors();
            InitFonts();
            LoadUI();
            RefreshLibrary();
            InitTray();
            CheckSystemSettings();
        }

        private void CreatePreviewElements()
        {
            _pvImgCn = new Image(); _pvImgEnS = new Image(); _pvImgEnC = new Image();
            _pvTxtCn = new TextBlock(); _pvTxtEnS = new TextBlock(); _pvTxtEnC = new TextBlock();
            CvsPreviewCn.Children.Add(_pvImgCn); CvsPreviewCn.Children.Add(_pvTxtCn);
            CvsPreviewEnSmall.Children.Add(_pvImgEnS); CvsPreviewEnSmall.Children.Add(_pvTxtEnS);
            CvsPreviewEnCaps.Children.Add(_pvImgEnC); CvsPreviewEnCaps.Children.Add(_pvTxtEnC);
        }
        private void InitColors()
        {
            var list = typeof(Colors).GetProperties(BindingFlags.Static | BindingFlags.Public)
                .Select(p => new ColorInfo { Name = p.Name, Brush = new SolidColorBrush((Color)p.GetValue(null)) }).ToList();
            ComboColorCn.ItemsSource = list; ComboColorEnSmall.ItemsSource = list; ComboColorEnCaps.ItemsSource = list;
        }
        private void InitFonts() { ComboFonts.ItemsSource = Fonts.SystemFontFamilies.OrderBy(f => f.Source); }

        private void LoadUI()
        {
            RadioImg.IsChecked = !_cfg.UseTextMode; RadioTxt.IsChecked = _cfg.UseTextMode;
            InputX.Text = _cfg.OffsetX.ToString(); InputY.Text = _cfg.OffsetY.ToString();

            UpdateImg(SetImgCn, _cfg.IconCn); TxtPathCn.Text = _cfg.IconCn;
            UpdateImg(SetImgEnSmall, _cfg.IconEnSmall); TxtPathEnSmall.Text = _cfg.IconEnSmall;
            UpdateImg(SetImgEnCaps, _cfg.IconEnCaps); TxtPathEnCaps.Text = _cfg.IconEnCaps;
            SliderScale.Value = _cfg.ImageScale;

            InputTxtCn.Text = _cfg.TxtCn; InputTxtEnSmall.Text = _cfg.TxtEnSmall; InputTxtEnCaps.Text = _cfg.TxtEnCaps;
            SetColor(ComboColorCn, _cfg.ColorCn); SetColor(ComboColorEnSmall, _cfg.ColorEnSmall); SetColor(ComboColorEnCaps, _cfg.ColorEnCaps);
            SliderFontSize.Value = _cfg.FontSize;

            ChkBlink.IsChecked = _cfg.EnableBlink; SliderBlink.Value = _cfg.BlinkSpeed;
            ChkBold.IsChecked = _cfg.FontBold; ChkItalic.IsChecked = _cfg.FontItalic; ChkShadow.IsChecked = _cfg.FontShadow;
            if (_cfg.FontFamily != null) ComboFonts.SelectedItem = ComboFonts.Items.Cast<FontFamily>().FirstOrDefault(f => f.Source == _cfg.FontFamily);
            UpdatePreview();
        }

        private void SetColor(ComboBox cb, string hex) { foreach (ColorInfo c in cb.Items) if (c.Brush.ToString() == hex) { cb.SelectedItem = c; return; } if (cb.Items.Count > 0) cb.SelectedIndex = 0; }
        private void UpdatePreview()
        {
            if (InputX == null) return;
            bool isText = RadioTxt.IsChecked == true;
            TabSettings.SelectedIndex = isText ? 1 : 0;
            int.TryParse(InputX.Text, out int x); int.TryParse(InputY.Text, out int y);
            Canvas.SetLeft(CvsPreviewCn, x); Canvas.SetTop(CvsPreviewCn, y);
            Canvas.SetLeft(CvsPreviewEnSmall, x); Canvas.SetTop(CvsPreviewEnSmall, y);
            Canvas.SetLeft(CvsPreviewEnCaps, x); Canvas.SetTop(CvsPreviewEnCaps, y);

            if (ChkBlink.IsChecked == true)
            {
                var anim = _previewBlink.Children[0] as DoubleAnimation;
                if (anim != null) anim.Duration = TimeSpan.FromSeconds(SliderBlink.Value);
                _previewBlink.Begin();
            }
            else { _previewBlink.Stop(); PreviewCanvas.Opacity = 1.0; }

            _pvImgCn.Visibility = _pvImgEnS.Visibility = _pvImgEnC.Visibility = isText ? Visibility.Collapsed : Visibility.Visible;
            _pvTxtCn.Visibility = _pvTxtEnS.Visibility = _pvTxtEnC.Visibility = isText ? Visibility.Visible : Visibility.Collapsed;

            if (isText)
            {
                ApplyTxtStyle(_pvTxtCn, InputTxtCn.Text, ComboColorCn.SelectedItem as ColorInfo);
                ApplyTxtStyle(_pvTxtEnS, InputTxtEnSmall.Text, ComboColorEnSmall.SelectedItem as ColorInfo);
                ApplyTxtStyle(_pvTxtEnC, InputTxtEnCaps.Text, ComboColorEnCaps.SelectedItem as ColorInfo);
            }
            else
            {
                UpdateImg(_pvImgCn, _cfg.IconCn); UpdateImg(_pvImgEnS, _cfg.IconEnSmall); UpdateImg(_pvImgEnC, _cfg.IconEnCaps);
                double s = SliderScale.Value;
                _pvImgCn.Width = _pvImgEnS.Width = _pvImgEnC.Width = 30 * s;
                _pvImgCn.Height = _pvImgEnS.Height = _pvImgEnC.Height = 30 * s;
            }
        }
        private void ApplyTxtStyle(TextBlock tb, string txt, ColorInfo c)
        {
            tb.Text = txt; tb.Foreground = c?.Brush ?? Brushes.Black; tb.FontSize = SliderFontSize.Value;
            if (ComboFonts.SelectedItem is FontFamily ff) tb.FontFamily = ff;
            tb.FontWeight = ChkBold.IsChecked == true ? FontWeights.Bold : FontWeights.Normal;
            tb.FontStyle = ChkItalic.IsChecked == true ? FontStyles.Italic : FontStyles.Normal;
            tb.Effect = ChkShadow.IsChecked == true ? new DropShadowEffect { BlurRadius = 2, ShadowDepth = 1, Color = Colors.White, Opacity = 1 } : null;
        }
        private void UpdateImg(Image img, string path)
        {
            ImageBehavior.SetAnimatedSource(img, null); img.Source = null;
            if (!File.Exists(path)) return;
            try
            {
                var bmp = new BitmapImage(); bmp.BeginInit(); bmp.UriSource = new Uri(path); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit();
                if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) ImageBehavior.SetAnimatedSource(img, bmp); else img.Source = bmp;
            }
            catch { }
        }
        private void Lib_MouseMove(object sender, System.Windows.Input.MouseEventArgs e) { if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed && sender is Image img && img.Tag is string path) DragDrop.DoDragDrop(img, new DataObject(DataFormats.StringFormat, path), DragDropEffects.Copy); }
        private void Img_Drop(object sender, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.StringFormat)) { string path = (string)e.Data.GetData(DataFormats.StringFormat); if (sender is Border border && border.Tag is string type) { if (type == "Cn") { _cfg.IconCn = path; TxtPathCn.Text = path; } else if (type == "EnSmall") { _cfg.IconEnSmall = path; TxtPathEnSmall.Text = path; } else if (type == "EnCaps") { _cfg.IconEnCaps = path; TxtPathEnCaps.Text = path; } UpdateImg(border.Child as Image, path); UpdatePreview(); } } }
        private void RefreshLibrary() { var files = Directory.GetFiles(_libDir, "*.*").Where(s => s.EndsWith(".gif") || s.EndsWith(".png") || s.EndsWith(".jpg")); ListLibrary.ItemsSource = files.Select(f => new LibItem { Path = f }).ToList(); }
        private void BtnUpload_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog();
            d.Filter = "Images|*.gif;*.png;*.jpg"; d.Multiselect = true;
            if (d.ShowDialog() == true)
            {
                int count = 0; foreach (var file in d.FileNames.Take(20)) { AddToLibrary(file); count++; }
                MessageBox.Show($"成功导入 {count} 张图片！");
            }
        }
        private void AddToLibrary(string path) { try { string dest = Path.Combine(_libDir, Path.GetFileName(path)); if (!File.Exists(dest)) File.Copy(path, dest); RefreshLibrary(); } catch { } }
        private void Lib_Del(object sender, System.Windows.Input.MouseButtonEventArgs e) { if (sender is Image i && i.Tag is string p) if (MessageBox.Show("删除?", "Del", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { try { i.Source = null; GC.Collect(); File.Delete(p); RefreshLibrary(); } catch { } } }
        private void Setting_Changed(object sender, RoutedEventArgs e) => UpdatePreview();
        private void Mode_Changed(object sender, RoutedEventArgs e) => UpdatePreview();
        private void Pos_Click(object sender, RoutedEventArgs e) { if ((sender as Button).Tag is string s) { var p = s.Split(','); InputX.Text = p[0]; InputY.Text = p[1]; } }
        private void BtnSel_Click(object sender, RoutedEventArgs e) { if (AskSingleFile(out string p) && sender is Button btn && btn.Tag is string tag) { AddToLibrary(p); if (tag == "Cn") { _cfg.IconCn = p; TxtPathCn.Text = p; } else if (tag == "EnSmall") { _cfg.IconEnSmall = p; TxtPathEnSmall.Text = p; } else { _cfg.IconEnCaps = p; TxtPathEnCaps.Text = p; } LoadUI(); } }
        private bool AskSingleFile(out string path) { var d = new OpenFileDialog { Filter = "Images|*.gif;*.png;*.jpg" }; if (d.ShowDialog() == true) { path = d.FileName; return true; } path = ""; return false; }

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            _cfg.UseTextMode = RadioTxt.IsChecked == true;
            int.TryParse(InputX.Text, out int x); _cfg.OffsetX = x; int.TryParse(InputY.Text, out int y); _cfg.OffsetY = y;
            _cfg.ImageScale = SliderScale.Value;
            _cfg.TxtCn = InputTxtCn.Text; _cfg.TxtEnSmall = InputTxtEnSmall.Text; _cfg.TxtEnCaps = InputTxtEnCaps.Text;
            _cfg.ColorCn = (ComboColorCn.SelectedItem as ColorInfo)?.Brush.ToString(); _cfg.ColorEnSmall = (ComboColorEnSmall.SelectedItem as ColorInfo)?.Brush.ToString(); _cfg.ColorEnCaps = (ComboColorEnCaps.SelectedItem as ColorInfo)?.Brush.ToString();
            _cfg.FontSize = SliderFontSize.Value; _cfg.EnableBlink = ChkBlink.IsChecked == true; _cfg.BlinkSpeed = SliderBlink.Value;
            _cfg.FontBold = ChkBold.IsChecked == true; _cfg.FontItalic = ChkItalic.IsChecked == true; _cfg.FontShadow = ChkShadow.IsChecked == true;
            if (ComboFonts.SelectedItem is FontFamily ff) _cfg.FontFamily = ff.Source;
            _cfg.Save();

            if (_tracker != null) _tracker.Close();
            _tracker = new MainWindow(_cfg); _tracker.Show();
            _tray.Visible = true; _menuPause.Text = "⏸️ 暂停 / Pause"; this.Hide();
        }

        private void InitTray()
        {
            _tray = new WinForms.NotifyIcon { Text = "Cursor Pro" };

            // --- 关键修改：自动缩放 Logo 逻辑 ---
            if (File.Exists(_logoPath))
            {
                try
                {
                    // 1. 读取原始图片
                    using (var originalBmp = new System.Drawing.Bitmap(_logoPath))
                    {
                        // 2. 强制缩小为 64x64 (托盘图标标准大尺寸)
                        // 这能确保即使原图是 550x550，也能在托盘完美显示
                        using (var resizedBmp = new System.Drawing.Bitmap(originalBmp, new System.Drawing.Size(64, 64)))
                        {
                            // 3. 转换为 Icon 句柄
                            IntPtr hIcon = resizedBmp.GetHicon();
                            _tray.Icon = System.Drawing.Icon.FromHandle(hIcon);
                        }
                    }
                }
                catch
                {
                    // 如果转换失败，回退到默认图标
                    _tray.Icon = System.Drawing.SystemIcons.Application;
                }
            }
            else
            {
                _tray.Icon = System.Drawing.SystemIcons.Application;
            }

            _tray.DoubleClick += (s, e) => { this.Show(); this.Activate(); };
            var m = new WinForms.ContextMenuStrip();
            m.Items.Add("⚙️ 设置 / Settings", null, (s, e) => { this.Show(); this.Activate(); });
            _menuPause = new WinForms.ToolStripMenuItem("⏸️ 暂停 / Pause");
            _menuPause.Click += (s, e) => TogglePause();
            m.Items.Add(_menuPause);
            m.Items.Add(new WinForms.ToolStripSeparator());
            m.Items.Add("❌ 退出 / Exit", null, (s, e) => { _tray.Dispose(); Application.Current.Shutdown(); });
            _tray.ContextMenuStrip = m;
        }

        private void TogglePause()
        {
            if (_tracker == null) return;
            bool isPaused = _tracker.IsPaused;
            if (isPaused) { _tracker.SetPaused(false); _menuPause.Text = "⏸️ 暂停 / Pause"; }
            else { _tracker.SetPaused(true); _menuPause.Text = "▶️ 恢复运行 / Resume"; }
        }

        private void CheckSystemSettings()
        {
            string exe = Process.GetCurrentProcess().MainModule.FileName;
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
            {
                if (key != null) ChkAutoStart.IsChecked = key.GetValue("CursorTrackerPro")?.ToString() == exe;
            }
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", false))
            {
                if (key != null)
                {
                    var val = key.GetValue(exe)?.ToString() ?? "";
                    ChkRunAsAdmin.IsChecked = val.Contains("RUNASADMIN");
                }
            }
        }
        private void BtnAutoStart_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (ChkAutoStart.IsChecked == true) key.SetValue("CursorTrackerPro", exe);
                    else key.DeleteValue("CursorTrackerPro", false);
                }
            }
            catch { MessageBox.Show("设置失败，请检查杀毒软件"); ChkAutoStart.IsChecked = !ChkAutoStart.IsChecked; }
        }
        private void BtnAdmin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers"))
                {
                    if (ChkRunAsAdmin.IsChecked == true) key.SetValue(exe, "~ RUNASADMIN");
                    else key.DeleteValue(exe, false);
                }
                MessageBox.Show("设置已保存，下次启动软件生效。");
            }
            catch { MessageBox.Show("设置失败"); ChkRunAsAdmin.IsChecked = !ChkRunAsAdmin.IsChecked; }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e) { if (_tray.Visible) { e.Cancel = true; this.Hide(); } }
    }
}