#pragma warning disable
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CursorTrackerPro.Services;
using WpfAnimatedGif;

namespace CursorTrackerPro
{
    public enum State { Chinese, EnSmall, EnCaps }

    public partial class MainWindow : Window
    {
        private AppSettings _cfg;
        private CursorLocator _loc = new CursorLocator();
        private DpiHelper _dpi = new DpiHelper();
        private ImeDetector _ime = new ImeDetector();
        private DispatcherTimer _stateTimer = new DispatcherTimer();
        private Storyboard _blink;

        private State _curState = State.EnSmall;
        private State _lastState = State.EnSmall;
        private bool _firstRun = true;
        private bool _isPaused = false;

        // 修复字段警告：标记为可空
        private BitmapImage? _bmpCn, _bmpEnS, _bmpEnC;

        public MainWindow(AppSettings cfg)
        {
            InitializeComponent();
            _cfg = cfg;
            _blink = this.Resources["BlinkAnim"] as Storyboard;

            ApplySettings();

            CompositionTarget.Rendering += OnRender;
            _stateTimer.Interval = TimeSpan.FromMilliseconds(20);
            _stateTimer.Tick += OnStateCheck;
            _stateTimer.Start();
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            if (_isPaused) { this.Visibility = Visibility.Collapsed; _blink?.Stop(); }
            else { this.Visibility = Visibility.Visible; ApplySettings(); }
        }

        public bool IsPaused => _isPaused;

        private void ApplySettings()
        {
            if (_isPaused) return;

            if (!_cfg.UseTextMode)
            {
                ImgDisplay.Width = 30 * _cfg.ImageScale;
                ImgDisplay.Height = 30 * _cfg.ImageScale;
            }

            if (_cfg.EnableBlink && _blink != null)
            {
                var anim = _blink.Children[0] as DoubleAnimation;
                if (anim != null) anim.Duration = TimeSpan.FromSeconds(_cfg.BlinkSpeed);
                _blink.Begin();
            }
            else { _blink?.Stop(); RootGrid.Opacity = 1.0; }

            if (_cfg.UseTextMode)
            {
                ConImg.Visibility = Visibility.Collapsed; ConTxt.Visibility = Visibility.Visible;
                TxtDisplay.FontFamily = new FontFamily(_cfg.FontFamily);
                TxtDisplay.FontSize = _cfg.FontSize;
                TxtDisplay.FontWeight = _cfg.FontBold ? FontWeights.Bold : FontWeights.Normal;
                TxtDisplay.FontStyle = _cfg.FontItalic ? FontStyles.Italic : FontStyles.Normal;
                TxtDisplay.Effect = _cfg.FontShadow ? new DropShadowEffect { BlurRadius = 2, ShadowDepth = 1, Color = Colors.White, Opacity = 1 } : null;
            }
            else
            {
                ConTxt.Visibility = Visibility.Collapsed; ConImg.Visibility = Visibility.Visible;
                _bmpCn = LoadBmp(_cfg.IconCn); _bmpEnS = LoadBmp(_cfg.IconEnSmall); _bmpEnC = LoadBmp(_cfg.IconEnCaps);
            }
            UpdateContent();
        }

        private BitmapImage? LoadBmp(string p) { if (string.IsNullOrEmpty(p) || !File.Exists(p)) return null; try { var b = new BitmapImage(); b.BeginInit(); b.UriSource = new Uri(p); b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); return b; } catch { return null; } }

        private void OnRender(object? s, EventArgs e)
        {
            if (_isPaused) return;
            try
            {
                // 修复 CS0029：显式指定 System.Drawing.Point
                System.Drawing.Point raw = _loc.GetMousePosition();

                // 修复 CS1503：raw.X 是 int，可以直接传
                double scale = _dpi.GetScaleFactor(raw.X, raw.Y);
                this.Left = (raw.X / scale) + _cfg.OffsetX;
                this.Top = (raw.Y / scale) + _cfg.OffsetY;
            }
            catch { }
        }

        private void OnStateCheck(object? s, EventArgs e)
        {
            if (_isPaused) return;
            State newState;
            if (_ime.IsChinese()) newState = State.Chinese;
            else newState = _ime.IsCapsLock() ? State.EnCaps : State.EnSmall;

            if (newState != _curState || _firstRun)
            {
                _curState = newState;
                UpdateContent();
                _firstRun = false;
            }
        }

        private void UpdateContent()
        {
            if (_cfg.UseTextMode)
            {
                string txt = "", col = "";
                switch (_curState)
                {
                    case State.Chinese: txt = _cfg.TxtCn; col = _cfg.ColorCn; break;
                    case State.EnSmall: txt = _cfg.TxtEnSmall; col = _cfg.ColorEnSmall; break;
                    case State.EnCaps: txt = _cfg.TxtEnCaps; col = _cfg.ColorEnCaps; break;
                }
                TxtDisplay.Text = txt;
                TxtDisplay.Foreground = new BrushConverter().ConvertFromString(col) as Brush;
            }
            else
            {
                if (_firstRun || _lastState != _curState)
                {
                    ImageBehavior.SetAnimatedSource(ImgDisplay, null); ImgDisplay.Source = null;
                    BitmapImage? bmp = null; string path = "";
                    switch (_curState)
                    {
                        case State.Chinese: bmp = _bmpCn; path = _cfg.IconCn; break;
                        case State.EnSmall: bmp = _bmpEnS; path = _cfg.IconEnSmall; break;
                        case State.EnCaps: bmp = _bmpEnC; path = _cfg.IconEnCaps; break;
                    }
                    if (bmp != null)
                    {
                        if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) ImageBehavior.SetAnimatedSource(ImgDisplay, bmp);
                        else ImgDisplay.Source = bmp;
                    }
                    _lastState = _curState;
                }
            }
        }
    }
}