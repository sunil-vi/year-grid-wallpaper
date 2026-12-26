using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace YearGridWidget
{
    static class Native
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct PROCESS_POWER_THROTTLING_STATE
        {
            public uint Version;
            public uint ControlMask;
            public uint StateMask;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public uint BatteryLifeTime;
            public uint BatteryFullLifeTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("gdi32.dll")]
        public static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string className, string windowTitle);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        public static long GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            return GetWindowLongPtr64(hWnd, nIndex).ToInt64();
        }

        public static void SetWindowLongPtr(IntPtr hWnd, int nIndex, long dwNewLong)
        {
            SetWindowLongPtr64(hWnd, nIndex, new IntPtr(dwNewLong));
        }

        [DllImport("user32.dll")]
        public static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("shell32.dll")]
        public static extern int SHQueryUserNotificationState(out int pquns);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool K32EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetProcessInformation(IntPtr hProcess, int ProcessInformationClass, ref PROCESS_POWER_THROTTLING_STATE ProcessInformation, int ProcessInformationSize);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;

        public const long WS_CHILD = 0x40000000L;
        public const long WS_VISIBLE = 0x10000000L;
        public const long WS_POPUP = 0x80000000L;
        public const long WS_CAPTION = 0x00C00000L;
        public const long WS_THICKFRAME = 0x00040000L;
        public const long WS_CLIPSIBLINGS = 0x04000000L;

        public const long WS_EX_TRANSPARENT = 0x00000020L;
        public const long WS_EX_TOOLWINDOW = 0x00000080L;
        public const long WS_EX_LAYERED = 0x00080000L;
        public const long WS_EX_NOACTIVATE = 0x08000000L;
        public const uint LWA_ALPHA = 0x00000002;

        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_FRAMECHANGED = 0x0020;

        public const int WM_NCHITTEST = 0x0084;
        public const int HTTRANSPARENT = -1;

        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

        public static string GetWindowClass(IntPtr hWnd)
        {
            var sb = new StringBuilder(128);
            GetClassName(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static bool EnableEcoQoS()
        {
            try
            {
                var state = new PROCESS_POWER_THROTTLING_STATE
                {
                    Version = 1,
                    ControlMask = 1, // PROCESS_POWER_THROTTLING_EXECUTION_SPEED
                    StateMask = 1    // EcoQoS ON
                };
                return SetProcessInformation(GetCurrentProcess(), 4, ref state, Marshal.SizeOf(typeof(PROCESS_POWER_THROTTLING_STATE)));
            }
            catch
            {
                return false;
            }
        }

        public static void TrimMemory()
        {
            try
            {
                GC.Collect(2, GCCollectionMode.Optimized, false);
                GC.WaitForPendingFinalizers();
                K32EmptyWorkingSet(GetCurrentProcess());
            }
            catch { }
        }

        public static bool IsDesktopVisible()
        {
            IntPtr desk = OpenInputDesktop(0, false, 0x0001);
            if (desk == IntPtr.Zero) return false;
            CloseDesktop(desk);

            int state;
            if (SHQueryUserNotificationState(out state) == 0)
            {
                // 5 = QUNS_ACCEPTS_NOTIFICATIONS, 6 = QUNS_QUIET_TIME (Do Not Disturb)
                return state == 5 || state == 6;
            }
            return true;
        }

        public static bool IsLowBatteryOrSaver()
        {
            SYSTEM_POWER_STATUS sps;
            if (GetSystemPowerStatus(out sps))
            {
                if (sps.SystemStatusFlag == 1) return true;
                if (sps.ACLineStatus == 0 && sps.BatteryLifePercent < 20 && sps.BatteryLifePercent != 255) return true;
            }
            return false;
        }

        public static Size GetPhysicalPrimarySize()
        {
            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc != IntPtr.Zero)
            {
                try
                {
                    int w = GetDeviceCaps(hdc, 118); // DESKTOPHORZRES
                    int h = GetDeviceCaps(hdc, 117); // DESKTOPVERTRES
                    if (w > 0 && h > 0) return new Size(w, h);
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, hdc);
                }
            }
            return new Size(Math.Max(800, GetSystemMetrics(0)), Math.Max(600, GetSystemMetrics(1)));
        }

        public struct DesktopHost
        {
            public IntPtr Parent;
            public IntPtr InsertAfter;
            public bool IsModernRaised;
        }

        public static DesktopHost FindDesktopHost()
        {
            var host = new DesktopHost { Parent = IntPtr.Zero, InsertAfter = IntPtr.Zero, IsModernRaised = false };

            IntPtr progman = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);
            if (progman == IntPtr.Zero) return host;

            IntPtr result;
            SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(0x1), 0, 1000, out result);

            // Windows 11 24H2+ (Build 26100+): SHELLDLL_DefView and WorkerW are both children of Progman
            IntPtr defViewChild = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (defViewChild != IntPtr.Zero)
            {
                IntPtr workerChild = FindWindowEx(progman, defViewChild, "WorkerW", null);
                if (workerChild != IntPtr.Zero)
                {
                    host.Parent = progman;
                    host.InsertAfter = defViewChild;
                    host.IsModernRaised = true;
                    return host;
                }
            }

            // Classic Windows 10 / Windows 11 22H2-23H2 fallback: top-level WorkerW behind SHELLDLL_DefView
            IntPtr workerClassic = IntPtr.Zero;
            EnumWindows((top, lp) =>
            {
                IntPtr dv = FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (dv != IntPtr.Zero)
                {
                    workerClassic = FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            if (workerClassic != IntPtr.Zero)
            {
                host.Parent = workerClassic;
                host.InsertAfter = IntPtr.Zero;
            }
            return host;
        }
    }

    enum UpdateMode
    {
        Auto,
        Live1s,
        Eco1m,
        Paused
    }

    sealed class YearGridRenderer : IDisposable
    {
        private readonly string _monoName;
        private readonly string _sansName;
        private readonly string _tzLabel;

        // Palette (GitHub Dark Default)
        private readonly Color _cBg = ColorTranslator.FromHtml("#0d1117");
        private readonly Color _cCardBorder = ColorTranslator.FromHtml("#21262d");
        private readonly Color _cTrackBg = ColorTranslator.FromHtml("#161b22");
        private readonly Color _cTrackBorder = ColorTranslator.FromHtml("#262c36");
        private readonly Color _cEmptyFill = ColorTranslator.FromHtml("#161b22");
        private readonly Color _cEmptyBorder = ColorTranslator.FromHtml("#21262d");
        private readonly Color _cGreen1 = ColorTranslator.FromHtml("#0e4429");
        private readonly Color _cGreen2 = ColorTranslator.FromHtml("#006d32");
        private readonly Color _cGreen3 = ColorTranslator.FromHtml("#26a641");
        private readonly Color _cGreen4 = ColorTranslator.FromHtml("#39d353");
        private readonly Color _cGlow1 = Color.FromArgb(55, 0x39, 0xd3, 0x53);
        private readonly Color _cGlow1Dim = Color.FromArgb(24, 0x39, 0xd3, 0x53);
        private readonly Color _cGlow2 = Color.FromArgb(25, 0x39, 0xd3, 0x53);
        private readonly Color _cCellStroke = Color.FromArgb(14, 255, 255, 255);
        private readonly Color _cTextPrimary = ColorTranslator.FromHtml("#f0f6fc");
        private readonly Color _cTextMuted = ColorTranslator.FromHtml("#a5b1bd");
        private readonly Color _cTextDim = ColorTranslator.FromHtml("#8b949e");
        private readonly Color _cTodayBorder = Color.FromArgb(235, 0xe6, 0xed, 0xf3);

        private readonly SolidBrush _bBg;
        private readonly SolidBrush _bPrimary;
        private readonly SolidBrush _bMuted;
        private readonly SolidBrush _bDim;
        private readonly SolidBrush _bAccent;
        private readonly SolidBrush _bTrack;
        private readonly SolidBrush _bEmpty;
        private readonly SolidBrush[] _bGreens;
        private readonly SolidBrush _bGlow1;
        private readonly SolidBrush _bGlow1Dim;
        private readonly SolidBrush _bGlow2;

        private readonly Pen _pCardBorder;
        private readonly Pen _pTrackBorder;
        private readonly Pen _pEmptyBorder;
        private readonly Pen _pPassedBorder;
        private readonly Pen _pTodayBorder;

        private readonly StringFormat _sfLeft;
        private readonly StringFormat _sfRight;
        private readonly StringFormat _sfCenter;
        private readonly StringFormat _sfMidLeft;

        // Cached resolution-scaled fonts
        private float _fontScale = -1f;
        private Font _fYearTitle, _fHeaderSub, _fClock, _fClockSec, _fClockTz;
        private Font _fAxisLabel, _fLegend, _fProgLabel, _fProgBig, _fProgRight;
        private Font _fSubLabel, _fSubVal, _fQuote;

        // Cached daily base canvas (Format24bppRgb: no alpha overhead)
        private string _cachedKey = "";
        private Bitmap _canvas;
        private Graphics _g;
        private Bitmap _todayPatch;
        private int _todayPatchX, _todayPatchY;
        private int _lastTodayMinute = -1;

        // Layout metrics for dirty-rect invalidation
        private float _s, _contentX, _cardW, _headerY, _headerH, _cellRadius;
        private float _progY, _yearPctX, _barY, _barH;
        private float _subsY, _subW, _subGap, _subBarH;
        private RectangleF _todayRect;
        private DateTime _yearStart, _yearEnd, _monthStart, _monthEnd, _dayStart, _dayEnd;
        private int _width, _height;

        public Rectangle DirtyClock { get; private set; }
        public Rectangle DirtyYearProg { get; private set; }
        public Rectangle DirtySubs { get; private set; }
        public Rectangle DirtyToday { get; private set; }
        public Bitmap Canvas { get { return _canvas; } }

        public YearGridRenderer()
        {
            _monoName = ResolveFont(new[] { "JetBrains Mono", "Cascadia Mono", "Consolas" });
            _sansName = ResolveFont(new[] { "Segoe UI Variable Display", "Segoe UI", "Arial" });

            var tz = TimeZoneInfo.Local;
            if (tz.Id == "India Standard Time")
            {
                _tzLabel = "IST";
            }
            else
            {
                var off = tz.GetUtcOffset(DateTime.Now);
                string sign = off.TotalMinutes >= 0 ? "+" : "-";
                _tzLabel = string.Format(CultureInfo.InvariantCulture, "UTC{0}{1:D2}:{2:D2}", sign, Math.Abs(off.Hours), Math.Abs(off.Minutes));
            }

            _bBg = new SolidBrush(_cBg);
            _bPrimary = new SolidBrush(_cTextPrimary);
            _bMuted = new SolidBrush(_cTextMuted);
            _bDim = new SolidBrush(_cTextDim);
            _bAccent = new SolidBrush(_cGreen4);
            _bTrack = new SolidBrush(_cTrackBg);
            _bEmpty = new SolidBrush(_cEmptyFill);
            _bGreens = new[]
            {
                new SolidBrush(_cGreen1),
                new SolidBrush(_cGreen2),
                new SolidBrush(_cGreen3),
                new SolidBrush(_cGreen4)
            };
            _bGlow1 = new SolidBrush(_cGlow1);
            _bGlow1Dim = new SolidBrush(_cGlow1Dim);
            _bGlow2 = new SolidBrush(_cGlow2);

            _pCardBorder = new Pen(_cCardBorder, 1.2f);
            _pTrackBorder = new Pen(_cTrackBorder, 1.0f);
            _pEmptyBorder = new Pen(_cEmptyBorder, 1.0f);
            _pPassedBorder = new Pen(_cCellStroke, 0.8f);
            _pTodayBorder = new Pen(_cTodayBorder, 1.75f);

            _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near };
            _sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near };
            _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
            _sfMidLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        }

        private static string ResolveFont(string[] candidates)
        {
            using (var ifc = new InstalledFontCollection())
            {
                var families = ifc.Families;
                foreach (var c in candidates)
                {
                    foreach (var fam in families)
                    {
                        if (string.Equals(fam.Name, c, StringComparison.OrdinalIgnoreCase))
                            return fam.Name;
                    }
                }
            }
            return "Consolas";
        }

        private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
        {
            var path = new GraphicsPath();
            float d = Math.Min(r * 2f, Math.Min(w, h));
            if (d <= 0.1f)
            {
                path.AddRectangle(new RectangleF(x, y, w, h));
                return path;
            }
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Color BlendColor(Color bg, Color fg, float t)
        {
            if (t <= 0f) return bg;
            if (t >= 1f) return fg;
            int r = (int)Math.Round(bg.R + (fg.R - bg.R) * t);
            int g = (int)Math.Round(bg.G + (fg.G - bg.G) * t);
            int b = (int)Math.Round(bg.B + (fg.B - bg.B) * t);
            return Color.FromArgb(255, r, g, b);
        }

        private static void DrawRoundedRectProgress(Graphics g, Pen pen, float x, float y, float w, float h, float r, float progress)
        {
            if (progress <= 0.001f) return;
            if (progress >= 0.999f)
            {
                using (var full = RoundedRect(x, y, w, h, r)) g.DrawPath(pen, full);
                return;
            }
            float cr = Math.Min(r, Math.Min(w / 2f, h / 2f));
            float d = cr * 2f;
            float topStraight = Math.Max(0f, w - d);
            float sideStraight = Math.Max(0f, h - d);
            float halfTop = topStraight / 2f;
            float arcLen = (float)(Math.PI * 0.5 * cr);
            float totalLen = 2f * (topStraight + sideStraight) + 4f * arcLen;
            float rem = totalLen * Math.Min(1f, Math.Max(0f, progress));

            using (var path = new GraphicsPath())
            {
                // 1. Top-right half
                if (rem > 0f && halfTop > 0f)
                {
                    float seg = Math.Min(rem, halfTop);
                    path.AddLine(x + w / 2f, y, x + w / 2f + seg, y);
                    rem -= seg;
                }
                // 2. Top-right arc (-90 -> 0)
                if (rem > 0f && arcLen > 0f)
                {
                    float seg = Math.Min(rem, arcLen);
                    path.AddArc(x + w - d, y, d, d, -90f, 90f * (seg / arcLen));
                    rem -= seg;
                }
                // 3. Right edge
                if (rem > 0f && sideStraight > 0f)
                {
                    float seg = Math.Min(rem, sideStraight);
                    path.AddLine(x + w, y + cr, x + w, y + cr + seg);
                    rem -= seg;
                }
                // 4. Bottom-right arc (0 -> 90)
                if (rem > 0f && arcLen > 0f)
                {
                    float seg = Math.Min(rem, arcLen);
                    path.AddArc(x + w - d, y + h - d, d, d, 0f, 90f * (seg / arcLen));
                    rem -= seg;
                }
                // 5. Bottom edge
                if (rem > 0f && topStraight > 0f)
                {
                    float seg = Math.Min(rem, topStraight);
                    path.AddLine(x + w - cr, y + h, x + w - cr - seg, y + h);
                    rem -= seg;
                }
                // 6. Bottom-left arc (90 -> 180)
                if (rem > 0f && arcLen > 0f)
                {
                    float seg = Math.Min(rem, arcLen);
                    path.AddArc(x, y + h - d, d, d, 90f, 90f * (seg / arcLen));
                    rem -= seg;
                }
                // 7. Left edge
                if (rem > 0f && sideStraight > 0f)
                {
                    float seg = Math.Min(rem, sideStraight);
                    path.AddLine(x, y + h - cr, x, y + h - cr - seg);
                    rem -= seg;
                }
                // 8. Top-left arc (180 -> 270)
                if (rem > 0f && arcLen > 0f)
                {
                    float seg = Math.Min(rem, arcLen);
                    path.AddArc(x, y, d, d, 180f, 90f * (seg / arcLen));
                    rem -= seg;
                }
                // 9. Top-left half
                if (rem > 0f && halfTop > 0f)
                {
                    float seg = Math.Min(rem, halfTop);
                    path.AddLine(x + cr, y, x + cr + seg, y);
                }
                g.DrawPath(pen, path);
            }
        }

        private static string FormatRemaining(TimeSpan ts, bool includeSeconds)
        {
            if (ts.TotalSeconds < 0) ts = TimeSpan.Zero;
            int d = (int)Math.Floor(ts.TotalDays);
            int h = ts.Hours;
            int m = ts.Minutes;
            int sec = ts.Seconds;

            if (includeSeconds)
            {
                if (d > 0) return string.Format(CultureInfo.InvariantCulture, "{0}d {1:D2}h {2:D2}m {3:D2}s left", d, h, m, sec);
                if (h > 0) return string.Format(CultureInfo.InvariantCulture, "{0}h {1:D2}m {2:D2}s left", h, m, sec);
                if (m > 0) return string.Format(CultureInfo.InvariantCulture, "{0}m {1:D2}s left", m, sec);
                return string.Format(CultureInfo.InvariantCulture, "{0}s left", sec);
            }
            else
            {
                if (d > 0) return string.Format(CultureInfo.InvariantCulture, "{0}d {1:D2}h {2:D2}m left", d, h, m);
                if (h > 0) return string.Format(CultureInfo.InvariantCulture, "{0}h {1:D2}m left", h, m);
                return string.Format(CultureInfo.InvariantCulture, "{0}m left", m);
            }
        }

        private void EnsureFonts(float s)
        {
            if (_fYearTitle != null && Math.Abs(_fontScale - s) < 0.0001f) return;
            DisposeFonts();
            _fYearTitle = new Font(_sansName, 38f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fHeaderSub = new Font(_monoName, 16f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fClock = new Font(_monoName, 38f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fClockSec = new Font(_monoName, 23f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fClockTz = new Font(_monoName, 15f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fAxisLabel = new Font(_sansName, 15f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fLegend = new Font(_monoName, 14.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fProgLabel = new Font(_monoName, 15f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fProgBig = new Font(_monoName, 21f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fProgRight = new Font(_monoName, 16f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fSubLabel = new Font(_monoName, 14f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fSubVal = new Font(_monoName, 14.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fQuote = new Font(_monoName, 15.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);

            _pCardBorder.Width = 1.2f * s;
            _pTrackBorder.Width = 1.0f * s;
            _pEmptyBorder.Width = 1.0f * s;
            _pPassedBorder.Width = 0.8f * s;
            _pTodayBorder.Width = 1.75f * s;
            _fontScale = s;
        }

        private void DisposeFonts()
        {
            Font[] list = { _fYearTitle, _fHeaderSub, _fClock, _fClockSec, _fClockTz, _fAxisLabel, _fLegend, _fProgLabel, _fProgBig, _fProgRight, _fSubLabel, _fSubVal, _fQuote };
            foreach (var f in list) if (f != null) f.Dispose();
            _fYearTitle = null;
        }

        private void DisposeCanvas()
        {
            if (_todayPatch != null) { _todayPatch.Dispose(); _todayPatch = null; }
            if (_g != null) { _g.Dispose(); _g = null; }
            if (_canvas != null) { _canvas.Dispose(); _canvas = null; }
            _cachedKey = "";
            _lastTodayMinute = -1;
        }

        public bool Update(DateTime now, int width, int height, bool showSeconds)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd}|{1}x{2}", now.Date, width, height);
            bool rebuilt = false;
            if (_cachedKey != key || _canvas == null)
            {
                BuildBaseLayer(now, width, height);
                rebuilt = true;
            }

            DrawDynamicOverlay(now, showSeconds, rebuilt);
            return rebuilt;
        }

        private void BuildBaseLayer(DateTime now, int width, int height)
        {
            DisposeCanvas();
            _width = width;
            _height = height;

            int year = now.Year;
            _yearStart = new DateTime(year, 1, 1, 0, 0, 0);
            _yearEnd = new DateTime(year + 1, 1, 1, 0, 0, 0);
            int daysInYear = (_yearEnd - _yearStart).Days;
            DateTime todayDate = now.Date;
            _dayStart = todayDate;
            _dayEnd = todayDate.AddDays(1);
            _monthStart = new DateTime(year, now.Month, 1, 0, 0, 0);
            _monthEnd = _monthStart.AddMonths(1);

            int dayOfYear = now.DayOfYear;
            int daysLeftFull = Math.Max(0, (_yearEnd.Date - todayDate).Days - 1);
            int firstDow = (int)_yearStart.DayOfWeek;
            int totalCols = (firstDow + (daysInYear - 1)) / 7 + 1;

            float s = Math.Min(width / 1920f, height / 1080f);
            _s = s;
            EnsureFonts(s);

            float cellSize = 22f * s;
            float cellGap = 6f * s;
            float cellStep = cellSize + cellGap;
            _cellRadius = 4f * s;
            if (totalCols > 53)
            {
                float avail = 53f * cellStep - cellGap;
                cellStep = (avail + cellGap) / totalCols;
                cellSize = cellStep - cellGap;
            }

            float gridW = totalCols * cellStep - cellGap;
            float gridH = 7f * cellStep - cellGap;
            float dayLabelW = 54f * s;
            float cardPadX = 36f * s;
            float cardPadTop = 26f * s;
            float monthLabelH = 32f * s;
            float legendGap = 22f * s;
            float legendH = 26f * s;
            float cardPadBot = 24f * s;

            _cardW = cardPadX + dayLabelW + gridW + cardPadX;
            float cardH = cardPadTop + monthLabelH + gridH + legendGap + legendH + cardPadBot;

            _headerH = 64f * s;
            float gapHeaderCard = 24f * s;
            float gapCardProg = 30f * s;
            float yearProgH = 56f * s;
            float gapProgSubs = 26f * s;
            float subProgH = 52f * s;
            float gapSubsQuote = 50f * s;
            float quoteH = 24f * s;

            float totalBlockH = _headerH + gapHeaderCard + cardH + gapCardProg + yearProgH + gapProgSubs + subProgH + gapSubsQuote + quoteH;
            float taskbarSafe = 68f * s;
            float blockY = (height - taskbarSafe - totalBlockH) / 2f;
            _contentX = (width - _cardW) / 2f;
            _headerY = blockY;

            _canvas = new Bitmap(width, height, PixelFormat.Format24bppRgb);
            _g = Graphics.FromImage(_canvas);
            _g.SmoothingMode = SmoothingMode.AntiAlias;
            _g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            _g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            _g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            _g.TextContrast = 2;
            _g.CompositingQuality = CompositingQuality.HighQuality;

            _g.Clear(_cBg);

            // 1. Static Header (left)
            string yearStr = year.ToString(CultureInfo.InvariantCulture);
            _g.DrawString(yearStr, _fYearTitle, _bPrimary, _contentX - 2f * s, _headerY + 6f * s, _sfLeft);
            SizeF yearSize = _g.MeasureString(yearStr, _fYearTitle);

            string dayName = now.ToString("dddd", CultureInfo.InvariantCulture).ToUpperInvariant();
            string dateStr = now.ToString("MMM dd", CultureInfo.InvariantCulture).ToUpperInvariant();
            string subLine = dayName + ", " + dateStr + "  ·  " + daysInYear + " DAYS";
            float subX = _contentX + yearSize.Width + 24f * s;
            _g.DrawLine(_pCardBorder, subX - 14f * s, _headerY + 18f * s, subX - 14f * s, _headerY + 42f * s);
            _g.DrawString(subLine, _fHeaderSub, _bMuted, subX, _headerY + 21.5f * s, _sfLeft);

            // 2. Card Frame + Labels + All Days
            float cardX = _contentX;
            float cardY = _headerY + _headerH + gapHeaderCard;
            using (var cardPath = RoundedRect(cardX, cardY, _cardW, cardH, 12f * s))
            {
                _g.DrawPath(_pCardBorder, cardPath);
            }

            float gridX = cardX + cardPadX + dayLabelW;
            float gridY = cardY + cardPadTop + monthLabelH;

            int[] labelRows = { 1, 3, 5 };
            string[] labelNames = { "Mon", "Wed", "Fri" };
            for (int i = 0; i < 3; i++)
            {
                float ly = gridY + labelRows[i] * cellStep + cellSize / 2f;
                _g.DrawString(labelNames[i], _fAxisLabel, _bMuted, cardX + cardPadX + 4f * s, ly, _sfMidLeft);
            }

            float lastLabelRight = -9999f;
            for (int m = 1; m <= 12; m++)
            {
                var mStart = new DateTime(year, m, 1);
                int dIdx = (mStart - _yearStart).Days;
                int col = (firstDow + dIdx) / 7;
                float mx = gridX + col * cellStep;
                string mText = mStart.ToString("MMM", CultureInfo.InvariantCulture);
                if (mx > lastLabelRight + 8f * s)
                {
                    _g.DrawString(mText, _fAxisLabel, _bMuted, mx, cardY + cardPadTop + 2f * s, _sfLeft);
                    lastLabelRight = mx + _g.MeasureString(mText, _fAxisLabel).Width;
                }
            }

            _todayRect = RectangleF.Empty;
            for (int d = 0; d < daysInYear; d++)
            {
                DateTime date = _yearStart.AddDays(d);
                int col = (firstDow + d) / 7;
                int row = (firstDow + d) % 7;
                float cx = gridX + col * cellStep;
                float cy = gridY + row * cellStep;

                using (var cellPath = RoundedRect(cx, cy, cellSize, cellSize, _cellRadius))
                {
                    if (date < todayDate)
                    {
                        int daysAgo = (todayDate - date).Days;
                        float ratio = 1f - (float)daysAgo / Math.Max(1f, dayOfYear - 1);
                        float opacity = 0.18f + 0.82f * ratio;
                        Color fillCol = BlendColor(_cBg, _cGreen4, opacity);
                        int borderAlpha = (int)Math.Round(8f + 16f * ratio);
                        using (var b = new SolidBrush(fillCol))
                        using (var p = new Pen(Color.FromArgb(borderAlpha, 255, 255, 255), 0.8f * s))
                        {
                            _g.FillPath(b, cellPath);
                            _g.DrawPath(p, cellPath);
                        }
                    }
                    else if (date == todayDate)
                    {
                        _todayRect = new RectangleF(cx, cy, cellSize, cellSize);
                        _g.FillPath(_bEmpty, cellPath);
                        _g.DrawPath(_pEmptyBorder, cellPath);
                    }
                    else
                    {
                        _g.FillPath(_bEmpty, cellPath);
                        _g.DrawPath(_pEmptyBorder, cellPath);
                    }
                }
            }

            int pad = (int)Math.Ceiling(7f * s);
            _todayPatchX = Math.Max(0, (int)Math.Floor(_todayRect.X) - pad);
            _todayPatchY = Math.Max(0, (int)Math.Floor(_todayRect.Y) - pad);
            int pw = Math.Min(width - _todayPatchX, (int)Math.Ceiling(_todayRect.Width) + pad * 2 + 1);
            int ph = Math.Min(height - _todayPatchY, (int)Math.Ceiling(_todayRect.Height) + pad * 2 + 1);
            _todayPatch = _canvas.Clone(new Rectangle(_todayPatchX, _todayPatchY, pw, ph), PixelFormat.Format24bppRgb);
            DirtyToday = new Rectangle(_todayPatchX, _todayPatchY, pw, ph);

            // Summary + Legend
            float legendY = gridY + gridH + legendGap;
            string summary = daysLeftFull == 1
                ? "Day " + dayOfYear + " of " + daysInYear + "   ·   1 day remaining after today"
                : (daysLeftFull == 0
                    ? "Day " + dayOfYear + " of " + daysInYear + "   ·   final day of " + year
                    : "Day " + dayOfYear + " of " + daysInYear + "   ·   " + daysLeftFull + " days remaining after today");
            _g.DrawString(summary, _fLegend, _bMuted, gridX, legendY + 2f * s, _sfLeft);

            float lCell = 13f * s, lGap = 4f * s, lRadius = 2.5f * s;
            float cursorX = gridX + gridW;

            cursorX -= _g.MeasureString("Now", _fLegend).Width;
            _g.DrawString("Now", _fLegend, _bMuted, cursorX, legendY + 2f * s, _sfLeft);
            cursorX -= (8f * s + lCell);

            using (var swToday = RoundedRect(cursorX, legendY + 3f * s, lCell, lCell, lRadius))
            {
                _g.FillPath(_bEmpty, swToday);
                Region oldClip = _g.Clip;
                _g.SetClip(swToday);
                _g.FillRectangle(_bGreens[3], cursorX, legendY + 3f * s + lCell * 0.35f, lCell, lCell);
                _g.Clip = oldClip;
                using (var tp = new Pen(_cTodayBorder, 1.4f * s)) _g.DrawPath(tp, swToday);
            }

            cursorX -= 22f * s;
            float[] rampStops = { 0.18f, 0.38f, 0.59f, 0.80f, 1.00f };
            for (int i = rampStops.Length - 1; i >= 0; i--)
            {
                cursorX -= lCell;
                using (var sp = RoundedRect(cursorX, legendY + 3f * s, lCell, lCell, lRadius))
                using (var sb = new SolidBrush(BlendColor(_cBg, _cGreen4, rampStops[i])))
                {
                    _g.FillPath(sb, sp);
                    _g.DrawPath(_pPassedBorder, sp);
                }
                if (i > 0) cursorX -= lGap;
            }

            cursorX -= (_g.MeasureString("Past", _fLegend).Width + 6f * s);
            _g.DrawString("Past", _fLegend, _bMuted, cursorX, legendY + 2f * s, _sfLeft);

            cursorX -= (18f * s + lCell);
            using (var spEmpty = RoundedRect(cursorX, legendY + 3f * s, lCell, lCell, lRadius))
            {
                _g.FillPath(_bEmpty, spEmpty);
                _g.DrawPath(_pEmptyBorder, spEmpty);
            }

            cursorX -= (_g.MeasureString("Left", _fLegend).Width + 6f * s);
            _g.DrawString("Left", _fLegend, _bMuted, cursorX, legendY + 2f * s, _sfLeft);

            // 3. Static Year Progress Label
            _progY = cardY + cardH + gapCardProg;
            string lblYear = year + " PROGRESS";
            _g.DrawString(lblYear, _fProgLabel, _bMuted, _contentX, _progY + 5f * s, _sfLeft);
            _yearPctX = _contentX + _g.MeasureString(lblYear, _fProgLabel).Width + 12f * s;
            _barY = _progY + 34f * s;
            _barH = 14f * s;

            // 4. Static Sub-bar Labels
            _subsY = _progY + yearProgH + gapProgSubs;
            _subGap = 36f * s;
            _subW = (_cardW - _subGap * 2f) / 3f;
            _subBarH = 6f * s;
            string monthNameUpper = now.ToString("MMM", CultureInfo.InvariantCulture).ToUpperInvariant();
            _g.DrawString("MONTH (" + monthNameUpper + ")", _fSubLabel, _bMuted, _contentX, _subsY, _sfLeft);
            _g.DrawString("TODAY", _fSubLabel, _bMuted, _contentX + _subW + _subGap, _subsY, _sfLeft);

            // 5. Quote
            float quoteY = _subsY + subProgH + gapSubsQuote;
            _g.DrawString("Every minute fills a square.  Don't spend it on autopilot.", _fQuote, _bDim, _contentX + _cardW / 2f, quoteY, _sfCenter);

            // Precompute dirty regions for fast partial screen invalidation
            float clockW = 420f * s;
            DirtyClock = Rectangle.Ceiling(new RectangleF(_contentX + _cardW - clockW, _headerY - 2f * s, clockW + 6f * s, _headerH + 4f * s));
            DirtyYearProg = Rectangle.Ceiling(new RectangleF(_contentX - 4f * s, _progY - 2f * s, _cardW + 8f * s, _barY + _barH + 6f * s - _progY));
            DirtySubs = Rectangle.Ceiling(new RectangleF(_contentX - 2f * s, _subsY - 2f * s, _cardW + 4f * s, 26f * s + _subBarH + 8f * s));

            _cachedKey = string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd}|{1}x{2}", now.Date, width, height);
            _lastTodayMinute = -1;
        }

        private void DrawDynamicOverlay(DateTime now, bool showSeconds, bool forceAll)
        {
            float s = _s;
            double yearPct = Math.Min(100.0, Math.Max(0.0, (now - _yearStart).TotalSeconds / (_yearEnd - _yearStart).TotalSeconds * 100.0));
            TimeSpan yearRem = _yearEnd - now;
            double monthPct = (now - _monthStart).TotalSeconds / (_monthEnd - _monthStart).TotalSeconds * 100.0;
            TimeSpan monthRem = _monthEnd - now;
            double dayPct = (now - _dayStart).TotalSeconds / 86400.0 * 100.0;
            TimeSpan dayRem = _dayEnd - now;
            var hourStart = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0);
            DateTime hourEnd = hourStart.AddHours(1);
            double hourPct = (now - hourStart).TotalSeconds / 3600.0 * 100.0;
            TimeSpan hourRem = hourEnd - now;

            // 1. Live Clock (HH:mm + optional :ss + TZ + breathing green dot)
            _g.FillRectangle(_bBg, DirtyClock);

            float rightX = _contentX + _cardW;
            float tzW = _g.MeasureString(_tzLabel, _fClockTz).Width;
            _g.DrawString(_tzLabel, _fClockTz, _bDim, rightX, _headerY + 27f * s, _sfRight);

            float cursorR = rightX - tzW - 8f * s;
            string clockStr = showSeconds
                ? now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)
                : now.ToString("HH:mm", CultureInfo.InvariantCulture);
            float clockW = _g.MeasureString(clockStr, _fClock).Width;
            _g.DrawString(clockStr, _fClock, _bPrimary, cursorR + 4f * s, _headerY + 6f * s, _sfRight);

            float dotR = 4.0f * s;
            float dotX = cursorR - clockW - 10f * s;
            float dotY = _headerY + 28f * s;
            bool brightBeat = !showSeconds || (now.Second % 2 == 0);
            _g.FillEllipse(brightBeat ? _bGlow1 : _bGlow1Dim, dotX - dotR * 1.9f, dotY - dotR * 1.9f, dotR * 3.8f, dotR * 3.8f);
            _g.FillEllipse(brightBeat ? _bAccent : _bGreens[2], dotX - dotR, dotY - dotR, dotR * 2f, dotR * 2f);

            // 2. Today Cell (redraw only once per minute or on rebuild — saves work on 1s ticks)
            if (forceAll || now.Minute != _lastTodayMinute)
            {
                _g.DrawImageUnscaled(_todayPatch, _todayPatchX, _todayPatchY);
                using (var halo2 = RoundedRect(_todayRect.X - 5f * s, _todayRect.Y - 5f * s, _todayRect.Width + 10f * s, _todayRect.Height + 10f * s, _cellRadius + 3f * s))
                    _g.FillPath(_bGlow2, halo2);
                using (var halo1 = RoundedRect(_todayRect.X - 2.5f * s, _todayRect.Y - 2.5f * s, _todayRect.Width + 5f * s, _todayRect.Height + 5f * s, _cellRadius + 1.5f * s))
                    _g.FillPath(_bGlow1, halo1);

                using (var tPath = RoundedRect(_todayRect.X, _todayRect.Y, _todayRect.Width, _todayRect.Height, _cellRadius))
                {
                    float dayT = (float)Math.Min(1.0, Math.Max(0.0, dayPct / 100.0));
                    // Full-cell subtle tint brightens smoothly from 00:00 -> 23:59
                    using (var baseTint = new SolidBrush(BlendColor(_cEmptyFill, _cGreen4, 0.08f + 0.28f * dayT)))
                        _g.FillPath(baseTint, tPath);

                    // Bottom-to-top fill grows in BOTH height and brightness over the day
                    Region oldClip = _g.Clip;
                    _g.SetClip(tPath);
                    float fillH = _todayRect.Height * dayT;
                    if (fillH > 0.5f)
                    {
                        using (var progFill = new SolidBrush(BlendColor(_cGreen1, _cGreen4, 0.25f + 0.75f * dayT)))
                            _g.FillRectangle(progFill, _todayRect.X, _todayRect.Y + (_todayRect.Height - fillH), _todayRect.Width, fillH + 1f);
                    }
                    _g.Clip = oldClip;

                    // Faint full track + crisp clockwise border progress from 12 o'clock
                    using (var trackBorder = new Pen(Color.FromArgb(65, 240, 246, 252), 1.3f * s))
                        _g.DrawPath(trackBorder, tPath);
                    using (var progBorder = new Pen(_cTodayBorder, 2.0f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        DrawRoundedRectProgress(_g, progBorder, _todayRect.X, _todayRect.Y, _todayRect.Width, _todayRect.Height, _cellRadius, dayT);
                }
                _lastTodayMinute = now.Minute;
            }

            // 3. Year Progress Text + Bar
            _g.FillRectangle(_bBg, _yearPctX - 2f * s, _progY - 2f * s, (_contentX + _cardW - _yearPctX) + 6f * s, 30f * s);
            _g.FillRectangle(_bBg, _contentX - 4f * s, _barY - 4f * s, _cardW + 8f * s, _barH + 8f * s);

            string pctFmt = showSeconds ? yearPct.ToString("F6", CultureInfo.InvariantCulture) + "%" : yearPct.ToString("F4", CultureInfo.InvariantCulture) + "%";
            _g.DrawString(pctFmt, _fProgBig, _bAccent, _yearPctX, _progY + 0.5f * s, _sfLeft);
            _g.DrawString(FormatRemaining(yearRem, showSeconds), _fProgRight, _bPrimary, _contentX + _cardW, _progY + 4.5f * s, _sfRight);

            using (var barPath = RoundedRect(_contentX, _barY, _cardW, _barH, _barH / 2f))
            {
                _g.FillPath(_bTrack, barPath);
                float fillW = (float)(_cardW * (yearPct / 100.0));
                if (fillW > 0.2f)
                {
                    Region oldClip = _g.Clip;
                    _g.SetClip(barPath);
                    float drawW = Math.Max(3f * s, fillW);
                    var gradRect = new RectangleF(_contentX, _barY, drawW, _barH);
                    using (var lgb = new LinearGradientBrush(gradRect, _cGreen1, _cGreen4, LinearGradientMode.Horizontal))
                    {
                        var cb = new ColorBlend
                        {
                            Colors = new[] { _cGreen1, _cGreen2, _cGreen3, _cGreen4 },
                            Positions = new[] { 0f, 0.35f, 0.72f, 1f }
                        };
                        lgb.InterpolationColors = cb;
                        _g.FillRectangle(lgb, _contentX, _barY, drawW, _barH);
                    }
                    _g.Clip = oldClip;

                    float needleX = Math.Min(_contentX + _cardW - 3f * s, Math.Max(_contentX + 1f * s, _contentX + fillW - 1.5f * s));
                    _g.FillRectangle(_bPrimary, needleX, _barY - 2f * s, 2.5f * s, _barH + 4f * s);
                }
                _g.DrawPath(_pTrackBorder, barPath);
            }

            // 4. Three Sub-bars (Month / Today / Hour)
            double[] pcts = { monthPct, dayPct, hourPct };
            TimeSpan[] rems = { monthRem, dayRem, hourRem };
            string hourLabel = "HOUR (" + now.ToString("HH", CultureInfo.InvariantCulture) + "h)";
            for (int i = 0; i < 3; i++)
            {
                float sx0 = _contentX + i * (_subW + _subGap);
                if (i == 2)
                {
                    _g.FillRectangle(_bBg, sx0 - 2f * s, _subsY - 2f * s, _subW + 4f * s, 24f * s);
                    _g.DrawString(hourLabel, _fSubLabel, _bMuted, sx0, _subsY, _sfLeft);
                }
                else
                {
                    float valClearX = sx0 + _subW * 0.34f;
                    _g.FillRectangle(_bBg, valClearX, _subsY - 2f * s, _subW * 0.66f + 4f * s, 24f * s);
                }

                string subRight = string.Format(CultureInfo.InvariantCulture, "{0:F1}%  ·  {1}", pcts[i], FormatRemaining(rems[i], showSeconds));
                _g.DrawString(subRight, _fSubVal, _bPrimary, sx0 + _subW, _subsY, _sfRight);

                float sby = _subsY + 26f * s;
                _g.FillRectangle(_bBg, sx0 - 2f * s, sby - 2f * s, _subW + 4f * s, _subBarH + 4f * s);
                using (var sbp = RoundedRect(sx0, sby, _subW, _subBarH, _subBarH / 2f))
                {
                    _g.FillPath(_bTrack, sbp);
                    float sfw = (float)(_subW * (Math.Min(100.0, Math.Max(0.0, pcts[i])) / 100.0));
                    if (sfw > 1f)
                    {
                        Region oldClip = _g.Clip;
                        _g.SetClip(sbp);
                        _g.FillRectangle(_bGreens[2], sx0, sby, sfw, _subBarH);
                        if (sfw > 12f * s) _g.FillRectangle(_bGreens[3], sx0 + sfw - 8f * s, sby, 8f * s, _subBarH);
                        _g.Clip = oldClip;
                    }
                    _g.DrawPath(_pTrackBorder, sbp);
                }
            }
        }

        public void Dispose()
        {
            DisposeCanvas();
            DisposeFonts();
            _bBg.Dispose(); _bPrimary.Dispose(); _bMuted.Dispose(); _bDim.Dispose();
            _bAccent.Dispose(); _bTrack.Dispose(); _bEmpty.Dispose();
            foreach (var b in _bGreens) b.Dispose();
            _bGlow1.Dispose(); _bGlow1Dim.Dispose(); _bGlow2.Dispose();
            _pCardBorder.Dispose(); _pTrackBorder.Dispose(); _pEmptyBorder.Dispose();
            _pPassedBorder.Dispose(); _pTodayBorder.Dispose();
            _sfLeft.Dispose(); _sfRight.Dispose(); _sfCenter.Dispose(); _sfMidLeft.Dispose();
        }
    }

    sealed class DesktopWidgetForm : Form
    {
        private readonly YearGridRenderer _renderer;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly NotifyIcon _tray;
        private readonly ToolStripMenuItem _miStatus;
        private readonly ToolStripMenuItem _miAuto;
        private readonly ToolStripMenuItem _miLive;
        private readonly ToolStripMenuItem _miEco;
        private readonly ToolStripMenuItem _miPause;
        private readonly ToolStripMenuItem _miStartup;
        private readonly uint _wmTaskbarCreated;
        private readonly bool _allowAttach;
        private readonly string _startupLnk;

        private UpdateMode _mode = UpdateMode.Auto;
        private bool _sessionLocked = false;
        private bool _suspended = false;
        private bool _attached = false;
        private int _lastMinute = -1;
        private Icon _trayIcon;

        public DesktopWidgetForm(bool allowAttach)
        {
            _allowAttach = allowAttach;
            _startupLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "YearGridWidget.lnk");
            _wmTaskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = ColorTranslator.FromHtml("#0d1117");
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true);

            _renderer = new YearGridRenderer();

            // Tray context menu
            var menu = new ContextMenuStrip();
            _miStatus = new ToolStripMenuItem("Year Grid Widget") { Enabled = false };
            _miAuto = new ToolStripMenuItem("Auto (1s / Eco on battery)", null, (s, e) => SetMode(UpdateMode.Auto));
            _miLive = new ToolStripMenuItem("Live (1s)", null, (s, e) => SetMode(UpdateMode.Live1s));
            _miEco = new ToolStripMenuItem("Eco (1m)", null, (s, e) => SetMode(UpdateMode.Eco1m));
            _miPause = new ToolStripMenuItem("Paused", null, (s, e) => SetMode(UpdateMode.Paused));
            var miReattach = new ToolStripMenuItem("Re-attach Behind Icons", null, (s, e) => AttachToDesktop());
            _miStartup = new ToolStripMenuItem("Start with Windows", null, (s, e) => ToggleStartup());
            var miOpen = new ToolStripMenuItem("Open Folder", null, (s, e) => OpenAppFolder());
            var miExit = new ToolStripMenuItem("Exit", null, (s, e) => Close());

            menu.Items.Add(_miStatus);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miAuto);
            menu.Items.Add(_miLive);
            menu.Items.Add(_miEco);
            menu.Items.Add(_miPause);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miReattach);
            menu.Items.Add(_miStartup);
            menu.Items.Add(miOpen);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            _trayIcon = CreateGridTrayIcon();
            _tray = new NotifyIcon
            {
                Icon = _trayIcon,
                Text = "Year Grid Widget",
                ContextMenuStrip = menu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => SetMode(_mode == UpdateMode.Paused ? UpdateMode.Auto : UpdateMode.Paused);

            _timer = new System.Windows.Forms.Timer();
            _timer.Tick += OnTimerTick;

            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            UpdateMenuChecks();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= (int)(Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT);
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_allowAttach)
            {
                AttachToDesktop();
            }
            else
            {
                Size sz = Native.GetPhysicalPrimarySize();
                Bounds = new Rectangle(0, 0, sz.Width, sz.Height);
                Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, sz.Width, sz.Height, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
            }
            RenderAndInvalidate(true);
            ScheduleNextTick();
            Native.TrimMemory();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_NCHITTEST)
            {
                m.Result = new IntPtr(Native.HTTRANSPARENT);
                return;
            }
            if (_wmTaskbarCreated != 0 && m.Msg == (int)_wmTaskbarCreated && _allowAttach)
            {
                AttachToDesktop();
                RenderAndInvalidate(true);
            }
            base.WndProc(ref m);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // No background erase flicker — bitmap covers 100% of clip rect
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Bitmap bmp = _renderer.Canvas;
            if (bmp == null)
            {
                e.Graphics.Clear(BackColor);
                return;
            }
            Rectangle clip = e.ClipRectangle;
            if (clip.Width <= 0 || clip.Height <= 0) return;
            e.Graphics.DrawImage(bmp, clip, clip, GraphicsUnit.Pixel);
        }

        private void AttachToDesktop()
        {
            Size sz = Native.GetPhysicalPrimarySize();
            var host = Native.FindDesktopHost();
            if (host.Parent != IntPtr.Zero)
            {
                long style = Native.GetWindowLongPtr(Handle, Native.GWL_STYLE);
                style &= ~(Native.WS_POPUP | Native.WS_CAPTION | Native.WS_THICKFRAME);
                style |= (Native.WS_CHILD | Native.WS_VISIBLE | Native.WS_CLIPSIBLINGS);
                Native.SetWindowLongPtr(Handle, Native.GWL_STYLE, style);

                long exStyle = Native.GetWindowLongPtr(Handle, Native.GWL_EXSTYLE);
                exStyle |= (Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT);
                Native.SetWindowLongPtr(Handle, Native.GWL_EXSTYLE, exStyle);
                // Windows 11 24H2+ Raised Desktop: Progman uses WS_EX_NOREDIRECTIONBITMAP,
                // so child windows must be WS_EX_LAYERED to receive a DWM surface above WorkerW.
                Native.SetLayeredWindowAttributes(Handle, 0, 255, Native.LWA_ALPHA);

                Native.SetParent(Handle, host.Parent);

                var pt = new Native.POINT { X = 0, Y = 0 };
                Native.ScreenToClient(host.Parent, ref pt);

                IntPtr insertAfter = host.InsertAfter != IntPtr.Zero ? host.InsertAfter : IntPtr.Zero;
                Native.SetWindowPos(Handle, insertAfter, pt.X, pt.Y, sz.Width, sz.Height, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW | Native.SWP_FRAMECHANGED);
                Native.InvalidateRect(Handle, IntPtr.Zero, false);
                _attached = true;
            }
            else
            {
                // Fallback: stay at bottom behind normal apps, click-through
                Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, sz.Width, sz.Height, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                _attached = false;
            }
            _miStatus.Text = _attached ? "Year Grid · Behind Icons" : "Year Grid · Bottom Layer";
        }

        private bool ShouldUseSeconds()
        {
            if (_mode == UpdateMode.Live1s) return true;
            if (_mode == UpdateMode.Eco1m || _mode == UpdateMode.Paused) return false;
            return !Native.IsLowBatteryOrSaver();
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            _timer.Stop();
            if (_mode == UpdateMode.Paused || _sessionLocked || _suspended) return;

            if (Native.IsDesktopVisible())
            {
                RenderAndInvalidate(false);
            }
            ScheduleNextTick();
        }

        private void RenderAndInvalidate(bool full)
        {
            DateTime now = DateTime.Now;
            Size sz = Native.GetPhysicalPrimarySize();
            bool showSeconds = ShouldUseSeconds();
            bool rebuilt = _renderer.Update(now, sz.Width, sz.Height, showSeconds);

            if (full || rebuilt)
            {
                Invalidate();
                if (rebuilt) Native.TrimMemory();
            }
            else
            {
                Invalidate(_renderer.DirtyClock);
                Invalidate(_renderer.DirtyYearProg);
                Invalidate(_renderer.DirtySubs);
                if (now.Minute != _lastMinute)
                {
                    Invalidate(_renderer.DirtyToday);
                }
            }
            _lastMinute = now.Minute;
        }

        private void ScheduleNextTick()
        {
            _timer.Stop();
            if (_mode == UpdateMode.Paused || _sessionLocked || _suspended) return;

            DateTime now = DateTime.Now;
            int delayMs;
            if (ShouldUseSeconds())
            {
                delayMs = 1000 - now.Millisecond + 15;
            }
            else
            {
                delayMs = (60 - now.Second) * 1000 - now.Millisecond + 150;
            }
            if (delayMs < 100) delayMs = 250;
            _timer.Interval = delayMs;
            _timer.Start();
        }

        private void SetMode(UpdateMode mode)
        {
            _mode = mode;
            UpdateMenuChecks();
            if (_mode == UpdateMode.Paused)
            {
                _timer.Stop();
                _miStatus.Text = "Year Grid · Paused";
            }
            else
            {
                _miStatus.Text = ShouldUseSeconds() ? "Year Grid · Live 1s" : "Year Grid · Eco 1m";
                RenderAndInvalidate(false);
                ScheduleNextTick();
            }
        }

        private void UpdateMenuChecks()
        {
            _miAuto.Checked = _mode == UpdateMode.Auto;
            _miLive.Checked = _mode == UpdateMode.Live1s;
            _miEco.Checked = _mode == UpdateMode.Eco1m;
            _miPause.Checked = _mode == UpdateMode.Paused;
            _miStartup.Checked = File.Exists(_startupLnk);
        }

        private void ToggleStartup()
        {
            if (File.Exists(_startupLnk))
            {
                File.Delete(_startupLnk);
            }
            else
            {
                string exePath = Application.ExecutablePath;
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object sc = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { _startupLnk });
                Type scType = sc.GetType();
                scType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { exePath });
                scType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(exePath) });
                scType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { "Year Grid Live Wallpaper Widget" });
                scType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, sc, null);
                Marshal.ReleaseComObject(sc);
                Marshal.ReleaseComObject(shell);
            }
            UpdateMenuChecks();
        }

        private static void OpenAppFolder()
        {
            try
            {
                System.Diagnostics.Process.Start("explorer.exe", Path.GetDirectoryName(Application.ExecutablePath));
            }
            catch { }
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock)
            {
                _sessionLocked = true;
                _timer.Stop();
                Native.TrimMemory();
            }
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                _sessionLocked = false;
                if (_mode != UpdateMode.Paused && !_suspended)
                {
                    RenderAndInvalidate(false);
                    ScheduleNextTick();
                }
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend)
            {
                _suspended = true;
                _timer.Stop();
            }
            else if (e.Mode == PowerModes.Resume)
            {
                _suspended = false;
                if (_mode != UpdateMode.Paused && !_sessionLocked)
                {
                    RenderAndInvalidate(true);
                    ScheduleNextTick();
                }
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (_allowAttach) AttachToDesktop();
            RenderAndInvalidate(true);
        }

        private static Icon CreateGridTrayIcon()
        {
            using (var bmp = new Bitmap(16, 16, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(ColorTranslator.FromHtml("#0d1117"));
                Color[] cols =
                {
                    ColorTranslator.FromHtml("#0e4429"), ColorTranslator.FromHtml("#006d32"),
                    ColorTranslator.FromHtml("#26a641"), ColorTranslator.FromHtml("#39d353")
                };
                int[] xs = { 2, 9, 2, 9 };
                int[] ys = { 2, 2, 9, 9 };
                for (int i = 0; i < 4; i++)
                {
                    using (var b = new SolidBrush(cols[i]))
                        g.FillRectangle(b, xs[i], ys[i], 5, 5);
                }
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    Native.DestroyIcon(hIcon);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
                SystemEvents.SessionSwitch -= OnSessionSwitch;
                SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                _tray.Visible = false;
                _tray.Dispose();
                if (_trayIcon != null) _trayIcon.Dispose();
                _renderer.Dispose();
                try
                {
                    IntPtr progman = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);
                    if (progman != IntPtr.Zero) Native.InvalidateRect(progman, IntPtr.Zero, true);
                }
                catch { }
            }
            base.Dispose(disposing);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Native.SetProcessDPIAware();

            string previewPath = null;
            string simDate = null;
            bool allowAttach = true;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--preview" && i + 1 < args.Length) previewPath = args[++i];
                else if (args[i] == "--simulate" && i + 1 < args.Length) simDate = args[++i];
                else if (args[i] == "--no-attach") allowAttach = false;
            }

            if (!string.IsNullOrEmpty(previewPath))
            {
                DateTime dt = string.IsNullOrEmpty(simDate)
                    ? DateTime.Now
                    : DateTime.Parse(simDate, CultureInfo.InvariantCulture);
                Size sz = Native.GetPhysicalPrimarySize();
                using (var r = new YearGridRenderer())
                {
                    r.Update(dt, sz.Width, sz.Height, true);
                    string dir = Path.GetDirectoryName(previewPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    r.Canvas.Save(previewPath, ImageFormat.Png);
                }
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\YearGridWidgetSingleInstance", out createdNew))
            {
                if (!createdNew) return;

                try
                {
                    System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.Idle;
                }
                catch { }
                Native.EnableEcoQoS();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new DesktopWidgetForm(allowAttach));
            }
        }
    }
}
