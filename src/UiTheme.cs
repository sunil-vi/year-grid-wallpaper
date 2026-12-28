using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace YearGridWidget
{
    static class UiTheme
    {
        public static readonly Color Bg = ColorTranslator.FromHtml("#0d1117");
        public static readonly Color Surface = ColorTranslator.FromHtml("#161b22");
        public static readonly Color SurfaceAlt = ColorTranslator.FromHtml("#21262d");
        public static readonly Color SurfaceHover = ColorTranslator.FromHtml("#292e36");
        public static readonly Color Border = ColorTranslator.FromHtml("#30363d");
        public static readonly Color CardBorder = ColorTranslator.FromHtml("#21262d");
        public static readonly Color TextPrimary = ColorTranslator.FromHtml("#f0f6fc");
        public static readonly Color TextMuted = ColorTranslator.FromHtml("#a5b1bd");
        public static readonly Color TextDim = ColorTranslator.FromHtml("#8b949e");
        public static readonly Color TextDisabled = ColorTranslator.FromHtml("#545d68");
        public static readonly Color Accent = ColorTranslator.FromHtml("#39d353");
        public static readonly Color AccentBtn = ColorTranslator.FromHtml("#238636");
        public static readonly Color AccentBtnHover = ColorTranslator.FromHtml("#2ea043");
        public static readonly Color AccentBtnDown = ColorTranslator.FromHtml("#196c2e");
        public static readonly Color Danger = ColorTranslator.FromHtml("#f85149");
        public static readonly Color Warning = ColorTranslator.FromHtml("#f0b429");
        public static readonly Color Info = ColorTranslator.FromHtml("#58a6ff");

        public static readonly Color EmptyFill = ColorTranslator.FromHtml("#161b22");
        public static readonly Color EmptyBorder = ColorTranslator.FromHtml("#2a313c");
        public static readonly Color UnloggedPastFill = ColorTranslator.FromHtml("#12171e");
        public static readonly Color UnloggedPastBorder = ColorTranslator.FromHtml("#1c222b");
        public static readonly Color MissedFill = ColorTranslator.FromHtml("#11151b");
        public static readonly Color MissedBorder = ColorTranslator.FromHtml("#2d333b");
        public static readonly Color RestFill = ColorTranslator.FromHtml("#2b3f54");
        public static readonly Color RestBorder = ColorTranslator.FromHtml("#3c5873");
        public static readonly Color Green1 = ColorTranslator.FromHtml("#0e4429");
        public static readonly Color Green2 = ColorTranslator.FromHtml("#006d32");
        public static readonly Color Green3 = ColorTranslator.FromHtml("#26a641");
        public static readonly Color Green4 = ColorTranslator.FromHtml("#39d353");

        // Optional override for automated multi-DPI visual testing
        public static float? DpiScaleOverride { get; set; }

        private static Icon _sharedAppIcon;
        private static readonly object _iconLock = new object();

        public static Icon GetSharedAppIcon()
        {
            lock (_iconLock)
            {
                if (_sharedAppIcon == null)
                {
                    _sharedAppIcon = CreateAppIcon(32);
                }
                return _sharedAppIcon;
            }
        }

        public static void DisposeSharedResources()
        {
            lock (_iconLock)
            {
                if (_sharedAppIcon != null)
                {
                    _sharedAppIcon.Dispose();
                    _sharedAppIcon = null;
                }
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static float GetSystemDpiScale()
        {
            if (DpiScaleOverride.HasValue && DpiScaleOverride.Value > 0.5f)
                return DpiScaleOverride.Value;

            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc != IntPtr.Zero)
            {
                try
                {
                    int dpiX = GetDeviceCaps(hdc, 88); // LOGPIXELSX
                    if (dpiX >= 72 && dpiX <= 480)
                        return dpiX / 96f;
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, hdc);
                }
            }
            return 1f;
        }

        public static int ScalePx(float logicalPx, float scale)
        {
            return (int)Math.Round(logicalPx * scale);
        }

        public static Font PxFont(string family, float logicalPx, float scale, FontStyle style)
        {
            return new Font(family, Math.Max(8f, logicalPx * scale), style, GraphicsUnit.Pixel);
        }

        public static string Plural(int count, string singular, string plural)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? singular : plural);
        }

        public static Color ColorForLevel(int level)
        {
            switch (level)
            {
                case ActivityStore.LevelRest: return RestFill;
                case ActivityStore.LevelMissed: return MissedFill;
                case ActivityStore.LevelLow: return Green1;
                case ActivityStore.LevelGood: return Green2;
                case ActivityStore.LevelDeep: return Green3;
                case ActivityStore.LevelPeak: return Green4;
                default: return EmptyFill;
            }
        }

        public static Color BorderForLevel(int level)
        {
            switch (level)
            {
                case ActivityStore.LevelRest: return RestBorder;
                case ActivityStore.LevelMissed: return MissedBorder;
                case ActivityStore.LevelLow:
                case ActivityStore.LevelGood:
                case ActivityStore.LevelDeep:
                case ActivityStore.LevelPeak:
                    return Color.FromArgb(44 + level * 14, 255, 255, 255);
                default:
                    return EmptyBorder;
            }
        }

        public static Color TextOnLevel(int level)
        {
            if (level == ActivityStore.LevelPeak) return ColorTranslator.FromHtml("#0b120e");
            return TextPrimary;
        }

        public static Color BlendColor(Color bg, Color fg, float t)
        {
            if (t <= 0f) return bg;
            if (t >= 1f) return fg;
            int r = (int)Math.Round(bg.R + (fg.R - bg.R) * t);
            int g = (int)Math.Round(bg.G + (fg.G - bg.G) * t);
            int b = (int)Math.Round(bg.B + (fg.B - bg.B) * t);
            return Color.FromArgb(255, r, g, b);
        }

        public static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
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

        public static Icon CreateAppIcon(int size)
        {
            int px = Math.Max(16, size);
            using (var bmp = new Bitmap(px, px, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                float r = px * 0.18f;
                using (var bg = RoundedRect(0, 0, px - 1, px - 1, r))
                using (var br = new SolidBrush(Bg))
                using (var pen = new Pen(Border, Math.Max(1f, px / 16f)))
                {
                    g.FillPath(br, bg);
                    g.DrawPath(pen, bg);
                }

                float pad = px * 0.16f;
                float gap = px * 0.12f;
                float cell = (px - pad * 2f - gap) / 2f;
                float cr = Math.Max(1.2f, cell * 0.22f);
                Color[] cols = { Green1, Green2, Green3, Green4 };
                float[] xs = { pad, pad + cell + gap, pad, pad + cell + gap };
                float[] ys = { pad, pad, pad + cell + gap, pad + cell + gap };
                for (int i = 0; i < 4; i++)
                {
                    using (var cp = RoundedRect(xs[i], ys[i], cell, cell, cr))
                    using (var cb = new SolidBrush(cols[i]))
                        g.FillPath(cb, cp);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        public static void ApplyDarkTitleBar(Form form)
        {
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, 19, ref dark, sizeof(int));
                }
                int round = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(form.Handle, 33, ref round, sizeof(int));
            }
            catch { }
        }

        public static void ClampToWorkArea(Form form)
        {
            Rectangle wa = Screen.FromControl(form).WorkingArea;
            int w = Math.Min(form.Width, wa.Width - 24);
            int h = Math.Min(form.Height, wa.Height - 24);
            if (w != form.Width || h != form.Height)
            {
                form.Size = new Size(w, h);
            }
            int x = Math.Max(wa.Left + 8, Math.Min(wa.Right - form.Width - 8, form.Left));
            int y = Math.Max(wa.Top + 8, Math.Min(wa.Bottom - form.Height - 8, form.Top));
            form.Location = new Point(x, y);
        }

        public static DarkActionButton CreateButton(string text, bool primary, bool danger, float fontPx, float scale)
        {
            var btn = new DarkActionButton
            {
                Text = text,
                IsPrimary = primary,
                IsDanger = danger,
                ScaleFactor = scale,
                Cursor = Cursors.Hand,
                Font = PxFont("Segoe UI", fontPx, scale, primary ? FontStyle.Bold : FontStyle.Regular)
            };
            return btn;
        }

        public static ComboBox CreateDarkComboBox(float scale, float fontPx)
        {
            var cmb = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                FlatStyle = FlatStyle.Flat,
                BackColor = Surface,
                ForeColor = TextPrimary,
                Font = PxFont("Segoe UI", fontPx, scale, FontStyle.Bold),
                ItemHeight = ScalePx(24, scale)
            };
            cmb.DrawItem += (s, e) =>
            {
                e.DrawBackground();
                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                using (var bg = new SolidBrush(selected ? SurfaceHover : Surface))
                    e.Graphics.FillRectangle(bg, e.Bounds);
                if (e.Index >= 0 && e.Index < cmb.Items.Count)
                {
                    string txt = cmb.Items[e.Index].ToString();
                    TextRenderer.DrawText(
                        e.Graphics,
                        txt,
                        cmb.Font,
                        new Rectangle(e.Bounds.X + ScalePx(6, scale), e.Bounds.Y, e.Bounds.Width - ScalePx(8, scale), e.Bounds.Height),
                        TextPrimary,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                }
            };
            return cmb;
        }

        public static TextBox CreateBorderedTextBox(bool multiline, Color fillColor, float fontPx, float scale, out Panel wrapper)
        {
            int pad = ScalePx(8, scale);
            var panel = new Panel
            {
                BackColor = fillColor,
                Padding = new Padding(pad, ScalePx(6, scale), pad, ScalePx(6, scale))
            };
            var tb = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = multiline,
                AcceptsReturn = multiline,
                AcceptsTab = false,
                BorderStyle = BorderStyle.None,
                BackColor = fillColor,
                ForeColor = TextPrimary,
                ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
                Font = PxFont("Consolas", fontPx, scale, FontStyle.Regular)
            };
            panel.Paint += (s, e) =>
            {
                Color bc = tb.Focused ? Info : Border;
                using (var pen = new Pen(bc, Math.Max(1f, scale)))
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            tb.GotFocus += (s, e) => panel.Invalidate();
            tb.LostFocus += (s, e) => panel.Invalidate();
            panel.Click += (s, e) => tb.Focus();
            panel.Controls.Add(tb);
            wrapper = panel;
            return tb;
        }
    }

    sealed class DarkActionButton : Button
    {
        public bool IsPrimary { get; set; }
        public bool IsDanger { get; set; }
        public float ScaleFactor { get; set; }
        private bool _hover;
        private bool _pressed;

        public DarkActionButton()
        {
            ScaleFactor = 1f;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { _pressed = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { _pressed = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : UiTheme.Bg);

            Color fill, border, fg;
            if (!Enabled)
            {
                fill = UiTheme.Surface;
                border = UiTheme.CardBorder;
                fg = UiTheme.TextDisabled;
            }
            else if (IsPrimary)
            {
                fill = _pressed ? UiTheme.AccentBtnDown : (_hover ? UiTheme.AccentBtnHover : UiTheme.AccentBtn);
                border = Focused ? UiTheme.TextPrimary : UiTheme.AccentBtnHover;
                fg = Color.White;
            }
            else
            {
                fill = _pressed ? UiTheme.Border : (_hover ? UiTheme.SurfaceHover : UiTheme.SurfaceAlt);
                border = Focused ? UiTheme.Info : UiTheme.Border;
                fg = IsDanger ? UiTheme.Danger : UiTheme.TextPrimary;
            }

            float r = Math.Max(4f, 6f * ScaleFactor);
            float bw = Math.Max(1f, 1f * ScaleFactor);
            var rect = new RectangleF(bw * 0.5f, bw * 0.5f, Width - bw - 1f, Height - bw - 1f);
            using (var path = UiTheme.RoundedRect(rect.X, rect.Y, rect.Width, rect.Height, r))
            using (var br = new SolidBrush(fill))
            using (var pen = new Pen(border, bw))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    sealed class RatingTileButton : Button
    {
        public int Level { get; set; }
        public string TitleText { get; set; }
        public string SubText { get; set; }
        public bool IsSelected { get; set; }
        public float ScaleFactor { get; set; }
        private bool _hover;

        public RatingTileButton()
        {
            ScaleFactor = 1f;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : UiTheme.Bg);

            Color baseCol = UiTheme.ColorForLevel(Level);
            Color fill = IsSelected
                ? baseCol
                : UiTheme.BlendColor(UiTheme.Surface, baseCol, _hover ? 0.80f : 0.56f);
            Color border = IsSelected
                ? UiTheme.TextPrimary
                : (_hover ? Color.FromArgb(180, 240, 246, 252) : (Focused ? UiTheme.Info : UiTheme.BorderForLevel(Level)));
            Color fg = IsSelected ? UiTheme.TextOnLevel(Level) : UiTheme.TextPrimary;
            Color subFg = IsSelected
                ? (Level == ActivityStore.LevelPeak ? ColorTranslator.FromHtml("#122618") : Color.FromArgb(220, 240, 246, 252))
                : UiTheme.TextMuted;

            float bw = IsSelected ? Math.Max(2f, 2f * ScaleFactor) : Math.Max(1f, 1f * ScaleFactor);
            float r = Math.Max(4f, 6f * ScaleFactor);
            var rect = new RectangleF(bw * 0.5f, bw * 0.5f, Width - bw - 1f, Height - bw - 1f);
            using (var path = UiTheme.RoundedRect(rect.X, rect.Y, rect.Width, rect.Height, r))
            using (var br = new SolidBrush(fill))
            using (var pen = new Pen(border, bw))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            if (string.IsNullOrEmpty(SubText))
            {
                using (var fTitle = UiTheme.PxFont("Segoe UI", 12.5f, ScaleFactor, FontStyle.Bold))
                {
                    TextRenderer.DrawText(g, TitleText ?? "", fTitle, ClientRectangle, fg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
            }
            else
            {
                int mid = Height / 2;
                var topRect = new Rectangle(2, UiTheme.ScalePx(4, ScaleFactor), Width - 4, mid - UiTheme.ScalePx(2, ScaleFactor));
                var botRect = new Rectangle(2, mid - UiTheme.ScalePx(1, ScaleFactor), Width - 4, Height - mid - UiTheme.ScalePx(4, ScaleFactor));
                using (var fTitle = UiTheme.PxFont("Segoe UI", 12.5f, ScaleFactor, FontStyle.Bold))
                using (var fSub = UiTheme.PxFont("Segoe UI", 10.5f, ScaleFactor, FontStyle.Regular))
                {
                    TextRenderer.DrawText(g, TitleText ?? "", fTitle, topRect, fg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                    TextRenderer.DrawText(g, SubText, fSub, botRect, subFg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
            }
        }
    }

    sealed class ReminderScheduler
    {
        private readonly HashSet<string> _firedKeys = new HashSet<string>(StringComparer.Ordinal);
        private string _lastDateKey = "";
        private string _cachedRawTimes;
        private List<TimeSpan> _cachedSlots;
        private DateTime? _snoozeUntil;
        private int _snoozeCountToday;

        public DateTime? SnoozeUntil { get { return _snoozeUntil; } }
        public int SnoozeCountToday { get { return _snoozeCountToday; } }

        public static List<TimeSpan> ParseTimes(string raw)
        {
            var unique = new SortedSet<int>();
            if (!string.IsNullOrWhiteSpace(raw))
            {
                string[] parts = raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    TimeSpan ts;
                    if (TryParseTime(parts[i], out ts))
                    {
                        unique.Add(ts.Hours * 60 + ts.Minutes);
                    }
                }
            }
            if (unique.Count == 0)
            {
                unique.Add(21 * 60 + 30); // default 21:30
            }
            var result = new List<TimeSpan>(unique.Count);
            foreach (int mins in unique)
            {
                result.Add(TimeSpan.FromMinutes(mins));
            }
            return result;
        }

        public static bool TryParseTime(string text, out TimeSpan result)
        {
            result = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string s = text.Trim();
            string[] parts = s.Split(':');
            if (parts.Length != 2) return false;
            int h, m;
            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) return false;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out m)) return false;
            if (h < 0 || h > 23 || m < 0 || m > 59) return false;
            result = new TimeSpan(h, m, 0);
            return true;
        }

        public static string FormatTimes(IEnumerable<TimeSpan> times)
        {
            var unique = new SortedSet<int>();
            if (times != null)
            {
                foreach (TimeSpan ts in times)
                {
                    int mins = Math.Max(0, Math.Min(23 * 60 + 59, ts.Hours * 60 + ts.Minutes));
                    unique.Add(mins);
                }
            }
            if (unique.Count == 0) return "21:30";
            var list = new List<string>(unique.Count);
            foreach (int mins in unique)
            {
                int h = mins / 60;
                int m = mins % 60;
                list.Add(string.Format(CultureInfo.InvariantCulture, "{0:D2}:{1:D2}", h, m));
            }
            return string.Join(",", list.ToArray());
        }

        public void ResetForDay(string dateKey)
        {
            if (_lastDateKey == dateKey) return;
            _lastDateKey = dateKey;
            _firedKeys.Clear();
            _snoozeUntil = null;
            _snoozeCountToday = 0;
        }

        public void LoadFiredState(string raw, string todayDateKey)
        {
            ResetForDay(todayDateKey);
            if (string.IsNullOrWhiteSpace(raw)) return;
            string prefix = todayDateKey + "|";
            string[] parts = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string key = parts[i].Trim();
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    _firedKeys.Add(key);
                }
            }
        }

        public string ExportFiredState()
        {
            if (_firedKeys.Count == 0) return "";
            var list = new List<string>(_firedKeys);
            list.Sort(StringComparer.Ordinal);
            return string.Join(",", list.ToArray());
        }

        public void ClearSnooze()
        {
            _snoozeUntil = null;
        }

        public bool CanSnooze(int maxSnoozes)
        {
            return maxSnoozes > 0 && _snoozeCountToday < maxSnoozes;
        }

        public bool TrySnooze(DateTime now, int snoozeMinutes, int maxSnoozes, out DateTime until)
        {
            ResetForDay(ActivityStore.DateKey(now));
            until = DateTime.MinValue;
            if (!CanSnooze(maxSnoozes)) return false;
            int mins = Math.Max(5, Math.Min(240, snoozeMinutes));
            _snoozeCountToday++;
            _snoozeUntil = now.AddMinutes(mins);
            until = _snoozeUntil.Value;
            return true;
        }

        public bool ShouldFire(DateTime now, bool enabled, bool hasToday, string reminderTimesCsv, out string reason)
        {
            reason = null;
            string dateKey = ActivityStore.DateKey(now);
            ResetForDay(dateKey);

            if (hasToday)
            {
                _snoozeUntil = null;
                return false;
            }
            if (!enabled) return false;

            if (_snoozeUntil.HasValue && now >= _snoozeUntil.Value)
            {
                _snoozeUntil = null;
                reason = "snooze";
                return true;
            }

            string normalizedRaw = reminderTimesCsv ?? "";
            if (_cachedSlots == null || !string.Equals(_cachedRawTimes, normalizedRaw, StringComparison.Ordinal))
            {
                _cachedRawTimes = normalizedRaw;
                _cachedSlots = ParseTimes(normalizedRaw);
            }
            List<TimeSpan> slots = _cachedSlots;
            TimeSpan tod = now.TimeOfDay;
            TimeSpan window = TimeSpan.FromMinutes(15);

            for (int i = 0; i < slots.Count; i++)
            {
                TimeSpan slot = slots[i];
                string slotStr = string.Format(CultureInfo.InvariantCulture, "{0:D2}:{1:D2}", slot.Hours, slot.Minutes);
                string key = dateKey + "|" + slotStr;
                if (_firedKeys.Contains(key)) continue;

                if (tod >= slot && tod < slot.Add(window))
                {
                    _firedKeys.Add(key);
                    reason = slotStr;
                    return true;
                }
            }
            return false;
        }
    }
}
