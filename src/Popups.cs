using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace YearGridWidget
{
    sealed class QuickRateForm : Form
    {
        private readonly float _s;
        private readonly ActivityStore _store;
        private readonly Action<DateTime, int?, string> _onSave;
        private readonly DateTime _maxDate;
        private DateTime _selectedDate;
        private int? _selectedLevel;
        private bool _updatingDatePicker;

        private readonly DateTimePicker _datePicker;
        private readonly DarkActionButton _btnPrevDay;
        private readonly DarkActionButton _btnNextDay;
        private readonly RatingTileButton[] _levelButtons;
        private readonly int[] _levelValues =
        {
            ActivityStore.LevelPeak,
            ActivityStore.LevelDeep,
            ActivityStore.LevelGood,
            ActivityStore.LevelLow,
            ActivityStore.LevelMissed,
            ActivityStore.LevelRest
        };
        private readonly Label _lblStatus;
        private readonly TextBox _txtNote;
        private readonly DarkActionButton _btnClear;
        private readonly DarkActionButton _btnSave;
        private readonly DarkActionButton _btnCancel;

        private int S(float px) { return UiTheme.ScalePx(px, _s); }

        public QuickRateForm(ActivityStore store, DateTime initialDate, Action<DateTime, int?, string> onSave)
        {
            _s = UiTheme.GetSystemDpiScale();
            _store = store;
            _onSave = onSave;
            _maxDate = DateTime.Now.Date;
            _selectedDate = initialDate.Date > _maxDate ? _maxDate : initialDate.Date;

            AutoScaleMode = AutoScaleMode.None;
            Text = "Quick Rate & Note";
            Icon = UiTheme.GetSharedAppIcon();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = UiTheme.PxFont("Segoe UI", 13f, _s, FontStyle.Regular);

            int pad = S(20);
            int innerW = S(556);
            int cw = innerW + pad * 2;

            // Header row
            var lblTitle = new Label
            {
                Text = "Log Daily Focus",
                Location = new Point(pad, S(16)),
                Size = new Size(S(240), S(32)),
                Font = UiTheme.PxFont("Segoe UI", 19f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft
            };

            int dpRight = pad + innerW;
            int navW = S(32);
            int navH = S(30);
            int dpW = S(186);

            _btnNextDay = UiTheme.CreateButton("›", false, false, 15f, _s);
            _btnNextDay.Location = new Point(dpRight - navW, S(17));
            _btnNextDay.Size = new Size(navW, navH);
            _btnNextDay.Click += (s, e) => SetDate(_selectedDate.AddDays(1));

            _datePicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "ddd, MMM dd, yyyy",
                MaxDate = _maxDate,
                Value = _selectedDate,
                Location = new Point(_btnNextDay.Left - S(6) - dpW, S(18)),
                Size = new Size(dpW, S(28)),
                Font = UiTheme.PxFont("Segoe UI", 13f, _s, FontStyle.Regular)
            };
            _datePicker.ValueChanged += (s, e) =>
            {
                if (_updatingDatePicker) return;
                SetDate(_datePicker.Value.Date);
            };

            _btnPrevDay = UiTheme.CreateButton("‹", false, false, 15f, _s);
            _btnPrevDay.Location = new Point(_datePicker.Left - S(6) - navW, S(17));
            _btnPrevDay.Size = new Size(navW, navH);
            _btnPrevDay.Click += (s, e) => SetDate(_selectedDate.AddDays(-1));

            int y = S(62);
            var lblRate = new Label
            {
                Text = "RATING  (keys 0–4, R = Rest · Alt+key while typing)",
                Location = new Point(pad, y),
                Size = new Size(innerW, S(20)),
                Font = UiTheme.PxFont("Segoe UI", 11f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            y += S(24);
            _levelButtons = new RatingTileButton[6];
            string[] line1 = { "4 · Peak", "3 · Deep", "2 · Good", "1 · Low", "0 · Missed", "Rest" };
            string[] line2 = { "7h+", "5–6h", "3–4h", "1–2h", "None", "Off day" };
            int gap = S(8);
            int tileW = (innerW - gap * 5) / 6;
            int tileH = S(58);
            for (int i = 0; i < 6; i++)
            {
                int lvl = _levelValues[i];
                var btn = new RatingTileButton
                {
                    Level = lvl,
                    TitleText = line1[i],
                    SubText = line2[i],
                    ScaleFactor = _s,
                    Location = new Point(pad + i * (tileW + gap), y),
                    Size = new Size(tileW, tileH),
                    TabIndex = i + 1
                };
                btn.Click += (s, e) =>
                {
                    _selectedLevel = lvl;
                    UpdateLevelSelectionVisuals();
                };
                _levelButtons[i] = btn;
                Controls.Add(btn);
            }

            y += tileH + S(8);
            _lblStatus = new Label
            {
                Text = "",
                Location = new Point(pad, y),
                Size = new Size(innerW, S(22)),
                Font = UiTheme.PxFont("Segoe UI", 12f, _s, FontStyle.Regular),
                ForeColor = UiTheme.TextDim,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            y += S(30);
            var lblNote = new Label
            {
                Text = "NOTE  (optional — supports multiple lines)",
                Location = new Point(pad, y),
                Size = new Size(innerW, S(20)),
                Font = UiTheme.PxFont("Segoe UI", 11f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            y += S(24);
            Panel noteWrap;
            _txtNote = UiTheme.CreateBorderedTextBox(true, UiTheme.Surface, 13f, _s, out noteWrap);
            noteWrap.Location = new Point(pad, y);
            noteWrap.Size = new Size(innerW, S(112));
            _txtNote.TabIndex = 10;

            y += S(112) + S(8);
            var lblHint = new Label
            {
                Text = "Ctrl+Enter to save  ·  Esc to close",
                Location = new Point(pad, y),
                Size = new Size(innerW, S(20)),
                Font = UiTheme.PxFont("Segoe UI", 11.5f, _s, FontStyle.Regular),
                ForeColor = UiTheme.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };

            y += S(30);
            var footerLine = new Panel
            {
                Location = new Point(0, y),
                Size = new Size(cw, Math.Max(1, S(1))),
                BackColor = UiTheme.CardBorder
            };

            y += S(14);
            int btnH = S(34);
            _btnClear = UiTheme.CreateButton("Clear Day", false, true, 12.5f, _s);
            _btnClear.Location = new Point(pad, y);
            _btnClear.Size = new Size(S(104), btnH);
            _btnClear.Click += (s, e) =>
            {
                _onSave(_selectedDate, null, null);
                DialogResult = DialogResult.OK;
                Close();
            };

            _btnSave = UiTheme.CreateButton("Save", true, false, 12.5f, _s);
            _btnSave.Location = new Point(pad + innerW - S(96), y);
            _btnSave.Size = new Size(S(96), btnH);
            _btnSave.Click += (s, e) => SaveAndClose();

            _btnCancel = UiTheme.CreateButton("Cancel", false, false, 12.5f, _s);
            _btnCancel.Location = new Point(_btnSave.Left - S(8) - S(92), y);
            _btnCancel.Size = new Size(S(92), btnH);
            _btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            ClientSize = new Size(cw, y + btnH + pad);

            Controls.Add(lblTitle);
            Controls.Add(_btnPrevDay);
            Controls.Add(_datePicker);
            Controls.Add(_btnNextDay);
            Controls.Add(lblRate);
            Controls.Add(_lblStatus);
            Controls.Add(lblNote);
            Controls.Add(noteWrap);
            Controls.Add(lblHint);
            Controls.Add(footerLine);
            Controls.Add(_btnClear);
            Controls.Add(_btnCancel);
            Controls.Add(_btnSave);

            KeyDown += OnFormKeyDown;
            Load += (s, e) =>
            {
                UiTheme.ApplyDarkTitleBar(this);
                PositionNearCorner();
                LoadDateEntry();
                _txtNote.Focus();
                _txtNote.SelectionStart = _txtNote.Text.Length;
            };
            // Drop TopMost once user clicks another app so we never sit above games/IDEs/browsers
            Deactivate += (s, e) => { if (TopMost) TopMost = false; };
        }

        private void PositionNearCorner()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x = wa.Right - Width - S(20);
            int y = wa.Bottom - Height - S(20);
            if (Owner != null && Owner.Visible)
            {
                x = Owner.Left + (Owner.Width - Width) / 2;
                y = Owner.Top + (Owner.Height - Height) / 2;
            }
            Location = new Point(x, y);
            UiTheme.ClampToWorkArea(this);
        }

        public void SetDate(DateTime dt)
        {
            DateTime clamped = dt.Date > _maxDate ? _maxDate : dt.Date;
            if (clamped < _datePicker.MinDate) clamped = _datePicker.MinDate;
            _selectedDate = clamped;
            _updatingDatePicker = true;
            _datePicker.Value = _selectedDate;
            _updatingDatePicker = false;
            LoadDateEntry();
        }

        private void LoadDateEntry()
        {
            ActivityEntry entry;
            if (_store.TryGetEntry(_selectedDate, out entry))
            {
                _selectedLevel = entry.Level;
                _txtNote.Text = (entry.Note ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n");
                _btnClear.Enabled = true;
                _lblStatus.Text = "Current: " + ActivityStore.LevelLabel(entry.Level);
                _lblStatus.ForeColor = UiTheme.TextMuted;
            }
            else
            {
                _selectedLevel = null;
                _txtNote.Text = "";
                _btnClear.Enabled = false;
                _lblStatus.Text = "Not yet logged for " + _selectedDate.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture);
                _lblStatus.ForeColor = UiTheme.TextDim;
            }
            _btnNextDay.Enabled = _selectedDate < _maxDate;
            UpdateLevelSelectionVisuals();
        }

        private void UpdateLevelSelectionVisuals()
        {
            for (int i = 0; i < _levelButtons.Length; i++)
            {
                _levelButtons[i].IsSelected = _selectedLevel.HasValue && _selectedLevel.Value == _levelValues[i];
                _levelButtons[i].Invalidate();
            }
            _btnSave.Enabled = _selectedLevel.HasValue;
        }

        private void SaveAndClose()
        {
            if (!_selectedLevel.HasValue)
            {
                _lblStatus.Text = "Select a rating level first (Rest or 0–4).";
                _lblStatus.ForeColor = UiTheme.Warning;
                return;
            }
            string note = _txtNote.Text.Replace("\r\n", "\n").TrimEnd();
            _onSave(_selectedDate, _selectedLevel.Value, note);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                SaveAndClose();
                e.Handled = true;
                return;
            }
            if (!_txtNote.Focused || e.Alt)
            {
                if (e.KeyCode == Keys.D4 || e.KeyCode == Keys.NumPad4) { _selectedLevel = ActivityStore.LevelPeak; UpdateLevelSelectionVisuals(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.D3 || e.KeyCode == Keys.NumPad3) { _selectedLevel = ActivityStore.LevelDeep; UpdateLevelSelectionVisuals(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2) { _selectedLevel = ActivityStore.LevelGood; UpdateLevelSelectionVisuals(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) { _selectedLevel = ActivityStore.LevelLow; UpdateLevelSelectionVisuals(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0) { _selectedLevel = ActivityStore.LevelMissed; UpdateLevelSelectionVisuals(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.R) { _selectedLevel = ActivityStore.LevelRest; UpdateLevelSelectionVisuals(); e.Handled = true; e.SuppressKeyPress = true; }
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }

    sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
    }

    sealed class CalendarForm : Form
    {
        private readonly float _s;
        private readonly ActivityStore _store;
        private readonly Action<DateTime, int?, string> _onSave;
        private readonly Action<DateTime> _onOpenQuickRate;
        private readonly Action<int> _onOpenStats;

        private int _year;
        private DateTime _selectedDate;
        private DateTime? _hoveredDate;
        private readonly List<DayCell> _cells = new List<DayCell>();
        private readonly Dictionary<DateTime, RectangleF> _cellRects = new Dictionary<DateTime, RectangleF>();
        private Bitmap _gridCache;
        private string _gridCacheKey = "";
        private float _cachedCellRadius = 2f;

        private readonly Panel _topBar;
        private readonly DarkActionButton _btnPrevYear;
        private readonly ComboBox _cmbYear;
        private readonly DarkActionButton _btnNextYear;
        private readonly Label _lblSummary;
        private readonly DarkActionButton _btnStats;
        private readonly DoubleBufferedPanel _gridPanel;
        private readonly Label _lblHover;

        private readonly Panel _inspector;
        private readonly Panel _quickRow;
        private readonly Label _lblSelectedDate;
        private readonly Label _lblSelectedLevel;
        private readonly Label _lblNoteCap;
        private readonly RatingTileButton[] _quickBtns;
        private readonly int[] _quickLevels =
        {
            ActivityStore.LevelPeak,
            ActivityStore.LevelDeep,
            ActivityStore.LevelGood,
            ActivityStore.LevelLow,
            ActivityStore.LevelMissed,
            ActivityStore.LevelRest
        };
        private readonly DarkActionButton _btnClearDay;
        private readonly DarkActionButton _btnFullEdit;
        private readonly Panel _noteWrap;
        private readonly TextBox _txtNote;
        private readonly DarkActionButton _btnSaveNote;
        private bool _updatingYears;

        private struct DayCell
        {
            public DateTime Date;
            public RectangleF Rect;
            public bool IsFuture;
        }

        private int S(float px) { return UiTheme.ScalePx(px, _s); }

        public CalendarForm(
            ActivityStore store,
            Action<DateTime, int?, string> onSave,
            Action<DateTime> onOpenQuickRate,
            Action<int> onOpenStats)
        {
            _s = UiTheme.GetSystemDpiScale();
            _store = store;
            _onSave = onSave;
            _onOpenQuickRate = onOpenQuickRate;
            _onOpenStats = onOpenStats;
            _year = DateTime.Now.Year;
            _selectedDate = DateTime.Now.Date;

            AutoScaleMode = AutoScaleMode.None;
            Text = "Year Grid — Calendar & History";
            Icon = UiTheme.GetSharedAppIcon();
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(S(960), S(520));
            ClientSize = new Size(S(1060), S(560));
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = UiTheme.PxFont("Segoe UI", 13f, _s, FontStyle.Regular);
            KeyPreview = true;

            int pad = S(20);

            _topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(58),
                BackColor = UiTheme.Bg
            };

            _btnPrevYear = UiTheme.CreateButton("‹", false, false, 15f, _s);
            _btnPrevYear.Size = new Size(S(32), S(30));
            _btnPrevYear.Click += (s, e) => SelectYear(_year - 1);

            _cmbYear = UiTheme.CreateDarkComboBox(_s, 13.5f);
            _cmbYear.Size = new Size(S(88), S(30));
            _cmbYear.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingYears || _cmbYear.SelectedItem == null) return;
                int y;
                if (int.TryParse(_cmbYear.SelectedItem.ToString(), out y)) SelectYear(y);
            };

            _btnNextYear = UiTheme.CreateButton("›", false, false, 15f, _s);
            _btnNextYear.Size = new Size(S(32), S(30));
            _btnNextYear.Click += (s, e) => SelectYear(_year + 1);

            _btnStats = UiTheme.CreateButton("Stats & Review…", false, false, 12.5f, _s);
            _btnStats.Size = new Size(S(152), S(32));
            _btnStats.Click += (s, e) => { if (_onOpenStats != null) _onOpenStats(_year); };

            _lblSummary = new Label
            {
                ForeColor = UiTheme.TextMuted,
                Font = UiTheme.PxFont("Consolas", 12.5f, _s, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseMnemonic = false
            };

            _topBar.Controls.Add(_btnPrevYear);
            _topBar.Controls.Add(_cmbYear);
            _topBar.Controls.Add(_btnNextYear);
            _topBar.Controls.Add(_lblSummary);
            _topBar.Controls.Add(_btnStats);
            _topBar.Resize += (s, e) => LayoutTopBar();

            _lblHover = new Label
            {
                Dock = DockStyle.Bottom,
                Height = S(28),
                Padding = new Padding(pad, 0, pad, 0),
                BackColor = UiTheme.Bg,
                ForeColor = UiTheme.TextDim,
                Font = UiTheme.PxFont("Consolas", 11.5f, _s, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                AutoEllipsis = true,
                Text = "Click any past day or Today to backfill rating & note · Double-click to open Quick Rate popup"
            };

            _inspector = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = S(186),
                BackColor = UiTheme.Surface
            };
            _inspector.Paint += (s, e) =>
            {
                using (var p = new Pen(UiTheme.Border, Math.Max(1f, _s)))
                    e.Graphics.DrawLine(p, 0, 0, _inspector.Width, 0);
            };

            _lblSelectedDate = new Label
            {
                Font = UiTheme.PxFont("Segoe UI", 14.5f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            _lblSelectedLevel = new Label
            {
                Font = UiTheme.PxFont("Segoe UI", 12f, _s, FontStyle.Regular),
                ForeColor = UiTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            _quickRow = new Panel
            {
                BackColor = UiTheme.Surface
            };

            _quickBtns = new RatingTileButton[6];
            string[] qLabels = { "4 · Peak", "3 · Deep", "2 · Good", "1 · Low", "0 · Missed", "Rest" };
            for (int i = 0; i < 6; i++)
            {
                int lvl = _quickLevels[i];
                var b = new RatingTileButton
                {
                    Level = lvl,
                    TitleText = qLabels[i],
                    SubText = null,
                    ScaleFactor = _s,
                    Height = S(34)
                };
                b.Click += (s, e) =>
                {
                    ActivityEntry existing;
                    string note = _store.TryGetEntry(_selectedDate, out existing) ? existing.Note : "";
                    _onSave(_selectedDate, lvl, note);
                    RefreshData();
                };
                _quickBtns[i] = b;
                _quickRow.Controls.Add(b);
            }

            _btnClearDay = UiTheme.CreateButton("Clear", false, true, 12f, _s);
            _btnClearDay.Click += (s, e) =>
            {
                _onSave(_selectedDate, null, null);
                RefreshData();
            };

            _btnFullEdit = UiTheme.CreateButton("Popup…", false, false, 12f, _s);
            _btnFullEdit.Click += (s, e) => { if (_onOpenQuickRate != null) _onOpenQuickRate(_selectedDate); };

            _quickRow.Controls.Add(_btnClearDay);
            _quickRow.Controls.Add(_btnFullEdit);

            _lblNoteCap = new Label
            {
                Text = "NOTE",
                Font = UiTheme.PxFont("Segoe UI", 10.5f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _txtNote = UiTheme.CreateBorderedTextBox(true, UiTheme.Bg, 13f, _s, out _noteWrap);

            _btnSaveNote = UiTheme.CreateButton("Save Note", true, false, 12.5f, _s);
            _btnSaveNote.Click += (s, e) => SaveSelectedNote();

            _inspector.Controls.Add(_lblSelectedDate);
            _inspector.Controls.Add(_lblSelectedLevel);
            _inspector.Controls.Add(_quickRow);
            _inspector.Controls.Add(_lblNoteCap);
            _inspector.Controls.Add(_noteWrap);
            _inspector.Controls.Add(_btnSaveNote);
            _inspector.Resize += (s, e) => LayoutInspector();

            _gridPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Bg,
                Cursor = Cursors.Default
            };
            _gridPanel.Paint += OnGridPaint;
            _gridPanel.MouseMove += OnGridMouseMove;
            _gridPanel.MouseLeave += (s, e) =>
            {
                if (_hoveredDate.HasValue)
                {
                    DateTime? prevHover = _hoveredDate;
                    _hoveredDate = null;
                    _lblHover.Text = "Click any past day or Today to backfill rating & note · Double-click to open Quick Rate popup";
                    InvalidateGridCell(prevHover);
                }
            };
            _gridPanel.MouseClick += OnGridMouseClick;
            _gridPanel.MouseDoubleClick += OnGridMouseDoubleClick;
            _gridPanel.Resize += (s, e) => _gridPanel.Invalidate();

            Controls.Add(_gridPanel);
            Controls.Add(_lblHover);
            Controls.Add(_inspector);
            Controls.Add(_topBar);

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.Control && e.KeyCode == Keys.Enter && _txtNote.Focused)
                {
                    SaveSelectedNote();
                    e.Handled = true;
                }
            };
            Load += (s, e) =>
            {
                UiTheme.ApplyDarkTitleBar(this);
                UiTheme.ClampToWorkArea(this);
                LayoutTopBar();
                LayoutInspector();
                PopulateYearDropdown();
                RefreshData();
            };
        }

        private void LayoutTopBar()
        {
            int pad = S(20);
            int w = _topBar.ClientSize.Width;
            _btnPrevYear.SetBounds(pad, S(14), S(32), S(30));
            _cmbYear.SetBounds(_btnPrevYear.Right + S(6), S(14), S(88), S(30));
            _btnNextYear.SetBounds(_cmbYear.Right + S(6), S(14), S(32), S(30));

            int statsW = S(152);
            _btnStats.SetBounds(Math.Max(_btnNextYear.Right + S(12), w - pad - statsW), S(13), statsW, S(32));
            int sumLeft = _btnNextYear.Right + S(16);
            _lblSummary.SetBounds(sumLeft, S(14), Math.Max(S(60), _btnStats.Left - sumLeft - S(12)), S(30));
        }

        private void LayoutInspector()
        {
            int pad = S(20);
            int w = _inspector.ClientSize.Width;
            int innerW = Math.Max(S(400), w - pad * 2);

            _lblSelectedDate.SetBounds(pad, S(14), S(210), S(24));
            _lblSelectedLevel.SetBounds(pad, S(38), S(210), S(20));

            int qrLeft = pad + S(218);
            int qrWidth = Math.Max(S(420), w - pad - qrLeft);
            _quickRow.SetBounds(qrLeft, S(16), qrWidth, S(36));

            int gap = S(6);
            int clearW = S(72);
            int popupW = S(82);
            int rightReserve = clearW + gap + popupW + S(12);
            int availBtns = Math.Max(S(240), qrWidth - rightReserve);
            int bw = (availBtns - gap * 5) / 6;
            int x = 0;
            for (int i = 0; i < _quickBtns.Length; i++)
            {
                _quickBtns[i].SetBounds(x, 0, bw, S(34));
                x += bw + gap;
            }
            _btnFullEdit.SetBounds(qrWidth - popupW, 0, popupW, S(34));
            _btnClearDay.SetBounds(_btnFullEdit.Left - gap - clearW, 0, clearW, S(34));

            _lblNoteCap.SetBounds(pad, S(68), S(120), S(18));

            int saveW = S(112);
            int noteW = Math.Max(S(200), innerW - saveW - S(12));
            _noteWrap.SetBounds(pad, S(90), noteW, S(78));
            _btnSaveNote.SetBounds(_noteWrap.Right + S(12), S(90), saveW, S(36));
        }

        private void PopulateYearDropdown()
        {
            _updatingYears = true;
            int curYear = DateTime.Now.Year;
            List<int> years = _store.GetAvailableYears(curYear);
            if (!years.Contains(_year)) years.Add(_year);
            years.Sort();
            years.Reverse();

            _cmbYear.Items.Clear();
            foreach (int y in years) _cmbYear.Items.Add(y.ToString(CultureInfo.InvariantCulture));
            _cmbYear.SelectedItem = _year.ToString(CultureInfo.InvariantCulture);
            _btnNextYear.Enabled = _year < curYear;
            _updatingYears = false;
        }

        public void SelectYear(int year)
        {
            int curYear = DateTime.Now.Year;
            if (year > curYear) year = curYear;
            if (year < 2000) year = 2000;
            _year = year;
            if (_selectedDate.Year != _year)
            {
                _selectedDate = _year == curYear ? DateTime.Now.Date : new DateTime(_year, 12, 31);
            }
            PopulateYearDropdown();
            RefreshData();
        }

        public void RefreshData()
        {
            PopulateYearDropdown();
            YearStats st = _store.GetYearStats(_year, DateTime.Now.Date);
            _lblSummary.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Streak: {0}d · Best: {1}d · Avg: {2:F2}/4 · {3} work / {4} rest · {5}",
                st.CurrentStreak, st.YearLongestStreak, st.Average, st.RatedWorkDays, st.RestDays,
                UiTheme.Plural(st.NotesCount, "note", "notes"));
            UpdateInspector();
            _gridPanel.Invalidate();
        }

        private void UpdateInspector()
        {
            _lblSelectedDate.Text = _selectedDate.ToString("ddd, MMM dd, yyyy", CultureInfo.InvariantCulture);
            ActivityEntry entry;
            bool hasEntry = _store.TryGetEntry(_selectedDate, out entry);
            _lblSelectedLevel.Text = hasEntry ? ActivityStore.LevelLabel(entry.Level) : "Unrated";
            _lblSelectedLevel.ForeColor = UiTheme.TextMuted;
            _txtNote.Text = hasEntry ? (entry.Note ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n") : "";
            _btnClearDay.Enabled = hasEntry;
            _btnSaveNote.Enabled = hasEntry;

            for (int i = 0; i < _quickBtns.Length; i++)
            {
                _quickBtns[i].IsSelected = hasEntry && entry.Level == _quickLevels[i];
                _quickBtns[i].Invalidate();
            }
        }

        private void SaveSelectedNote()
        {
            ActivityEntry entry;
            if (!_store.TryGetEntry(_selectedDate, out entry))
            {
                _lblSelectedLevel.Text = "Pick a rating first (0–4 or Rest).";
                _lblSelectedLevel.ForeColor = UiTheme.Warning;
                return;
            }
            string note = _txtNote.Text.Replace("\r\n", "\n").TrimEnd();
            _onSave(_selectedDate, entry.Level, note);
            RefreshData();
        }

        private void InvalidateGridCell(DateTime? dt)
        {
            if (!dt.HasValue) return;
            RectangleF rect;
            if (_cellRects.TryGetValue(dt.Value, out rect))
            {
                int pad = Math.Max(3, S(4));
                _gridPanel.Invalidate(Rectangle.Ceiling(new RectangleF(rect.X - pad, rect.Y - pad, rect.Width + pad * 2, rect.Height + pad * 2)));
            }
        }

        private void EnsureGridCache(int w, int h, DateTime today)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "{0}|{1}x{2}|v{3}|{4:yyyy-MM-dd}", _year, w, h, _store.Version, today);
            if (_gridCache != null && _gridCacheKey == key) return;

            if (_gridCache != null) { _gridCache.Dispose(); _gridCache = null; }
            _gridCache = new Bitmap(Math.Max(1, w), Math.Max(1, h), System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            _gridCacheKey = key;

            using (var g = Graphics.FromImage(_gridCache))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(UiTheme.Bg);

                DateTime yearStart = new DateTime(_year, 1, 1);
                DateTime yearEnd = new DateTime(_year + 1, 1, 1);
                int daysInYear = (yearEnd - yearStart).Days;
                int firstDow = (int)yearStart.DayOfWeek;
                int totalCols = (firstDow + (daysInYear - 1)) / 7 + 1;

                float padX = 20f * _s;
                float dayLabelW = 42f * _s;
                float monthLabelH = 24f * _s;
                float legendH = 26f * _s;
                float cardPadX = 20f * _s;
                float cardPadY = 16f * _s;

                float availW = Math.Max(200f, w - padX * 2f - cardPadX * 2f - dayLabelW);
                float availH = Math.Max(80f, h - 18f * _s - cardPadY * 2f - monthLabelH - legendH);

                float ratioGap = 0.27f;
                float stepW = availW / (totalCols - ratioGap);
                float stepH = availH / (7f - ratioGap);
                float cellStep = Math.Max(6f * _s, Math.Min(26f * _s, Math.Min(stepW, stepH)));
                float cellGap = cellStep * ratioGap / (1f + ratioGap);
                float cellSize = cellStep - cellGap;
                float radius = Math.Max(1.5f, cellSize * 0.19f);
                _cachedCellRadius = radius;

                float gridW = totalCols * cellStep - cellGap;
                float gridH = 7f * cellStep - cellGap;
                float cardW = cardPadX * 2f + dayLabelW + gridW;
                float cardH = cardPadY * 2f + monthLabelH + gridH + legendH + 8f * _s;
                float cardX = (w - cardW) / 2f;
                float cardY = Math.Max(6f * _s, (h - cardH) / 2f);

                using (var cardPath = UiTheme.RoundedRect(cardX, cardY, cardW, cardH, 10f * _s))
                using (var cardPen = new Pen(UiTheme.CardBorder, Math.Max(1f, 1.2f * _s)))
                {
                    g.DrawPath(cardPen, cardPath);
                }

                float gridX = cardX + cardPadX + dayLabelW;
                float gridY = cardY + cardPadY + monthLabelH;

                using (var fAxis = UiTheme.PxFont("Segoe UI", 12f, _s, FontStyle.Regular))
                using (var bMuted = new SolidBrush(UiTheme.TextMuted))
                using (var sfMidLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
                {
                    int[] labelRows = { 1, 3, 5 };
                    string[] labelNames = { "Mon", "Wed", "Fri" };
                    for (int i = 0; i < 3; i++)
                    {
                        float ly = gridY + labelRows[i] * cellStep + cellSize / 2f;
                        g.DrawString(labelNames[i], fAxis, bMuted, cardX + cardPadX, ly, sfMidLeft);
                    }

                    float lastRight = -9999f;
                    for (int m = 1; m <= 12; m++)
                    {
                        var ms = new DateTime(_year, m, 1);
                        int col = (firstDow + (ms - yearStart).Days) / 7;
                        float mx = gridX + col * cellStep;
                        string mTxt = ms.ToString("MMM", CultureInfo.InvariantCulture);
                        if (mx > lastRight + 8f * _s)
                        {
                            g.DrawString(mTxt, fAxis, bMuted, mx, cardY + cardPadY);
                            lastRight = mx + g.MeasureString(mTxt, fAxis).Width;
                        }
                    }
                }

                _cells.Clear();
                _cellRects.Clear();
                var fillBrushes = new Dictionary<int, SolidBrush>();
                var borderPens = new Dictionary<int, Pen>();
                int[] allLevels = { ActivityStore.LevelRest, ActivityStore.LevelMissed, ActivityStore.LevelLow, ActivityStore.LevelGood, ActivityStore.LevelDeep, ActivityStore.LevelPeak };
                for (int i = 0; i < allLevels.Length; i++)
                {
                    int lvl = allLevels[i];
                    fillBrushes[lvl] = new SolidBrush(UiTheme.ColorForLevel(lvl));
                    borderPens[lvl] = new Pen(UiTheme.BorderForLevel(lvl), Math.Max(0.8f, 0.9f * _s));
                }
                using (var bUnlogged = new SolidBrush(UiTheme.UnloggedPastFill))
                using (var pUnlogged = new Pen(UiTheme.UnloggedPastBorder, Math.Max(0.8f, 0.9f * _s)))
                using (var bEmpty = new SolidBrush(UiTheme.EmptyFill))
                using (var pEmpty = new Pen(UiTheme.EmptyBorder, Math.Max(0.8f, 0.9f * _s)))
                using (var bDotLight = new SolidBrush(UiTheme.TextPrimary))
                using (var bDotDark = new SolidBrush(ColorTranslator.FromHtml("#0b120e")))
                {
                    for (int d = 0; d < daysInYear; d++)
                    {
                        DateTime dt = yearStart.AddDays(d);
                        int col = (firstDow + d) / 7;
                        int row = (firstDow + d) % 7;
                        float cx = gridX + col * cellStep;
                        float cy = gridY + row * cellStep;
                        var rect = new RectangleF(cx, cy, cellSize, cellSize);

                        _cells.Add(new DayCell { Date = dt, Rect = rect, IsFuture = dt > today });
                        _cellRects[dt] = rect;

                        ActivityEntry entry;
                        bool hasEntry = _store.TryGetEntry(dt, out entry);
                        using (var p = UiTheme.RoundedRect(cx, cy, cellSize, cellSize, radius))
                        {
                            if (hasEntry)
                            {
                                g.FillPath(fillBrushes[entry.Level], p);
                                g.DrawPath(borderPens[entry.Level], p);
                            }
                            else if (dt < today)
                            {
                                g.FillPath(bUnlogged, p);
                                g.DrawPath(pUnlogged, p);
                            }
                            else
                            {
                                g.FillPath(bEmpty, p);
                                g.DrawPath(pEmpty, p);
                            }
                        }

                        if (hasEntry && !string.IsNullOrWhiteSpace(entry.Note) && cellSize >= 9f * _s)
                        {
                            float dr = Math.Max(2.5f * _s, cellSize * 0.23f);
                            g.FillEllipse(
                                entry.Level == ActivityStore.LevelPeak ? bDotDark : bDotLight,
                                cx + cellSize - dr - 1.5f * _s,
                                cy + 1.5f * _s,
                                dr, dr);
                        }
                    }

                    // Legend row
                    float lyRow = gridY + gridH + 14f * _s;
                    using (var fLeg = UiTheme.PxFont("Consolas", 11.5f, _s, FontStyle.Regular))
                    using (var bDim = new SolidBrush(UiTheme.TextDim))
                    {
                        g.DrawString("● Dot indicates day has a note", fLeg, bDim, gridX, lyRow);

                        float lCell = 12f * _s, lGap = 4f * _s, cursor = gridX + gridW;
                        int[] seq = { ActivityStore.LevelPeak, ActivityStore.LevelDeep, ActivityStore.LevelGood, ActivityStore.LevelLow, ActivityStore.LevelMissed, ActivityStore.LevelRest };
                        foreach (int lvl in seq)
                        {
                            cursor -= lCell;
                            using (var sp = UiTheme.RoundedRect(cursor, lyRow + 1.5f * _s, lCell, lCell, 2f * _s))
                            {
                                g.FillPath(fillBrushes[lvl], sp);
                                g.DrawPath(borderPens[lvl], sp);
                            }
                            cursor -= lGap;
                        }
                        string legLbl = "Rest / 0–4 ";
                        float lw = g.MeasureString(legLbl, fLeg).Width;
                        g.DrawString(legLbl, fLeg, bDim, cursor - lw, lyRow);
                    }
                }
                foreach (var b in fillBrushes.Values) b.Dispose();
                foreach (var p in borderPens.Values) p.Dispose();
            }
        }

        private void DrawCellOutline(Graphics g, DateTime dt, Color color, float width)
        {
            RectangleF rect;
            if (!_cellRects.TryGetValue(dt, out rect)) return;
            using (var p = UiTheme.RoundedRect(rect.X, rect.Y, rect.Width, rect.Height, _cachedCellRadius))
            using (var pen = new Pen(color, width))
            {
                g.DrawPath(pen, p);
            }
        }

        private void OnGridPaint(object sender, PaintEventArgs e)
        {
            int w = _gridPanel.ClientSize.Width;
            int h = _gridPanel.ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            DateTime today = DateTime.Now.Date;
            EnsureGridCache(w, h, today);

            Graphics g = e.Graphics;
            Rectangle clip = e.ClipRectangle;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.None;
            g.DrawImage(_gridCache, clip, clip, GraphicsUnit.Pixel);

            g.CompositingMode = CompositingMode.SourceOver;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Default;

            if (today.Year == _year && today != _selectedDate && (!_hoveredDate.HasValue || today != _hoveredDate.Value))
            {
                DrawCellOutline(g, today, UiTheme.Accent, Math.Max(1.2f, 1.4f * _s));
            }
            if (_hoveredDate.HasValue && _hoveredDate.Value != _selectedDate)
            {
                DrawCellOutline(g, _hoveredDate.Value, UiTheme.Info, Math.Max(1.4f, 1.6f * _s));
            }
            if (_selectedDate.Year == _year)
            {
                DrawCellOutline(g, _selectedDate, UiTheme.TextPrimary, Math.Max(1.8f, 2.0f * _s));
            }
        }

        private bool TryHitCell(Point pt, out DayCell hit)
        {
            for (int i = 0; i < _cells.Count; i++)
            {
                if (_cells[i].Rect.Contains(pt))
                {
                    hit = _cells[i];
                    return true;
                }
            }
            hit = new DayCell();
            return false;
        }

        private void OnGridMouseMove(object sender, MouseEventArgs e)
        {
            DayCell hit;
            if (TryHitCell(e.Location, out hit))
            {
                _gridPanel.Cursor = hit.IsFuture ? Cursors.Default : Cursors.Hand;
                if (!_hoveredDate.HasValue || _hoveredDate.Value != hit.Date)
                {
                    DateTime? prevHover = _hoveredDate;
                    _hoveredDate = hit.Date;
                    ActivityEntry entry;
                    bool has = _store.TryGetEntry(hit.Date, out entry);
                    string tag = hit.IsFuture ? "Future day" : (has ? ActivityStore.LevelLabel(entry.Level) : "Unrated");
                    string notePreview = "";
                    if (has && !string.IsNullOrWhiteSpace(entry.Note))
                    {
                        string flat = entry.Note.Replace("\r", " ").Replace("\n", " ").Trim();
                        if (flat.Length > 70) flat = flat.Substring(0, 67) + "…";
                        notePreview = "  ·  \"" + flat + "\"";
                    }
                    _lblHover.Text = hit.Date.ToString("ddd, MMM dd, yyyy", CultureInfo.InvariantCulture) + "  —  " + tag + notePreview;
                    InvalidateGridCell(prevHover);
                    InvalidateGridCell(_hoveredDate);
                }
            }
            else
            {
                _gridPanel.Cursor = Cursors.Default;
                if (_hoveredDate.HasValue)
                {
                    DateTime? prevHover = _hoveredDate;
                    _hoveredDate = null;
                    _lblHover.Text = "Click any past day or Today to backfill rating & note · Double-click to open Quick Rate popup";
                    InvalidateGridCell(prevHover);
                }
            }
        }

        private void OnGridMouseClick(object sender, MouseEventArgs e)
        {
            DayCell hit;
            if (!TryHitCell(e.Location, out hit) || hit.IsFuture) return;
            DateTime prevSel = _selectedDate;
            _selectedDate = hit.Date;
            UpdateInspector();
            InvalidateGridCell(prevSel);
            InvalidateGridCell(_selectedDate);
        }

        private void OnGridMouseDoubleClick(object sender, MouseEventArgs e)
        {
            DayCell hit;
            if (!TryHitCell(e.Location, out hit) || hit.IsFuture) return;
            _selectedDate = hit.Date;
            if (_onOpenQuickRate != null) _onOpenQuickRate(_selectedDate);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _gridCache != null) { _gridCache.Dispose(); _gridCache = null; }
            base.Dispose(disposing);
        }
    }

    sealed class StatsForm : Form
    {
        private readonly float _s;
        private readonly ActivityStore _store;
        private int _year;
        private bool _updatingYears;
        private string _statsCacheKey = "";
        private YearStats _cachedCurStats;
        private YearStats _cachedPrevStats;
        private List<int> _cachedYears;
        private readonly DarkActionButton _btnPrev;
        private readonly ComboBox _cmbYear;
        private readonly DarkActionButton _btnNext;
        private readonly DoubleBufferedPanel _canvas;

        private int S(float px) { return UiTheme.ScalePx(px, _s); }

        public StatsForm(ActivityStore store, int initialYear)
        {
            _s = UiTheme.GetSystemDpiScale();
            _store = store;
            _year = initialYear;

            AutoScaleMode = AutoScaleMode.None;
            Text = "Year Grid — Stats & Year in Review";
            Icon = UiTheme.GetSharedAppIcon();
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(S(820), S(560));
            ClientSize = new Size(S(900), S(640));
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = UiTheme.PxFont("Segoe UI", 13f, _s, FontStyle.Regular);
            KeyPreview = true;

            int pad = S(20);
            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(58),
                BackColor = UiTheme.Bg
            };

            var lblTitle = new Label
            {
                Text = "Year in Review",
                Location = new Point(pad, S(14)),
                Size = new Size(S(168), S(30)),
                Font = UiTheme.PxFont("Segoe UI", 19f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _btnPrev = UiTheme.CreateButton("‹", false, false, 15f, _s);
            _btnPrev.Location = new Point(lblTitle.Right + S(12), S(14));
            _btnPrev.Size = new Size(S(32), S(30));
            _btnPrev.Click += (s, e) => SelectYear(_year - 1);

            _cmbYear = UiTheme.CreateDarkComboBox(_s, 13.5f);
            _cmbYear.Location = new Point(_btnPrev.Right + S(6), S(14));
            _cmbYear.Size = new Size(S(88), S(30));
            _cmbYear.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingYears || _cmbYear.SelectedItem == null) return;
                int y;
                if (int.TryParse(_cmbYear.SelectedItem.ToString(), out y)) SelectYear(y);
            };

            _btnNext = UiTheme.CreateButton("›", false, false, 15f, _s);
            _btnNext.Location = new Point(_cmbYear.Right + S(6), S(14));
            _btnNext.Size = new Size(S(32), S(30));
            _btnNext.Click += (s, e) => SelectYear(_year + 1);

            topBar.Controls.Add(lblTitle);
            topBar.Controls.Add(_btnPrev);
            topBar.Controls.Add(_cmbYear);
            topBar.Controls.Add(_btnNext);

            _canvas = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Bg
            };
            _canvas.Paint += OnCanvasPaint;
            _canvas.Resize += (s, e) => _canvas.Invalidate();

            Controls.Add(_canvas);
            Controls.Add(topBar);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) =>
            {
                UiTheme.ApplyDarkTitleBar(this);
                UiTheme.ClampToWorkArea(this);
                PopulateYears();
                _canvas.Invalidate();
            };
        }

        public void SelectYear(int year)
        {
            int curYear = DateTime.Now.Year;
            if (year > curYear) year = curYear;
            if (year < 2000) year = 2000;
            _year = year;
            PopulateYears();
            _canvas.Invalidate();
        }

        public void RefreshData()
        {
            PopulateYears();
            _canvas.Invalidate();
        }

        private void PopulateYears()
        {
            _updatingYears = true;
            int curYear = DateTime.Now.Year;
            List<int> years = _store.GetAvailableYears(curYear);
            if (!years.Contains(_year)) years.Add(_year);
            years.Sort();
            years.Reverse();
            _cmbYear.Items.Clear();
            foreach (int y in years) _cmbYear.Items.Add(y.ToString(CultureInfo.InvariantCulture));
            _cmbYear.SelectedItem = _year.ToString(CultureInfo.InvariantCulture);
            _btnNext.Enabled = _year < curYear;
            _updatingYears = false;
        }

        private static Color ColorForAverage(double avg)
        {
            if (avg >= 3.25) return UiTheme.Green4;
            if (avg >= 2.25) return UiTheme.Green3;
            if (avg >= 1.25) return UiTheme.Green2;
            if (avg >= 0.4) return UiTheme.Green1;
            return UiTheme.MissedBorder;
        }

        private void DrawCard(Graphics g, float x, float y, float w, float h, string title)
        {
            using (var p = UiTheme.RoundedRect(x, y, w, h, 8f * _s))
            using (var bg = new SolidBrush(UiTheme.Surface))
            using (var pen = new Pen(UiTheme.CardBorder, Math.Max(1f, _s)))
            {
                g.FillPath(bg, p);
                g.DrawPath(pen, p);
            }
            if (!string.IsNullOrEmpty(title))
            {
                using (var f = UiTheme.PxFont("Segoe UI", 11f, _s, FontStyle.Bold))
                using (var b = new SolidBrush(UiTheme.TextMuted))
                    g.DrawString(title, f, b, x + 14f * _s, y + 10f * _s);
            }
        }

        private void OnCanvasPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(UiTheme.Bg);

            DateTime today = DateTime.Now.Date;
            string sKey = string.Format(CultureInfo.InvariantCulture, "{0}|{1:yyyy-MM-dd}|v{2}", _year, today, _store.Version);
            if (_cachedCurStats == null || _statsCacheKey != sKey)
            {
                _cachedCurStats = _store.GetYearStats(_year, today, null);
                _cachedPrevStats = _store.GetYearStats(_year - 1, today, _cachedCurStats.AllTimeLongestStreak);
                _cachedYears = _store.GetAvailableYears(today.Year);
                _statsCacheKey = sKey;
            }
            YearStats st = _cachedCurStats;
            YearStats prev = _cachedPrevStats;
            List<int> allYears = _cachedYears;

            float pad = 18f * _s;
            float w = _canvas.ClientSize.Width - pad * 2f;
            float availH = Math.Max(480f * _s, _canvas.ClientSize.Height - 16f * _s);
            float gapY = 11f * _s;
            float y = 4f * _s;

            // Proportional vertical bands so all 4 sections fit completely at 100%, 125%, and 150% DPI
            float bodyH = availH - gapY * 3f - 8f * _s;
            float kpiH = Math.Max(78f * _s, bodyH * 0.145f);
            float yoyH = Math.Max(112f * _s, bodyH * 0.21f);
            float remH = bodyH - kpiH - yoyH;
            float monthH = Math.Max(140f * _s, remH * 0.44f);
            float midH = Math.Max(178f * _s, remH - monthH);

            // 1. KPI Strip (6 cards)
            float kpiGap = 10f * _s;
            float kpiW = (w - kpiGap * 5f) / 6f;
            string bestSub = st.YearLongestStreak > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0:MMM d}–{1:MMM d}", st.YearLongestStart, st.YearLongestEnd)
                : "No streak yet";
            if (st.AllTimeLongestStreak > st.YearLongestStreak)
            {
                bestSub += " (all: " + st.AllTimeLongestStreak + "d)";
            }

            string[] kLabels = { "CURRENT STREAK", "LONGEST STREAK", "YEAR AVERAGE", "WORK DAYS", "REST DAYS", "UNLOGGED PAST" };
            string[] kVals =
            {
                st.CurrentStreak + "d",
                st.YearLongestStreak + "d",
                st.RatedWorkDays > 0 ? st.Average.ToString("F2", CultureInfo.InvariantCulture) : "—",
                st.RatedWorkDays.ToString(CultureInfo.InvariantCulture),
                st.RestDays.ToString(CultureInfo.InvariantCulture),
                st.UnloggedPastDays.ToString(CultureInfo.InvariantCulture)
            };
            string[] kSubs =
            {
                "active streak",
                bestSub,
                "out of 4.00",
                "rated 0–4",
                "streak-safe",
                UiTheme.Plural(st.NotesCount, "note", "notes")
            };
            Color[] kColors = { UiTheme.Accent, UiTheme.Green3, UiTheme.TextPrimary, UiTheme.TextPrimary, UiTheme.Info, st.UnloggedPastDays > 0 ? UiTheme.Warning : UiTheme.TextDim };

            using (var fLbl = UiTheme.PxFont("Segoe UI", 9.8f, _s, FontStyle.Bold))
            using (var fVal = UiTheme.PxFont("Consolas", 23f, _s, FontStyle.Bold))
            using (var fSub = UiTheme.PxFont("Segoe UI", 10.5f, _s, FontStyle.Regular))
            using (var sfClip = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                for (int i = 0; i < 6; i++)
                {
                    float kx = pad + i * (kpiW + kpiGap);
                    DrawCard(g, kx, y, kpiW, kpiH, null);
                    using (var bl = new SolidBrush(UiTheme.TextDim))
                        g.DrawString(kLabels[i], fLbl, bl, new RectangleF(kx + 11f * _s, y + 10f * _s, kpiW - 18f * _s, 18f * _s), sfClip);
                    using (var bv = new SolidBrush(kColors[i]))
                        g.DrawString(kVals[i], fVal, bv, kx + 11f * _s, y + 30f * _s);
                    using (var bs = new SolidBrush(UiTheme.TextDim))
                        g.DrawString(kSubs[i], fSub, bs, new RectangleF(kx + 11f * _s, y + kpiH - 22f * _s, kpiW - 18f * _s, 18f * _s), sfClip);
                }
            }
            y += kpiH + gapY;

            // 2. Monthly Average Trend Bars
            DrawCard(g, pad, y, w, monthH, "MONTHLY AVERAGE TREND (" + _year + ")");
            float chartX = pad + 38f * _s;
            float chartY = y + 38f * _s;
            float chartW = w - 58f * _s;
            float chartH = Math.Max(54f * _s, monthH - 78f * _s);

            using (var gridPen = new Pen(UiTheme.CardBorder, Math.Max(1f, _s)))
            using (var fAxis = UiTheme.PxFont("Consolas", 11f, _s, FontStyle.Regular))
            using (var bDim = new SolidBrush(UiTheme.TextDim))
            using (var bMut = new SolidBrush(UiTheme.TextMuted))
            using (var bPri = new SolidBrush(UiTheme.TextPrimary))
            using (var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
            {
                for (int level = 0; level <= 4; level++)
                {
                    float gy = chartY + chartH - (chartH * level / 4f);
                    g.DrawLine(gridPen, chartX, gy, chartX + chartW, gy);
                    g.DrawString(level.ToString(CultureInfo.InvariantCulture), fAxis, bDim, chartX - 8f * _s, gy, sfRight);
                }

                float slotW = chartW / 12f;
                float barW = Math.Max(12f * _s, Math.Min(36f * _s, slotW * 0.58f));
                string[] months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
                for (int m = 0; m < 12; m++)
                {
                    float cx = chartX + m * slotW + slotW / 2f;
                    int cnt = st.MonthlyWorkCount[m];
                    if (cnt > 0)
                    {
                        double avg = st.MonthlyAvg[m];
                        float bh = Math.Max(4f * _s, (float)(chartH * avg / 4.0));
                        float bx = cx - barW / 2f;
                        float by = chartY + chartH - bh;
                        using (var bp = UiTheme.RoundedRect(bx, by, barW, bh, 3f * _s))
                        using (var bb = new SolidBrush(ColorForAverage(avg)))
                            g.FillPath(bb, bp);
                        g.DrawString(avg.ToString("F1", CultureInfo.InvariantCulture), fAxis, bPri, cx, by - 16f * _s, sfCenter);
                        g.DrawString(cnt + "d", fAxis, bDim, cx, chartY + chartH + 22f * _s, sfCenter);
                    }
                    else
                    {
                        g.DrawString("–", fAxis, bDim, cx, chartY + chartH - 16f * _s, sfCenter);
                    }
                    g.DrawString(months[m], fAxis, bMut, cx, chartY + chartH + 5f * _s, sfCenter);
                }
            }
            y += monthH + gapY;

            // 3. Lower two-column section
            float colGap = 14f * _s;
            float colW = (w - colGap) / 2f;

            // Left: Rating Distribution
            DrawCard(g, pad, y, colW, midH, "RATING DISTRIBUTION");
            int[] distLevels = { ActivityStore.LevelPeak, ActivityStore.LevelDeep, ActivityStore.LevelGood, ActivityStore.LevelLow, ActivityStore.LevelMissed, ActivityStore.LevelRest };
            string[] distNames = { "4 · Peak", "3 · Deep", "2 · Good", "1 · Low", "0 · Missed", "Rest / Off" };
            int totalLogged = st.RatedWorkDays + st.RestDays;
            float dy = y + 34f * _s;
            float rowH = Math.Max(22f * _s, (midH - 44f * _s) / 6f);
            using (var fRow = UiTheme.PxFont("Consolas", 11.8f, _s, FontStyle.Regular))
            using (var bPri = new SolidBrush(UiTheme.TextPrimary))
            using (var bDim = new SolidBrush(UiTheme.TextDim))
            using (var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near })
            {
                for (int i = 0; i < distLevels.Length; i++)
                {
                    int lvl = distLevels[i];
                    int cnt = st.GetLevelCount(lvl);
                    float pct = totalLogged > 0 ? (float)cnt / totalLogged : 0f;

                    using (var sw = UiTheme.RoundedRect(pad + 14f * _s, dy + 3f * _s, 11f * _s, 11f * _s, 2f * _s))
                    using (var sb = new SolidBrush(UiTheme.ColorForLevel(lvl)))
                    using (var sp = new Pen(UiTheme.BorderForLevel(lvl), Math.Max(0.8f, 0.8f * _s)))
                    {
                        g.FillPath(sb, sw);
                        g.DrawPath(sp, sw);
                    }
                    g.DrawString(distNames[i], fRow, bPri, pad + 32f * _s, dy);

                    float bx = pad + 118f * _s;
                    float bw = Math.Max(40f * _s, colW - 216f * _s);
                    using (var trk = UiTheme.RoundedRect(bx, dy + 4f * _s, bw, 10f * _s, 5f * _s))
                    using (var tb = new SolidBrush(UiTheme.Bg))
                        g.FillPath(tb, trk);
                    if (pct > 0f)
                    {
                        float fw = Math.Max(4f * _s, bw * pct);
                        using (var fp = UiTheme.RoundedRect(bx, dy + 4f * _s, fw, 10f * _s, 5f * _s))
                        using (var fb = new SolidBrush(lvl == ActivityStore.LevelMissed ? UiTheme.MissedBorder : UiTheme.ColorForLevel(lvl)))
                            g.FillPath(fb, fp);
                    }

                    string rightTxt = string.Format(CultureInfo.InvariantCulture, "{0,3} ({1:0}%)", cnt, pct * 100f);
                    g.DrawString(rightTxt, fRow, bDim, pad + colW - 14f * _s, dy, sfRight);
                    dy += rowH;
                }
            }

            // Right: Weekday Performance
            float rx = pad + colW + colGap;
            DrawCard(g, rx, y, colW, midH, "WEEKDAY PERFORMANCE (Mon–Sun)");
            int[] dayOrder = { 1, 2, 3, 4, 5, 6, 0 };
            string[] dayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            float wy = y + 34f * _s;
            float wRowH = Math.Max(19f * _s, (midH - 44f * _s) / 7f);
            using (var fRow = UiTheme.PxFont("Consolas", 11.8f, _s, FontStyle.Regular))
            using (var fTag = UiTheme.PxFont("Segoe UI", 9.5f, _s, FontStyle.Bold))
            using (var bPri = new SolidBrush(UiTheme.TextPrimary))
            using (var bAcc = new SolidBrush(UiTheme.Accent))
            using (var bDim = new SolidBrush(UiTheme.TextDim))
            using (var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near })
            {
                for (int i = 0; i < 7; i++)
                {
                    int dow = dayOrder[i];
                    int cnt = st.WeekdayWorkCount[dow];
                    double avg = st.WeekdayAvg[dow];
                    bool isBest = st.StrongestWeekday.HasValue && st.StrongestWeekday.Value == dow;
                    bool isWorst = st.WeakestWeekday.HasValue && st.WeakestWeekday.Value == dow;

                    g.DrawString(dayNames[dow], fRow, isBest ? bAcc : bPri, rx + 14f * _s, wy);

                    float bx = rx + 54f * _s;
                    float bw = Math.Max(40f * _s, colW - 208f * _s);
                    using (var trk = UiTheme.RoundedRect(bx, wy + 4f * _s, bw, 9f * _s, 4.5f * _s))
                    using (var tb = new SolidBrush(UiTheme.Bg))
                        g.FillPath(tb, trk);
                    if (cnt > 0 && avg > 0)
                    {
                        float fw = Math.Max(4f * _s, (float)(bw * avg / 4.0));
                        using (var fp = UiTheme.RoundedRect(bx, wy + 4f * _s, fw, 9f * _s, 4.5f * _s))
                        using (var fb = new SolidBrush(ColorForAverage(avg)))
                            g.FillPath(fb, fp);
                    }

                    string tag = isBest ? "BEST" : (isWorst ? "LOW" : "");
                    if (tag.Length > 0)
                    {
                        using (var bTag = new SolidBrush(isBest ? UiTheme.Accent : UiTheme.Warning))
                            g.DrawString(tag, fTag, bTag, bx + bw + 8f * _s, wy + 2f * _s);
                    }

                    string valTxt = cnt > 0
                        ? string.Format(CultureInfo.InvariantCulture, "{0:F2} ({1}d)", avg, cnt)
                        : "—";
                    g.DrawString(valTxt, fRow, bDim, rx + colW - 14f * _s, wy, sfRight);
                    wy += wRowH;
                }
            }
            y += midH + gapY;

            // 4. Year-over-Year Comparison Card
            DrawCard(g, pad, y, w, yoyH, string.Format(CultureInfo.InvariantCulture, "YEAR-OVER-YEAR COMPARISON ({0} vs {1})", _year, _year - 1));
            bool hasPrev = (prev.RatedWorkDays + prev.RestDays) > 0;
            using (var fLbl = UiTheme.PxFont("Segoe UI", 10.5f, _s, FontStyle.Bold))
            using (var fVal = UiTheme.PxFont("Consolas", 16f, _s, FontStyle.Bold))
            using (var fSub = UiTheme.PxFont("Consolas", 11f, _s, FontStyle.Regular))
            using (var fEmpty = UiTheme.PxFont("Segoe UI", 12.5f, _s, FontStyle.Regular))
            using (var bDim = new SolidBrush(UiTheme.TextDim))
            using (var bPri = new SolidBrush(UiTheme.TextPrimary))
            {
                if (!hasPrev)
                {
                    g.DrawString(
                        "No logged entries found for " + (_year - 1) + " yet. Comparison metrics appear automatically once multiple years exist.",
                        fEmpty, bDim, pad + 14f * _s, y + 42f * _s);
                }
                else
                {
                    int curStrong = st.GetLevelCount(ActivityStore.LevelPeak) + st.GetLevelCount(ActivityStore.LevelDeep);
                    int prevStrong = prev.GetLevelCount(ActivityStore.LevelPeak) + prev.GetLevelCount(ActivityStore.LevelDeep);
                    string[] titles = { "WORK DAYS", "AVERAGE", "LONGEST STREAK", "DEEP / PEAK DAYS", "REST DAYS" };
                    string[] curVals =
                    {
                        st.RatedWorkDays.ToString(CultureInfo.InvariantCulture),
                        st.Average.ToString("F2", CultureInfo.InvariantCulture),
                        st.YearLongestStreak + "d",
                        curStrong.ToString(CultureInfo.InvariantCulture),
                        st.RestDays.ToString(CultureInfo.InvariantCulture)
                    };
                    string[] deltas =
                    {
                        FormatDeltaInt(st.RatedWorkDays - prev.RatedWorkDays, prev.RatedWorkDays.ToString(CultureInfo.InvariantCulture)),
                        FormatDeltaDouble(st.Average - prev.Average, prev.Average.ToString("F2", CultureInfo.InvariantCulture)),
                        FormatDeltaInt(st.YearLongestStreak - prev.YearLongestStreak, prev.YearLongestStreak + "d"),
                        FormatDeltaInt(curStrong - prevStrong, prevStrong.ToString(CultureInfo.InvariantCulture)),
                        FormatDeltaInt(st.RestDays - prev.RestDays, prev.RestDays.ToString(CultureInfo.InvariantCulture))
                    };
                    bool[] goodIfPos = { true, true, true, true, false };
                    double[] rawDelta =
                    {
                        st.RatedWorkDays - prev.RatedWorkDays,
                        st.Average - prev.Average,
                        st.YearLongestStreak - prev.YearLongestStreak,
                        curStrong - prevStrong,
                        st.RestDays - prev.RestDays
                    };

                    float slot = (w - 28f * _s) / 5f;
                    for (int i = 0; i < 5; i++)
                    {
                        float cx = pad + 14f * _s + i * slot;
                        g.DrawString(titles[i], fLbl, bDim, cx, y + 29f * _s);
                        g.DrawString(curVals[i], fVal, bPri, cx, y + 43f * _s);
                        Color dc = UiTheme.TextDim;
                        if (goodIfPos[i] && rawDelta[i] > 0.005) dc = UiTheme.Accent;
                        else if (goodIfPos[i] && rawDelta[i] < -0.005) dc = UiTheme.Warning;
                        using (var bd = new SolidBrush(dc))
                            g.DrawString(deltas[i], fSub, bd, cx, y + 63f * _s);
                    }
                }

                if (allYears.Count > 1)
                {
                    using (var penSep = new Pen(UiTheme.CardBorder, Math.Max(1f, _s)))
                        g.DrawLine(penSep, pad + 14f * _s, y + yoyH - 25f * _s, pad + w - 14f * _s, y + yoyH - 25f * _s);
                    g.DrawString(
                        "Years logged: " + string.Join(", ", allYears.ConvertAll(delegate(int yr) { return yr.ToString(CultureInfo.InvariantCulture); }).ToArray()) +
                        "  ·  All-time best streak: " + st.AllTimeLongestStreak + "d",
                        fSub, bDim, pad + 14f * _s, y + yoyH - 19f * _s);
                }
            }
        }

        private static string FormatDeltaInt(int diff, string prevText)
        {
            string sign = diff > 0 ? "+" : "";
            return string.Format(CultureInfo.InvariantCulture, "vs {0} ({1}{2})", prevText, sign, diff);
        }

        private static string FormatDeltaDouble(double diff, string prevText)
        {
            string sign = diff > 0.005 ? "+" : "";
            return string.Format(CultureInfo.InvariantCulture, "vs {0} ({1}{2:F2})", prevText, sign, diff);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }

    sealed class RemindersForm : Form
    {
        private readonly float _s;
        private readonly ActivityStore _store;
        private readonly Action _onSendTest;
        private readonly CheckBox _chkEnabled;
        private readonly ListBox _lstTimes;
        private readonly DateTimePicker _dtpTime;
        private readonly NumericUpDown _numSnoozeMins;
        private readonly NumericUpDown _numMaxSnoozes;
        private readonly CheckBox _chkToast;

        private int S(float px) { return UiTheme.ScalePx(px, _s); }

        public RemindersForm(ActivityStore store, bool winRtCompiled, string activeHotkeyLabel, Action onSendTest)
        {
            _s = UiTheme.GetSystemDpiScale();
            _store = store;
            _onSendTest = onSendTest;

            AutoScaleMode = AutoScaleMode.None;
            Text = "Reminders & Notifications";
            Icon = UiTheme.GetSharedAppIcon();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = UiTheme.PxFont("Segoe UI", 13f, _s, FontStyle.Regular);
            KeyPreview = true;

            int pad = S(20);
            int innerW = S(440);
            int cw = innerW + pad * 2;
            int y = S(18);

            _chkEnabled = new CheckBox
            {
                Text = "Enable daily unrated reminders",
                Checked = _store.NudgeEnabled,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(26)),
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.PxFont("Segoe UI", 14f, _s, FontStyle.Bold)
            };

            y += S(38);
            var lblTimes = new Label
            {
                Text = "REMINDER TIMES (24-hour HH:mm — supports multiple)",
                Location = new Point(pad, y),
                Size = new Size(innerW, S(20)),
                Font = UiTheme.PxFont("Segoe UI", 10.8f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted
            };

            y += S(24);
            var listWrap = new Panel
            {
                Location = new Point(pad, y),
                Size = new Size(S(200), S(116)),
                BackColor = UiTheme.Surface,
                Padding = new Padding(S(4))
            };
            listWrap.Paint += (s, e) =>
            {
                using (var p = new Pen(UiTheme.Border, Math.Max(1f, _s)))
                    e.Graphics.DrawRectangle(p, 0, 0, listWrap.Width - 1, listWrap.Height - 1);
            };

            _lstTimes = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.PxFont("Consolas", 14f, _s, FontStyle.Regular),
                ItemHeight = S(22)
            };
            foreach (TimeSpan ts in ReminderScheduler.ParseTimes(_store.ReminderTimes))
            {
                _lstTimes.Items.Add(string.Format(CultureInfo.InvariantCulture, "{0:D2}:{1:D2}", ts.Hours, ts.Minutes));
            }
            listWrap.Controls.Add(_lstTimes);

            int rx = pad + S(216);
            int rw = innerW - S(216);
            _dtpTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                Value = DateTime.Today.AddHours(21).AddMinutes(30),
                Location = new Point(rx, y),
                Size = new Size(S(110), S(30)),
                Font = UiTheme.PxFont("Consolas", 14f, _s, FontStyle.Regular)
            };

            var btnAdd = UiTheme.CreateButton("Add Time", false, false, 12.5f, _s);
            btnAdd.Location = new Point(_dtpTime.Right + S(8), y - S(1));
            btnAdd.Size = new Size(rw - S(118), S(32));
            btnAdd.Click += (s, e) => AddSelectedTime();

            var btnRemove = UiTheme.CreateButton("Remove Selected", false, true, 12.5f, _s);
            btnRemove.Location = new Point(rx, y + S(40));
            btnRemove.Size = new Size(rw, S(32));
            btnRemove.Click += (s, e) =>
            {
                if (_lstTimes.SelectedIndex >= 0) _lstTimes.Items.RemoveAt(_lstTimes.SelectedIndex);
            };

            var lblTimesHint = new Label
            {
                Text = "Each time fires once per day if Today is still unrated.",
                Location = new Point(rx, y + S(80)),
                Size = new Size(rw, S(36)),
                Font = UiTheme.PxFont("Segoe UI", 11f, _s, FontStyle.Regular),
                ForeColor = UiTheme.TextDim
            };

            y += S(134);
            var lblSnooze = new Label
            {
                Text = "Snooze duration (minutes):",
                Location = new Point(pad, y + S(2)),
                Size = new Size(S(240), S(24)),
                ForeColor = UiTheme.TextMuted
            };
            _numSnoozeMins = new NumericUpDown
            {
                Minimum = 5,
                Maximum = 240,
                Increment = 5,
                Value = Math.Max(5, Math.Min(240, _store.SnoozeMinutes)),
                Location = new Point(pad + S(256), y),
                Size = new Size(S(90), S(28)),
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.PxFont("Consolas", 13f, _s, FontStyle.Regular)
            };

            y += S(38);
            var lblMax = new Label
            {
                Text = "Max snoozes per day:",
                Location = new Point(pad, y + S(2)),
                Size = new Size(S(240), S(24)),
                ForeColor = UiTheme.TextMuted
            };
            _numMaxSnoozes = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 10,
                Value = Math.Max(0, Math.Min(10, _store.MaxSnoozes)),
                Location = new Point(pad + S(256), y),
                Size = new Size(S(90), S(28)),
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.PxFont("Consolas", 13f, _s, FontStyle.Regular)
            };

            y += S(42);
            _chkToast = new CheckBox
            {
                Text = "Use Windows toast notifications with quick-rate buttons",
                Checked = _store.ToastActionsEnabled,
                Location = new Point(pad, y),
                Size = new Size(innerW, S(26)),
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.PxFont("Segoe UI", 12.5f, _s, FontStyle.Regular)
            };

            y += S(28);
            var lblToastNote = new Label
            {
                Text = winRtCompiled
                    ? "Falls back automatically to tray balloon if blocked by Windows / Focus Assist."
                    : "WinRT toast metadata not present at build time; tray balloon will be used.",
                Location = new Point(pad + S(20), y),
                Size = new Size(innerW - S(20), S(32)),
                Font = UiTheme.PxFont("Segoe UI", 11f, _s, FontStyle.Regular),
                ForeColor = UiTheme.TextDim
            };

            y += S(36);
            var lblHotkey = new Label
            {
                Text = "Quick Rate global shortcut:  " + (string.IsNullOrEmpty(activeHotkeyLabel) ? "Ctrl+Alt+Y" : activeHotkeyLabel),
                Location = new Point(pad, y),
                Size = new Size(innerW, S(22)),
                Font = UiTheme.PxFont("Consolas", 11.5f, _s, FontStyle.Regular),
                ForeColor = UiTheme.Info,
                UseMnemonic = false
            };

            y += S(34);
            var footerLine = new Panel
            {
                Location = new Point(0, y),
                Size = new Size(cw, Math.Max(1, S(1))),
                BackColor = UiTheme.CardBorder
            };

            y += S(14);
            int btnH = S(34);
            var btnTest = UiTheme.CreateButton("Send Test", false, false, 12.5f, _s);
            btnTest.Location = new Point(pad, y);
            btnTest.Size = new Size(S(104), btnH);
            btnTest.Click += (s, e) =>
            {
                SaveSettings();
                if (_onSendTest != null) _onSendTest();
            };

            var btnSave = UiTheme.CreateButton("Save", true, false, 12.5f, _s);
            btnSave.Location = new Point(pad + innerW - S(96), y);
            btnSave.Size = new Size(S(96), btnH);
            btnSave.Click += (s, e) =>
            {
                SaveSettings();
                DialogResult = DialogResult.OK;
                Close();
            };

            var btnCancel = UiTheme.CreateButton("Cancel", false, false, 12.5f, _s);
            btnCancel.Location = new Point(btnSave.Left - S(8) - S(92), y);
            btnCancel.Size = new Size(S(92), btnH);
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            ClientSize = new Size(cw, y + btnH + pad);

            Controls.Add(_chkEnabled);
            Controls.Add(lblTimes);
            Controls.Add(listWrap);
            Controls.Add(_dtpTime);
            Controls.Add(btnAdd);
            Controls.Add(btnRemove);
            Controls.Add(lblTimesHint);
            Controls.Add(lblSnooze);
            Controls.Add(_numSnoozeMins);
            Controls.Add(lblMax);
            Controls.Add(_numMaxSnoozes);
            Controls.Add(_chkToast);
            Controls.Add(lblToastNote);
            Controls.Add(lblHotkey);
            Controls.Add(footerLine);
            Controls.Add(btnTest);
            Controls.Add(btnCancel);
            Controls.Add(btnSave);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) =>
            {
                UiTheme.ApplyDarkTitleBar(this);
                UiTheme.ClampToWorkArea(this);
            };
        }

        private void AddSelectedTime()
        {
            string formatted = _dtpTime.Value.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (!_lstTimes.Items.Contains(formatted))
            {
                _lstTimes.Items.Add(formatted);
                var items = new List<string>();
                foreach (object it in _lstTimes.Items) items.Add(it.ToString());
                items.Sort(StringComparer.Ordinal);
                _lstTimes.Items.Clear();
                foreach (string s in items) _lstTimes.Items.Add(s);
            }
        }

        private void SaveSettings()
        {
            var times = new List<TimeSpan>();
            foreach (object it in _lstTimes.Items)
            {
                TimeSpan ts;
                if (ReminderScheduler.TryParseTime(it.ToString(), out ts)) times.Add(ts);
            }
            if (times.Count == 0) times.Add(new TimeSpan(21, 30, 0));

            _store.NudgeEnabled = _chkEnabled.Checked;
            _store.ReminderTimes = ReminderScheduler.FormatTimes(times);
            _store.SnoozeMinutes = (int)_numSnoozeMins.Value;
            _store.MaxSnoozes = (int)_numMaxSnoozes.Value;
            _store.ToastActionsEnabled = _chkToast.Checked;
            _store.SavePrefs();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }

    sealed class MergeConflictForm : Form
    {
        private readonly float _s;
        private readonly Dictionary<string, MergeChoice> _choices = new Dictionary<string, MergeChoice>(StringComparer.Ordinal);
        private readonly RadioButton _rbMerge;
        private readonly RadioButton _rbReplace;
        private readonly DarkActionButton _btnAllLocal;
        private readonly DarkActionButton _btnAllIncoming;
        private readonly Panel _scrollPanel;
        private readonly List<ConflictRow> _rows = new List<ConflictRow>();

        public bool ReplaceAll { get { return _rbReplace.Checked; } }
        public Dictionary<string, MergeChoice> Choices { get { return _choices; } }

        private int S(float px) { return UiTheme.ScalePx(px, _s); }

        private sealed class ConflictRow
        {
            public string DateKey;
            public ConflictChoiceButton BtnLocal;
            public ConflictChoiceButton BtnIncoming;
        }

        private sealed class ConflictChoiceButton : Button
        {
            public bool IsSelected { get; set; }
            public bool IsLocal { get; set; }
            public float ScaleFactor { get; set; }
            public string HeaderText { get; set; }
            public string DetailText { get; set; }
            private bool _hover;

            public ConflictChoiceButton()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                Graphics g = pevent.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(Parent != null ? Parent.BackColor : UiTheme.Bg);

                Color fill = IsSelected
                    ? (IsLocal ? ColorTranslator.FromHtml("#153520") : ColorTranslator.FromHtml("#172d47"))
                    : (_hover ? UiTheme.SurfaceAlt : UiTheme.Surface);
                Color border = IsSelected
                    ? (IsLocal ? UiTheme.Accent : UiTheme.Info)
                    : UiTheme.Border;
                float bw = IsSelected ? Math.Max(2f, 2f * ScaleFactor) : Math.Max(1f, 1f * ScaleFactor);
                float r = 6f * ScaleFactor;

                using (var path = UiTheme.RoundedRect(bw * 0.5f, bw * 0.5f, Width - bw - 1f, Height - bw - 1f, r))
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(border, bw))
                {
                    g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }

                int pad = UiTheme.ScalePx(10, ScaleFactor);
                int topH = UiTheme.ScalePx(22, ScaleFactor);
                using (var fHead = UiTheme.PxFont("Segoe UI", 12f, ScaleFactor, FontStyle.Bold))
                using (var fDet = UiTheme.PxFont("Segoe UI", 11.2f, ScaleFactor, FontStyle.Regular))
                {
                    TextRenderer.DrawText(g, HeaderText ?? "", fHead,
                        new Rectangle(pad, UiTheme.ScalePx(6, ScaleFactor), Width - pad * 2, topH),
                        IsSelected ? UiTheme.TextPrimary : UiTheme.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(g, DetailText ?? "", fDet,
                        new Rectangle(pad, UiTheme.ScalePx(27, ScaleFactor), Width - pad * 2, Height - UiTheme.ScalePx(31, ScaleFactor)),
                        IsSelected ? UiTheme.TextMuted : UiTheme.TextDim,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                }
            }
        }

        public MergeConflictForm(MergePlan plan, string sourceLabel, bool allowReplace)
        {
            _s = UiTheme.GetSystemDpiScale();
            for (int i = 0; i < plan.Conflicts.Count; i++)
            {
                _choices[plan.Conflicts[i].DateKey] = MergeChoice.KeepLocal;
            }

            AutoScaleMode = AutoScaleMode.None;
            Text = "Sync & Restore — Merge Activity";
            Icon = UiTheme.GetSharedAppIcon();
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(S(700), S(320));
            ClientSize = new Size(S(800), plan.Conflicts.Count > 0 ? S(560) : S(280));
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = UiTheme.PxFont("Segoe UI", 13f, _s, FontStyle.Regular);
            KeyPreview = true;

            int pad = S(20);
            int innerW = ClientSize.Width - pad * 2;

            var lblTitle = new Label
            {
                Text = "Incoming data from " + sourceLabel,
                Location = new Point(pad, S(16)),
                Size = new Size(innerW, S(28)),
                Font = UiTheme.PxFont("Segoe UI", 17.5f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                UseMnemonic = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var lblSummary = new Label
            {
                Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "+{0} new   ·   {1}   ·   {2} identical   ·   {3} local-only kept",
                    plan.OnlyIncoming.Count,
                    UiTheme.Plural(plan.Conflicts.Count, "conflict", "conflicts"),
                    plan.IdenticalCount,
                    plan.OnlyLocal.Count),
                Location = new Point(pad, S(48)),
                Size = new Size(innerW, S(22)),
                Font = UiTheme.PxFont("Consolas", 12.2f, _s, FontStyle.Regular),
                ForeColor = plan.Conflicts.Count > 0 ? UiTheme.Warning : UiTheme.Accent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _rbMerge = new RadioButton
            {
                Text = "Merge by date (recommended — preserves local-only days)",
                Checked = true,
                Location = new Point(pad, S(80)),
                Size = new Size(S(500), S(24)),
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.PxFont("Segoe UI", 12.5f, _s, FontStyle.Regular)
            };
            _rbReplace = new RadioButton
            {
                Text = "Replace entire file with incoming backup",
                Checked = false,
                Visible = allowReplace,
                Location = new Point(pad, S(106)),
                Size = new Size(S(500), S(24)),
                ForeColor = UiTheme.TextMuted,
                Font = UiTheme.PxFont("Segoe UI", 12.5f, _s, FontStyle.Regular)
            };

            int topAfterMode = allowReplace ? S(142) : S(116);

            _btnAllIncoming = UiTheme.CreateButton("All Incoming", false, false, 11.8f, _s);
            _btnAllIncoming.Size = new Size(S(104), S(28));
            _btnAllIncoming.Location = new Point(ClientSize.Width - pad - _btnAllIncoming.Width, topAfterMode - S(3));
            _btnAllIncoming.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAllIncoming.Visible = plan.Conflicts.Count > 0;
            _btnAllIncoming.Click += (s, e) => SetAllChoices(MergeChoice.UseIncoming);

            _btnAllLocal = UiTheme.CreateButton("All Local", false, false, 11.8f, _s);
            _btnAllLocal.Size = new Size(S(92), S(28));
            _btnAllLocal.Location = new Point(_btnAllIncoming.Left - S(8) - _btnAllLocal.Width, topAfterMode - S(3));
            _btnAllLocal.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAllLocal.Visible = plan.Conflicts.Count > 0;
            _btnAllLocal.Click += (s, e) => SetAllChoices(MergeChoice.KeepLocal);

            var lblConflicts = new Label
            {
                Text = plan.Conflicts.Count > 0 ? "CHOOSE WHICH VERSION TO KEEP FOR EACH CONFLICTING DATE:" : "No conflicting dates — all entries merge cleanly.",
                Location = new Point(pad, topAfterMode + S(2)),
                Size = new Size(Math.Max(S(240), _btnAllLocal.Left - pad - S(12)), S(22)),
                Font = UiTheme.PxFont("Segoe UI", 10.8f, _s, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _scrollPanel = new Panel
            {
                Location = new Point(pad, topAfterMode + S(32)),
                Size = new Size(innerW, Math.Max(S(40), ClientSize.Height - topAfterMode - S(106))),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoScroll = true,
                BackColor = UiTheme.Surface,
                Padding = new Padding(S(8)),
                Visible = plan.Conflicts.Count > 0
            };
            _scrollPanel.Paint += (s, e) =>
            {
                using (var p = new Pen(UiTheme.Border, Math.Max(1f, _s)))
                    e.Graphics.DrawRectangle(p, 0, 0, _scrollPanel.Width - 1, _scrollPanel.Height - 1);
            };

            int ry = S(8);
            for (int i = 0; i < plan.Conflicts.Count; i++)
            {
                MergeConflict c = plan.Conflicts[i];
                string dk = c.DateKey;

                var rowCard = new Panel
                {
                    Location = new Point(S(8), ry),
                    Size = new Size(_scrollPanel.ClientSize.Width - S(32), S(68)),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = UiTheme.Bg
                };

                var lblDate = new Label
                {
                    Text = dk,
                    Location = new Point(S(12), 0),
                    Size = new Size(S(102), S(68)),
                    Font = UiTheme.PxFont("Consolas", 13f, _s, FontStyle.Bold),
                    ForeColor = UiTheme.TextPrimary,
                    TextAlign = ContentAlignment.MiddleLeft
                };

                string lNote = FormatNoteSnippet(c.Local.Note);
                string rNote = FormatNoteSnippet(c.Incoming.Note);

                var btnLocal = new ConflictChoiceButton
                {
                    IsLocal = true,
                    ScaleFactor = _s,
                    HeaderText = "LOCAL:  " + ActivityStore.LevelLabel(c.Local.Level),
                    DetailText = lNote
                };
                btnLocal.Click += (s, e) => { _choices[dk] = MergeChoice.KeepLocal; UpdateRowVisuals(); };

                var btnInc = new ConflictChoiceButton
                {
                    IsLocal = false,
                    ScaleFactor = _s,
                    HeaderText = "INCOMING:  " + ActivityStore.LevelLabel(c.Incoming.Level),
                    DetailText = rNote
                };
                btnInc.Click += (s, e) => { _choices[dk] = MergeChoice.UseIncoming; UpdateRowVisuals(); };

                rowCard.Controls.Add(lblDate);
                rowCard.Controls.Add(btnLocal);
                rowCard.Controls.Add(btnInc);
                rowCard.Resize += (s, e) => LayoutConflictCard(rowCard, lblDate, btnLocal, btnInc);
                LayoutConflictCard(rowCard, lblDate, btnLocal, btnInc);

                _scrollPanel.Controls.Add(rowCard);
                _rows.Add(new ConflictRow { DateKey = dk, BtnLocal = btnLocal, BtnIncoming = btnInc });
                ry += S(76);
            }

            var footerLine = new Panel
            {
                Location = new Point(0, ClientSize.Height - S(62)),
                Size = new Size(ClientSize.Width, Math.Max(1, S(1))),
                BackColor = UiTheme.CardBorder,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            int btnH = S(34);
            var btnApply = UiTheme.CreateButton("Apply", true, false, 12.5f, _s);
            btnApply.Size = new Size(S(96), btnH);
            btnApply.Location = new Point(ClientSize.Width - pad - btnApply.Width, ClientSize.Height - S(48));
            btnApply.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnApply.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };

            var btnCancel = UiTheme.CreateButton("Cancel", false, false, 12.5f, _s);
            btnCancel.Size = new Size(S(92), btnH);
            btnCancel.Location = new Point(btnApply.Left - S(8) - btnCancel.Width, ClientSize.Height - S(48));
            btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var lblSafe = new Label
            {
                Text = "A safety copy of your current activity.json will be saved under output\\backups\\ first.",
                Location = new Point(pad, ClientSize.Height - S(46)),
                Size = new Size(btnCancel.Left - pad - S(12), S(28)),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Font = UiTheme.PxFont("Segoe UI", 11.2f, _s, FontStyle.Regular),
                ForeColor = UiTheme.TextDim,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            _rbMerge.CheckedChanged += (s, e) => ToggleMode();
            _rbReplace.CheckedChanged += (s, e) => ToggleMode();

            Controls.Add(lblTitle);
            Controls.Add(lblSummary);
            Controls.Add(_rbMerge);
            Controls.Add(_rbReplace);
            Controls.Add(_btnAllLocal);
            Controls.Add(_btnAllIncoming);
            Controls.Add(lblConflicts);
            Controls.Add(_scrollPanel);
            Controls.Add(footerLine);
            Controls.Add(lblSafe);
            Controls.Add(btnCancel);
            Controls.Add(btnApply);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) =>
            {
                UiTheme.ApplyDarkTitleBar(this);
                UiTheme.ClampToWorkArea(this);
                UpdateRowVisuals();
                ToggleMode();
            };
        }

        private void LayoutConflictCard(Panel card, Label lblDate, Control btnLocal, Control btnInc)
        {
            int left = lblDate.Right + S(6);
            int gap = S(8);
            int half = Math.Max(S(140), (card.ClientSize.Width - left - S(8) - gap) / 2);
            int h = S(54);
            int y = (card.ClientSize.Height - h) / 2;
            btnLocal.SetBounds(left, y, half, h);
            btnInc.SetBounds(left + half + gap, y, half, h);
        }

        private static string FormatNoteSnippet(string note)
        {
            string flat = (note ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (flat.Length == 0) return "(no note)";
            return "\"" + flat + "\"";
        }

        private void SetAllChoices(MergeChoice choice)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _choices[_rows[i].DateKey] = choice;
            }
            UpdateRowVisuals();
        }

        private void ToggleMode()
        {
            bool merge = _rbMerge.Checked;
            _scrollPanel.Enabled = merge;
            _btnAllLocal.Enabled = merge;
            _btnAllIncoming.Enabled = merge;
        }

        private void UpdateRowVisuals()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                ConflictRow r = _rows[i];
                MergeChoice c = _choices[r.DateKey];
                r.BtnLocal.IsSelected = c == MergeChoice.KeepLocal;
                r.BtnIncoming.IsSelected = c == MergeChoice.UseIncoming;
                r.BtnLocal.Invalidate();
                r.BtnIncoming.Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
