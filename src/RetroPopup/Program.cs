using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Rendering;
using RetroPopup.Services;
using RetroPopup.UI;

namespace RetroPopup;

internal static class Program
{
    private const string MutexName = @"Local\RetroPopup_SingleInstance";
    internal const string ShowSettingsEventName = @"Local\RetroPopup_ShowSettings";

    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        bool trayArg = args.Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));
        bool settingsArg = args.Any(a => string.Equals(a, "--settings", StringComparison.OrdinalIgnoreCase));
        bool uninstallArg = args.Any(a => string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase));

        if (uninstallArg)
        {
            RunUninstall();
            return;
        }

        // Exe'nin yanına bağımsız uninstall.bat dosyasını (yoksa) yaz.
        UninstallerManager.EnsureUninstallBat();

        // Tek örnek: ikinci kez açılmaya çalışılırsa mevcut örneğe ayarları göstermesi söylenir.
        using var mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            if (!trayArg) SignalExistingInstance();
            return;
        }

        // Varsayılan dil her koşulda İngilizce; yeni yapılandırma dosyası İngilizce metinlerle oluşsun.
        Strings.ApplyLanguage(Strings.DefaultLanguageCode);
        var startupConfig = ConfigManager.Load();
        Strings.ApplyLanguage(startupConfig.Language);

        var context = new TrayApplicationContext();
        // --tray (otomatik başlangıç) sessizce tepside açılır; diğer durumlarda ayarlar gösterilir.
        bool openSettings = settingsArg || !trayArg;
        context.Start(openSettings);
        Application.Run(context);
    }

    private static void RunUninstall()
    {
        Strings.ApplyLanguage(Strings.DefaultLanguageCode);
        try { Strings.ApplyLanguage(ConfigManager.Load().Language); } catch { }

        if (UninstallerManager.TryLaunchUninstall()) return;

        MessageBox.Show(Strings.Get("Msg_UninstallManualBody"), Strings.Get("Msg_UninstallManualTitle"),
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static void SignalExistingInstance()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            if (EventWaitHandle.TryOpenExisting(ShowSettingsEventName, out var handle))
            {
                try { handle.Set(); } finally { handle.Dispose(); }
                return;
            }
            Thread.Sleep(100);
        }
    }

    public sealed class PopupForm : Form
    {
        private readonly PopupConfig _config;
        private readonly Image? _avatarImage;
        private readonly PopupRenderer _renderer;
        private readonly System.Windows.Forms.Timer animation = new() { Interval = 15 };
        private readonly System.Windows.Forms.Timer dismiss = new();
        private readonly int _snoozeMinutes;
        private readonly int _snoozeMinutes2;
        private readonly Action<int>? _snoozeRequested;
        private readonly Action? _actionInvoked;
        private readonly bool _snoozeReopened;
        private readonly ResolvedPopup? _resolved;
        private readonly Action<PopupActionItem>? _actionRequested;
        private readonly Action<PopupSnoozeItem>? _snoozeItemRequested;

        // Popup yaşam döngüsü olayları (zincir motoru dinler; test popup'ı dinlemez).
        public event Action? PopupOpened;
        public event Action? PopupClosed;
        public event Action? PopupAutoDismissed;
        public event Action<int>? PopupSnoozed;
        public event Action? PopupActionInvoked;
        public event Action? PopupSnoozeReopened;

        private int targetY;
        private bool closing;
        private bool _hoverClose;
        private int _hoverActionIndex = -1;
        private int _hoverSnoozeIndex = -1;
        private bool _hoverOverflow;
        private bool _blurEnabled;

        private const int BaseScreenWidth = 1920;
        private const int BaseScreenHeight = 1080;

        private float _scale = 1f;

        // Önbelleğe alınmış layered yüzey (32bpp premultiplied BGRA)
        private Bitmap? _canvas;
        private byte[]? _pixels;
        private IntPtr _memDc;
        private IntPtr _dib;
        private IntPtr _oldDib;
        private IntPtr _dibBits;
        private int _surfaceWidth;
        private int _surfaceHeight;

        // Zamana dayalı kaydırma animasyonu
        private int _slideFromY;
        private int _slideToY;
        private long _slideStartMs;
        private int _slideDurationMs;
        private Action? _slideDone;

        private int PopupWidth => Math.Max(320, (int)(_config.Width * _scale));
        private int PopupHeight => Math.Max(180, (int)(_config.Height * _scale));

        public PopupForm(PopupConfig config, int snoozeMinutes = 0, int snoozeMinutes2 = 0,
            Action<int>? snoozeRequested = null, Action? actionInvoked = null, bool snoozeReopened = false,
            ResolvedPopup? resolved = null,
            Action<PopupActionItem>? actionRequested = null,
            Action<PopupSnoozeItem>? snoozeItemRequested = null)
        {
            Icon = AppIcon.Create();
            _config = config;
            _snoozeReopened = snoozeReopened;
            _resolved = resolved;
            _actionRequested = actionRequested;
            _snoozeItemRequested = snoozeItemRequested;
            _snoozeMinutes = Math.Max(0, snoozeMinutes);
            // İki erteleme seçeneği aynıysa veya ilk seçenek yoksa ikincisi gösterilmez.
            _snoozeMinutes2 = _snoozeMinutes > 0 && snoozeMinutes2 > 0 && snoozeMinutes2 != _snoozeMinutes
                ? snoozeMinutes2
                : 0;
            _snoozeRequested = snoozeRequested;
            _actionInvoked = actionInvoked;
            _avatarImage = PopupRenderer.LoadImage(config.AvatarImagePath);

            if (_config.PlaySound && !string.IsNullOrWhiteSpace(config.SoundPath) && LaunchPolicy.LocalFileExists(config.SoundPath))
            {
                NotificationSound.Play(config.SoundPath);
            }

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            DoubleBuffered = true;

            var area = Screen.PrimaryScreen?.WorkingArea
                       ?? new Rectangle(0, 0, BaseScreenWidth, BaseScreenHeight);

            float scaleX = (float)area.Width / BaseScreenWidth;
            float scaleY = (float)area.Height / BaseScreenHeight;
            _scale = Math.Min(scaleX, scaleY);
            if (_scale <= 0) _scale = 1f;

            Width = PopupWidth;
            Height = PopupHeight;
            dismiss.Interval = Math.Max(1, _config.DisplaySeconds) * 1000;

            _renderer = new PopupRenderer(_config, _avatarImage, new Size(Width, Height), _scale)
            {
                ShowSnooze = _snoozeMinutes > 0,
                SnoozeText = SnoozeLabel(_snoozeMinutes),
                SnoozeText2 = _snoozeMinutes2 > 0 ? SnoozeLabel(_snoozeMinutes2) : string.Empty,
            };
            if (_resolved != null)
                _renderer.SetItems(_resolved.Actions, _resolved.Snoozes);

            SetLocation(area);

            animation.Tick += (_, _) => OnAnimationTick();
            dismiss.Tick += (_, _) =>
            {
                if (closing) return;
                PopupAutoDismissed?.Invoke();
                CloseAnimated();
            };

            Shown += (_, _) =>
            {
                // Sistem blur'u (SetWindowCompositionAttribute) UpdateLayeredWindow ile
                // birlikte siyah kutuya yol açtığı için kullanılmaz; cam efektleri
                // doğrudan renderer'da şeffaf katmanlarla çizilir.
                _blurEnabled = false;
                RenderFrame();

                int distance = Math.Abs(targetY - Top);
                int speed = Math.Max(1, _config.AnimationSpeed);
                int duration = (int)Math.Clamp(distance / (double)speed * 15.0, 120, 700);
                StartSlide(targetY, duration);

                // Pencere ilk kez ekrana çizildiğinde açılış olayı yayılır.
                if (_snoozeReopened) PopupSnoozeReopened?.Invoke();
                else PopupOpened?.Invoke();

                if (_config.DisplaySeconds > 0)
                    dismiss.Start();
            };

            MouseUp += (_, e) =>
            {
                // Kapanış animasyonu sürerken gelen ikinci tık işlemi tekrarlamasın.
                if (closing) return;
                if (e.Button != MouseButtons.Left) return;

                if (GetCloseRect().Contains(e.Location))
                {
                    PopupClosed?.Invoke();
                    CloseAnimated();
                    return;
                }

                foreach (var hit in _renderer.SnoozeHits)
                {
                    if (!hit.Rect.Contains(e.Location)) continue;
                    ActivateSnooze(hit);
                    return;
                }

                foreach (var hit in _renderer.ActionHits)
                {
                    if (!hit.Rect.Contains(e.Location)) continue;
                    ActivateAction(hit.Action, hit.ActionIndex);
                    return;
                }

                var overflow = _renderer.OverflowHit;
                if (overflow != null && overflow.Rect.Contains(e.Location))
                {
                    ShowOverflowMenu(overflow, e.Location);
                }
            };

            MouseMove += (_, e) =>
            {
                bool newHoverClose = GetCloseRect().Contains(e.Location);
                int newHoverAction = -1;
                foreach (var hit in _renderer.ActionHits)
                    if (hit.Rect.Contains(e.Location)) { newHoverAction = hit.ActionIndex; break; }
                int newHoverSnooze = -1;
                foreach (var hit in _renderer.SnoozeHits)
                    if (hit.Rect.Contains(e.Location)) { newHoverSnooze = hit.SnoozeIndex; break; }
                var overflow = _renderer.OverflowHit;
                bool newHoverOverflow = overflow != null && overflow.Rect.Contains(e.Location);
                if (_hoverClose != newHoverClose || _hoverActionIndex != newHoverAction ||
                    _hoverSnoozeIndex != newHoverSnooze || _hoverOverflow != newHoverOverflow)
                {
                    _hoverClose = newHoverClose;
                    _hoverActionIndex = newHoverAction;
                    _hoverSnoozeIndex = newHoverSnooze;
                    _hoverOverflow = newHoverOverflow;
                    RenderFrame();
                }
            };

            MouseLeave += (_, _) =>
            {
                if (_hoverClose || _hoverActionIndex >= 0 || _hoverSnoozeIndex >= 0 || _hoverOverflow)
                {
                    _hoverClose = false;
                    _hoverActionIndex = -1;
                    _hoverSnoozeIndex = -1;
                    _hoverOverflow = false;
                    RenderFrame();
                }
            };
        }

        // Popup açılırken kullanıcının aktif penceresinden odağı çalmasın:
        // Show() SW_SHOWNOACTIVATE ile açılır ve tıklamalar da odağı değiştirmez.
        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW (no alt-tab)
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE (focus çalma yok)
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Layered window is updated via UpdateLayeredWindow.
            if (!IsHandleCreated) return;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // no-op to avoid flicker/white edges
        }

        // ===== Per-pixel alpha layered window =====
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst,
            ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey,
            ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint usage,
            out IntPtr bits, IntPtr hSection, uint offset);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; public POINT(int x, int y) { X = x; Y = y; } }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE { public int cx; public int cy; public SIZE(int x, int y) { cx = x; cy = y; } }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public int biSize;
            public int biWidth;
            public int biHeight;
            public short biPlanes;
            public short biBitCount;
            public int biCompression;
            public int biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public int biClrUsed;
            public int biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public int bmiColors;
        }

        private const int ULW_ALPHA = 0x00000002;
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;
        private const int DIB_RGB_COLORS = 0;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        // ===== Yüzey yönetimi =====

        private void EnsureSurface()
        {
            int w = Math.Max(1, Width);
            int h = Math.Max(1, Height);
            if (_memDc != IntPtr.Zero && _surfaceWidth == w && _surfaceHeight == h) return;

            ReleaseSurface();

            IntPtr screenDc = GetDC(IntPtr.Zero);
            try
            {
                _memDc = CreateCompatibleDC(screenDc);

                var bmi = new BITMAPINFO();
                bmi.bmiHeader.biSize = Marshal.SizeOf<BITMAPINFOHEADER>();
                bmi.bmiHeader.biWidth = w;
                bmi.bmiHeader.biHeight = -h; // top-down
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0; // BI_RGB

                _dib = CreateDIBSection(screenDc, ref bmi, DIB_RGB_COLORS, out _dibBits, IntPtr.Zero, 0);
                if (_dib == IntPtr.Zero || _dibBits == IntPtr.Zero)
                    throw new InvalidOperationException("CreateDIBSection failed.");

                _oldDib = SelectObject(_memDc, _dib);
                _surfaceWidth = w;
                _surfaceHeight = h;

                _canvas?.Dispose();
                _canvas = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                _pixels = new byte[w * h * 4];
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private void ReleaseSurface()
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldDib != IntPtr.Zero) SelectObject(_memDc, _oldDib);
                if (_dib != IntPtr.Zero) DeleteObject(_dib);
                DeleteDC(_memDc);
            }

            _memDc = IntPtr.Zero;
            _dib = IntPtr.Zero;
            _oldDib = IntPtr.Zero;
            _dibBits = IntPtr.Zero;
            _surfaceWidth = 0;
            _surfaceHeight = 0;
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            animation.Stop();
            dismiss.Stop();
            ReleaseSurface();
            base.OnHandleDestroyed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animation.Dispose();
                dismiss.Dispose();
                _canvas?.Dispose();
                _canvas = null;
                _avatarImage?.Dispose();
                ReleaseSurface();
            }
            base.Dispose(disposing);
        }

        // ===== Çizim ve sunum =====

        /// <summary>
        /// İçeriği bir kez çizer, premultiplied alfa ile DIB yüzeyine kopyalar ve ekrana verir.
        /// </summary>
        private void RenderFrame()
        {
            if (!IsHandleCreated || Width <= 0 || Height <= 0) return;

            EnsureSurface();

            _renderer.HoverClose = _hoverClose;
            _renderer.HoverActionIndex = _hoverActionIndex;
            _renderer.HoverSnoozeIndex = _hoverSnoozeIndex;
            _renderer.HoverOverflow = _hoverOverflow;
            _renderer.BlurEnabled = _blurEnabled;

            Bitmap canvas = _canvas!;
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);
                _renderer.Draw(g);
            }

            // Format32bppPArgb belleği: BGRA, premultiplied. DIB ile birebir aynı düzen.
            int w = canvas.Width;
            int h = canvas.Height;
            int rowBytes = w * 4;
            BitmapData data = canvas.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = 0; y < h; y++)
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), _pixels!, y * rowBytes, rowBytes);
            }
            finally
            {
                canvas.UnlockBits(data);
            }

            Marshal.Copy(_pixels!, 0, _dibBits, rowBytes * h);
            Present();
        }

        /// <summary>
        /// Önbelleğe alınmış yüzeyi yeniden çizmeden mevcut konuma taşır.
        /// </summary>
        private void Present()
        {
            if (!IsHandleCreated || _memDc == IntPtr.Zero) return;

            IntPtr screenDc = GetDC(IntPtr.Zero);
            try
            {
                SIZE size = new(Width, Height);
                POINT pointSource = new(0, 0);
                POINT topPos = new(Left, Top);
                BLENDFUNCTION blend = new()
                {
                    BlendOp = AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = AC_SRC_ALPHA
                };

                UpdateLayeredWindow(Handle, screenDc, ref topPos, ref size, _memDc, ref pointSource, 0, ref blend, ULW_ALPHA);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        // ===== Animasyon =====

        private void StartSlide(int toY, int durationMs, Action? done = null)
        {
            _slideFromY = Top;
            _slideToY = toY;
            _slideStartMs = Environment.TickCount64;
            _slideDurationMs = Math.Max(1, durationMs);
            _slideDone = done;
            animation.Start();
        }

        private void OnAnimationTick()
        {
            double t = Math.Clamp((Environment.TickCount64 - _slideStartMs) / (double)_slideDurationMs, 0.0, 1.0);
            double eased = 1.0 - Math.Pow(1.0 - t, 3.0); // ease-out cubic
            int y = _slideFromY + (int)Math.Round((_slideToY - _slideFromY) * eased);

            Top = y;
            Present();

            if (t >= 1.0)
            {
                animation.Stop();
                Action? done = _slideDone;
                _slideDone = null;
                done?.Invoke();
            }
        }

        private void SetLocation(Rectangle area)
        {
            int margin = Scale(12);
            int x = _config.Position switch
            {
                "BottomLeft" => area.Left + margin,
                "TopRight" => area.Right - Width - margin,
                "TopLeft" => area.Left + margin,
                _ => area.Right - Width - margin,
            };

            int startY = _config.Position switch
            {
                "TopRight" or "TopLeft" => area.Top - Height - Scale(8),
                _ => area.Bottom + Scale(8),
            };

            targetY = _config.Position switch
            {
                "TopRight" or "TopLeft" => area.Top + margin,
                _ => area.Bottom - Height - margin,
            };

            Location = new Point(x, startY);
        }

        private int Scale(int baseValue) => (int)Math.Round(baseValue * _scale);

        private Rectangle GetCloseRect() => _renderer.CloseRect;

        private void ActivateSnooze(PopupSnoozeHit hit)
        {
            if (closing) return;
            if (_resolved != null)
            {
                PopupSnoozed?.Invoke(hit.Snooze.Seconds);
                var itemCallback = _snoozeItemRequested;
                CloseAnimated();
                itemCallback?.Invoke(hit.Snooze);
                return;
            }

            var callback = _snoozeRequested;
            int minutes = hit.SnoozeIndex == 0 ? _snoozeMinutes : _snoozeMinutes2;
            if (minutes <= 0) return;
            PopupSnoozed?.Invoke(minutes);
            CloseAnimated();
            callback?.Invoke(minutes);
        }

        private void ActivateAction(PopupActionItem action, int index)
        {
            if (closing) return;
            if (_resolved != null)
            {
                var itemCallback = _actionRequested;
                PopupActionInvoked?.Invoke();
                // Ertelemede popup geri geleceği için kapanmış sayılmaz.
                if (action.Kind != ReminderActionKind.Snooze) PopupClosed?.Invoke();
                CloseAnimated();
                itemCallback?.Invoke(action);
                return;
            }

            var callback = _actionInvoked;
            PopupActionInvoked?.Invoke();
            PopupClosed?.Invoke();
            CloseAnimated();
            callback?.Invoke();
        }

        private void ShowOverflowMenu(PopupOverflowHit overflow, Point location)
        {
            var menu = new ContextMenuStrip();
            foreach (int index in overflow.HiddenActionIndices)
            {
                if (index < 0 || index >= _renderer.ActionItems.Count) continue;
                var action = _renderer.ActionItems[index];
                var item = new ToolStripMenuItem(action.Label);
                int captured = index;
                item.Click += (_, _) => ActivateAction(action, captured);
                menu.Items.Add(item);
            }
            if (menu.Items.Count == 0) { menu.Dispose(); return; }
            // Menü açıkken süre dolup popup kapanmasın; menü kapanınca sayaç baştan başlar.
            dismiss.Stop();
            // Popup odak almadığı için menü dışarıdaki tıklamayı göremez; menü süresince
            // odak popup'a alınır (NotifyIcon'un tepsi menüsünde yaptığı gibi).
            IntPtr previousWindow = GetForegroundWindow();
            SetForegroundWindow(Handle);
            menu.Closed += (_, e) =>
            {
                if (IsDisposed || !IsHandleCreated) return;
                // Esc ile kapandıysa odak eski pencereye döner. Öğe seçildiyse dokunulmaz:
                // açılacak program öne gelebilsin.
                if (e.CloseReason != ToolStripDropDownCloseReason.ItemClicked && GetForegroundWindow() == Handle)
                    SetForegroundWindow(previousWindow);
                if (!closing && _config.DisplaySeconds > 0) dismiss.Start();
                BeginInvoke(new Action(menu.Dispose));
            };
            menu.Show(this, location);
        }

        private static string SnoozeLabel(int minutes) =>
            minutes >= 60 && minutes % 60 == 0 ? Strings.Get("SnoozeHour", minutes / 60) : Strings.Get("SnoozeMinute", minutes);

        public void Dismiss() => CloseAnimated();

        private void CloseAnimated()
        {
            if (closing) return;
            closing = true;
            dismiss.Stop();

            Rectangle area = Screen.PrimaryScreen?.WorkingArea
                             ?? new Rectangle(0, 0, BaseScreenWidth, BaseScreenHeight);
            int exitY = area.Bottom;
            StartSlide(exitY, 220, Close);
        }
    }
}
