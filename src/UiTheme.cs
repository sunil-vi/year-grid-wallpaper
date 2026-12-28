using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace YearGridWidget
{
    static class UiTheme
    {
        public static readonly Color Bg = ColorTranslator.FromHtml("#0d1117");
        public static readonly Color Surface = ColorTranslator.FromHtml("#161b22");
        public static readonly Color SurfaceAlt = ColorTranslator.FromHtml("#1c2128");
        public static readonly Color Border = ColorTranslator.FromHtml("#30363d");
        public static readonly Color CardBorder = ColorTranslator.FromHtml("#21262d");
        public static readonly Color TextPrimary = ColorTranslator.FromHtml("#f0f6fc");
        public static readonly Color TextMuted = ColorTranslator.FromHtml("#a5b1bd");
        public static readonly Color TextDim = ColorTranslator.FromHtml("#8b949e");
        public static readonly Color Accent = ColorTranslator.FromHtml("#39d353");
        public static readonly Color AccentBtn = ColorTranslator.FromHtml("#238636");
        public static readonly Color AccentBtnHover = ColorTranslator.FromHtml("#2ea043");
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
                    return Color.FromArgb(40 + level * 14, 255, 255, 255);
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

        public static float GetDpiScale(Control c)
        {
            try
            {
                using (var g = c.CreateGraphics())
                {
                    float s = g.DpiX / 96f;
                    return s < 1f ? 1f : (s > 3f ? 3f : s);
                }
            }
            catch
            {
                return 1f;
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyDarkTitleBar(Form form)
        {
            try
            {
                int dark = 1;
                // DWMWA_USE_IMMERSIVE_DARK_MODE (Win11 / Win10 20H1+)
                if (DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, 19, ref dark, sizeof(int));
                }
                // DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWCP_ROUND = 2
                int round = 2;
                DwmSetWindowAttribute(form.Handle, 33, ref round, sizeof(int));
            }
            catch { }
        }

        public static Button CreateButton(string text, bool primary, bool danger)
        {
            var btn = new DarkButton
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = danger ? Danger : TextPrimary,
                BackColor = primary ? AccentBtn : SurfaceAlt,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = primary ? AccentBtnHover : Border;
            btn.FlatAppearance.MouseOverBackColor = primary ? AccentBtnHover : ColorTranslator.FromHtml("#262c36");
            btn.FlatAppearance.MouseDownBackColor = primary ? ColorTranslator.FromHtml("#196c2e") : ColorTranslator.FromHtml("#30363d");
            return btn;
        }
    }

    sealed class DarkButton : Button
    {
        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaint(pevent);
            if (!Enabled)
            {
                using (var b = new SolidBrush(UiTheme.Surface))
                    pevent.Graphics.FillRectangle(b, ClientRectangle);
                using (var p = new Pen(UiTheme.CardBorder, 1f))
                    pevent.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
                TextRenderer.DrawText(
                    pevent.Graphics,
                    Text,
                    Font,
                    ClientRectangle,
                    ColorTranslator.FromHtml("#545d68"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    sealed class ReminderScheduler
    {
        private readonly HashSet<string> _firedKeys = new HashSet<string>(StringComparer.Ordinal);
        private string _lastDateKey = "";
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

            List<TimeSpan> slots = ParseTimes(reminderTimesCsv);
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
