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
        private readonly ActivityStore _store;
        private readonly Action<DateTime, int?, string> _onSave;
        private readonly DateTime _maxDate;
        private DateTime _selectedDate;
        private int? _selectedLevel;
        private bool _updatingDatePicker;

        private readonly DateTimePicker _datePicker;
        private readonly Button _btnPrevDay;
        private readonly Button _btnNextDay;
        private readonly Button[] _levelButtons;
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
        private readonly Button _btnClear;
        private readonly Button _btnSave;
        private readonly Button _btnCancel;

        public QuickRateForm(ActivityStore store, DateTime initialDate, Action<DateTime, int?, string> onSave)
        {
            _store = store;
            _onSave = onSave;
            _maxDate = DateTime.Now.Date;
            _selectedDate = initialDate.Date > _maxDate ? _maxDate : initialDate.Date;

            Text = "Quick Rate & Note";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            ClientSize = new Size(500, 344);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);

            var lblTitle = new Label
            {
                Text = "Log Daily Focus",
                Location = new Point(20, 14),
                Size = new Size(200, 26),
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary
            };

            _btnPrevDay = UiTheme.CreateButton("‹", false, false);
            _btnPrevDay.Location = new Point(248, 13);
            _btnPrevDay.Size = new Size(30, 28);
            _btnPrevDay.Click += (s, e) => SetDate(_selectedDate.AddDays(-1));

            _datePicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "ddd, MMM dd yyyy",
                MaxDate = _maxDate,
                Value = _selectedDate,
                Location = new Point(282, 15),
                Size = new Size(164, 26),
                Font = new Font("Segoe UI", 9.5f)
            };
            _datePicker.ValueChanged += (s, e) =>
            {
                if (_updatingDatePicker) return;
                SetDate(_datePicker.Value.Date);
            };

            _btnNextDay = UiTheme.CreateButton("›", false, false);
            _btnNextDay.Location = new Point(450, 13);
            _btnNextDay.Size = new Size(30, 28);
            _btnNextDay.Click += (s, e) => SetDate(_selectedDate.AddDays(1));

            var lblRate = new Label
            {
                Text = "RATING  (keys 0–4, R = Rest)",
                Location = new Point(20, 54),
                Size = new Size(320, 18),
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted
            };

            _levelButtons = new Button[6];
            string[] names = { "4 · Peak\n7h+", "3 · Deep\n5–6h", "2 · Good\n3–4h", "1 · Low\n1–2h", "0 · Missed\nNone", "Rest\nOff day" };
            int bx = 20;
            int bw = 72;
            int bgap = 6;
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                int lvl = _levelValues[i];
                var btn = new Button
                {
                    Text = names[i],
                    Location = new Point(bx + i * (bw + bgap), 76),
                    Size = new Size(bw, 50),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Tag = lvl,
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

            _lblStatus = new Label
            {
                Text = "",
                Location = new Point(20, 132),
                Size = new Size(460, 18),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextDim
            };

            var lblNote = new Label
            {
                Text = "NOTE  (optional — supports multiple lines)",
                Location = new Point(20, 158),
                Size = new Size(350, 18),
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted
            };

            _txtNote = new TextBox
            {
                Location = new Point(20, 180),
                Size = new Size(460, 96),
                Multiline = true,
                AcceptsReturn = true,
                AcceptsTab = false,
                ScrollBars = ScrollBars.Vertical,
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9.5f),
                TabIndex = 10
            };

            var lblHint = new Label
            {
                Text = "Ctrl+Enter to save  ·  Esc to close",
                Location = new Point(20, 280),
                Size = new Size(250, 16),
                Font = new Font("Segoe UI", 8f),
                ForeColor = UiTheme.TextDim
            };

            _btnClear = UiTheme.CreateButton("Clear Day", false, true);
            _btnClear.Location = new Point(20, 302);
            _btnClear.Size = new Size(92, 30);
            _btnClear.Click += (s, e) =>
            {
                _onSave(_selectedDate, null, null);
                DialogResult = DialogResult.OK;
                Close();
            };

            _btnCancel = UiTheme.CreateButton("Cancel", false, false);
            _btnCancel.Location = new Point(292, 302);
            _btnCancel.Size = new Size(88, 30);
            _btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            _btnSave = UiTheme.CreateButton("Save", true, false);
            _btnSave.Location = new Point(388, 302);
            _btnSave.Size = new Size(92, 30);
            _btnSave.Click += (s, e) => SaveAndClose();

            Controls.Add(lblTitle);
            Controls.Add(_btnPrevDay);
            Controls.Add(_datePicker);
            Controls.Add(_btnNextDay);
            Controls.Add(lblRate);
            Controls.Add(_lblStatus);
            Controls.Add(lblNote);
            Controls.Add(_txtNote);
            Controls.Add(lblHint);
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
        }

        private void PositionNearCorner()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x = wa.Right - Width - 20;
            int y = wa.Bottom - Height - 20;
            if (Owner != null && Owner.Visible)
            {
                x = Owner.Left + (Owner.Width - Width) / 2;
                y = Owner.Top + (Owner.Height - Height) / 2;
            }
            x = Math.Max(wa.Left + 8, Math.Min(wa.Right - Width - 8, x));
            y = Math.Max(wa.Top + 8, Math.Min(wa.Bottom - Height - 8, y));
            Location = new Point(x, y);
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
                Button b = _levelButtons[i];
                int lvl = _levelValues[i];
                bool selected = _selectedLevel.HasValue && _selectedLevel.Value == lvl;
                Color baseCol = UiTheme.ColorForLevel(lvl);
                b.BackColor = selected ? baseCol : UiTheme.BlendColor(UiTheme.Surface, baseCol, 0.55f);
                b.ForeColor = selected ? UiTheme.TextOnLevel(lvl) : UiTheme.TextPrimary;
                b.FlatAppearance.BorderSize = selected ? 2 : 1;
                b.FlatAppearance.BorderColor = selected ? UiTheme.TextPrimary : UiTheme.BorderForLevel(lvl);
                b.FlatAppearance.MouseOverBackColor = UiTheme.BlendColor(baseCol, Color.White, 0.14f);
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
                if (e.KeyCode == Keys.D4 || e.KeyCode == Keys.NumPad4) { _selectedLevel = ActivityStore.LevelPeak; UpdateLevelSelectionVisuals(); e.Handled = true; }
                else if (e.KeyCode == Keys.D3 || e.KeyCode == Keys.NumPad3) { _selectedLevel = ActivityStore.LevelDeep; UpdateLevelSelectionVisuals(); e.Handled = true; }
                else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2) { _selectedLevel = ActivityStore.LevelGood; UpdateLevelSelectionVisuals(); e.Handled = true; }
                else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) { _selectedLevel = ActivityStore.LevelLow; UpdateLevelSelectionVisuals(); e.Handled = true; }
                else if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0) { _selectedLevel = ActivityStore.LevelMissed; UpdateLevelSelectionVisuals(); e.Handled = true; }
                else if (e.KeyCode == Keys.R) { _selectedLevel = ActivityStore.LevelRest; UpdateLevelSelectionVisuals(); e.Handled = true; }
            }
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
        private readonly ActivityStore _store;
        private readonly Action<DateTime, int?, string> _onSave;
        private readonly Action<DateTime> _onOpenQuickRate;
        private readonly Action<int> _onOpenStats;

        private int _year;
        private DateTime _selectedDate;
        private DateTime? _hoveredDate;
        private readonly List<DayCell> _cells = new List<DayCell>();

        private readonly Button _btnPrevYear;
        private readonly ComboBox _cmbYear;
        private readonly Button _btnNextYear;
        private readonly Label _lblSummary;
        private readonly Button _btnStats;
        private readonly DoubleBufferedPanel _gridPanel;
        private readonly Label _lblHover;

        private readonly Label _lblSelectedDate;
        private readonly Label _lblSelectedLevel;
        private readonly Button[] _quickBtns;
        private readonly int[] _quickLevels =
        {
            ActivityStore.LevelPeak,
            ActivityStore.LevelDeep,
            ActivityStore.LevelGood,
            ActivityStore.LevelLow,
            ActivityStore.LevelMissed,
            ActivityStore.LevelRest
        };
        private readonly Button _btnClearDay;
        private readonly TextBox _txtNote;
        private readonly Button _btnSaveNote;
        private readonly Button _btnFullEdit;
        private bool _updatingYears;

        private struct DayCell
        {
            public DateTime Date;
            public RectangleF Rect;
            public bool IsFuture;
        }

        public CalendarForm(
            ActivityStore store,
            Action<DateTime, int?, string> onSave,
            Action<DateTime> onOpenQuickRate,
            Action<int> onOpenStats)
        {
            _store = store;
            _onSave = onSave;
            _onOpenQuickRate = onOpenQuickRate;
            _onOpenStats = onOpenStats;
            _year = DateTime.Now.Year;
            _selectedDate = DateTime.Now.Date;

            Text = "Year Grid — Calendar & History";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(880, 470);
            ClientSize = new Size(960, 490);
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            KeyPreview = true;

            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = UiTheme.Bg,
                Padding = new Padding(16, 10, 16, 6)
            };

            _btnPrevYear = UiTheme.CreateButton("‹", false, false);
            _btnPrevYear.Location = new Point(16, 12);
            _btnPrevYear.Size = new Size(30, 28);
            _btnPrevYear.Click += (s, e) => SelectYear(_year - 1);

            _cmbYear = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(52, 13),
                Size = new Size(84, 28),
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold)
            };
            _cmbYear.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingYears || _cmbYear.SelectedItem == null) return;
                int y;
                if (int.TryParse(_cmbYear.SelectedItem.ToString(), out y)) SelectYear(y);
            };

            _btnNextYear = UiTheme.CreateButton("›", false, false);
            _btnNextYear.Location = new Point(142, 12);
            _btnNextYear.Size = new Size(30, 28);
            _btnNextYear.Click += (s, e) => SelectYear(_year + 1);

            _lblSummary = new Label
            {
                Location = new Point(188, 16),
                Size = new Size(560, 22),
                ForeColor = UiTheme.TextMuted,
                Font = new Font("Consolas", 9.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnStats = UiTheme.CreateButton("Stats & Review…", false, false);
            _btnStats.Location = new Point(808, 11);
            _btnStats.Size = new Size(134, 30);
            _btnStats.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnStats.Click += (s, e) => { if (_onOpenStats != null) _onOpenStats(_year); };

            topBar.Controls.Add(_btnPrevYear);
            topBar.Controls.Add(_cmbYear);
            topBar.Controls.Add(_btnNextYear);
            topBar.Controls.Add(_lblSummary);
            topBar.Controls.Add(_btnStats);

            _lblHover = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                Padding = new Padding(18, 2, 18, 0),
                BackColor = UiTheme.Bg,
                ForeColor = UiTheme.TextDim,
                Font = new Font("Consolas", 8.8f),
                UseMnemonic = false,
                Text = "Click any past day or Today to backfill rating & note · Double-click to open Quick Rate popup"
            };

            var inspector = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 166,
                BackColor = UiTheme.Surface,
                Padding = new Padding(16, 12, 16, 12)
            };
            inspector.Paint += (s, e) =>
            {
                using (var p = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawLine(p, 0, 0, inspector.Width, 0);
            };

            _lblSelectedDate = new Label
            {
                Location = new Point(18, 12),
                Size = new Size(220, 22),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary
            };

            _lblSelectedLevel = new Label
            {
                Location = new Point(18, 34),
                Size = new Size(220, 18),
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = UiTheme.TextMuted
            };

            _quickBtns = new Button[6];
            string[] qLabels = { "4 · Peak", "3 · Deep", "2 · Good", "1 · Low", "0 · Missed", "Rest" };
            int qx = 250;
            for (int i = 0; i < 6; i++)
            {
                int lvl = _quickLevels[i];
                var b = new Button
                {
                    Text = qLabels[i],
                    Location = new Point(qx + i * 82, 14),
                    Size = new Size(76, 32),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Tag = lvl
                };
                b.Click += (s, e) =>
                {
                    ActivityEntry existing;
                    string note = _store.TryGetEntry(_selectedDate, out existing) ? existing.Note : "";
                    _onSave(_selectedDate, lvl, note);
                    RefreshData();
                };
                _quickBtns[i] = b;
                inspector.Controls.Add(b);
            }

            _btnClearDay = UiTheme.CreateButton("Clear", false, true);
            _btnClearDay.Location = new Point(748, 14);
            _btnClearDay.Size = new Size(64, 32);
            _btnClearDay.Click += (s, e) =>
            {
                _onSave(_selectedDate, null, null);
                RefreshData();
            };

            _btnFullEdit = UiTheme.CreateButton("Popup…", false, false);
            _btnFullEdit.Location = new Point(820, 14);
            _btnFullEdit.Size = new Size(76, 32);
            _btnFullEdit.Click += (s, e) => { if (_onOpenQuickRate != null) _onOpenQuickRate(_selectedDate); };

            var lblNoteCap = new Label
            {
                Text = "NOTE",
                Location = new Point(18, 62),
                Size = new Size(100, 16),
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = UiTheme.TextDim
            };

            _txtNote = new TextBox
            {
                Location = new Point(18, 80),
                Size = new Size(808, 70),
                Multiline = true,
                AcceptsReturn = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = UiTheme.Bg,
                ForeColor = UiTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnSaveNote = UiTheme.CreateButton("Save Note", true, false);
            _btnSaveNote.Location = new Point(836, 80);
            _btnSaveNote.Size = new Size(104, 34);
            _btnSaveNote.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnSaveNote.Click += (s, e) => SaveSelectedNote();

            inspector.Controls.Add(_lblSelectedDate);
            inspector.Controls.Add(_lblSelectedLevel);
            inspector.Controls.Add(_btnClearDay);
            inspector.Controls.Add(_btnFullEdit);
            inspector.Controls.Add(lblNoteCap);
            inspector.Controls.Add(_txtNote);
            inspector.Controls.Add(_btnSaveNote);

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
                    _hoveredDate = null;
                    _lblHover.Text = "Click any past day or Today to backfill rating & note · Double-click to open Quick Rate popup";
                    _gridPanel.Invalidate();
                }
            };
            _gridPanel.MouseClick += OnGridMouseClick;
            _gridPanel.MouseDoubleClick += OnGridMouseDoubleClick;
            _gridPanel.Resize += (s, e) => _gridPanel.Invalidate();

            Controls.Add(_gridPanel);
            Controls.Add(_lblHover);
            Controls.Add(inspector);
            Controls.Add(topBar);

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
                PopulateYearDropdown();
                RefreshData();
            };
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
                DateTime candidate = _year == curYear ? DateTime.Now.Date : new DateTime(_year, 12, 31);
                _selectedDate = candidate;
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
                "Streak: {0}d  ·  Best: {1}d  ·  Avg: {2:F2}/4  ·  {3} work / {4} rest  ·  {5} notes",
                st.CurrentStreak, st.YearLongestStreak, st.Average, st.RatedWorkDays, st.RestDays, st.NotesCount);
            UpdateInspector();
            _gridPanel.Invalidate();
        }

        private void UpdateInspector()
        {
            _lblSelectedDate.Text = _selectedDate.ToString("ddd, MMM dd, yyyy", CultureInfo.InvariantCulture);
            ActivityEntry entry;
            bool hasEntry = _store.TryGetEntry(_selectedDate, out entry);
            _lblSelectedLevel.Text = hasEntry ? ActivityStore.LevelLabel(entry.Level) : "Unrated";
            _txtNote.Text = hasEntry ? (entry.Note ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n") : "";
            _btnClearDay.Enabled = hasEntry;
            _btnSaveNote.Enabled = hasEntry;

            for (int i = 0; i < _quickBtns.Length; i++)
            {
                int lvl = _quickLevels[i];
                bool selected = hasEntry && entry.Level == lvl;
                Color baseCol = UiTheme.ColorForLevel(lvl);
                _quickBtns[i].BackColor = selected ? baseCol : UiTheme.BlendColor(UiTheme.Bg, baseCol, 0.55f);
                _quickBtns[i].ForeColor = selected ? UiTheme.TextOnLevel(lvl) : UiTheme.TextPrimary;
                _quickBtns[i].FlatAppearance.BorderSize = selected ? 2 : 1;
                _quickBtns[i].FlatAppearance.BorderColor = selected ? UiTheme.TextPrimary : UiTheme.BorderForLevel(lvl);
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
            _lblSelectedLevel.ForeColor = UiTheme.TextMuted;
            string note = _txtNote.Text.Replace("\r\n", "\n").TrimEnd();
            _onSave(_selectedDate, entry.Level, note);
            RefreshData();
        }

        private void OnGridPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(UiTheme.Bg);

            int w = _gridPanel.ClientSize.Width;
            int h = _gridPanel.ClientSize.Height;
            DateTime yearStart = new DateTime(_year, 1, 1);
            DateTime yearEnd = new DateTime(_year + 1, 1, 1);
            int daysInYear = (yearEnd - yearStart).Days;
            int firstDow = (int)yearStart.DayOfWeek;
            int totalCols = (firstDow + (daysInYear - 1)) / 7 + 1;
            DateTime today = DateTime.Now.Date;

            float padX = 24f;
            float dayLabelW = 38f;
            float monthLabelH = 22f;
            float legendH = 26f;
            float cardPadX = 18f;
            float cardPadY = 16f;

            float availW = Math.Max(200f, w - padX * 2f - cardPadX * 2f - dayLabelW);
            float availH = Math.Max(80f, h - 24f - cardPadY * 2f - monthLabelH - legendH);

            float ratioGap = 0.27f;
            float stepW = availW / (totalCols - ratioGap);
            float stepH = availH / (7f - ratioGap);
            float cellStep = Math.Max(6f, Math.Min(22f, Math.Min(stepW, stepH)));
            float cellGap = cellStep * ratioGap / (1f + ratioGap);
            float cellSize = cellStep - cellGap;
            float radius = Math.Max(1.5f, cellSize * 0.18f);

            float gridW = totalCols * cellStep - cellGap;
            float gridH = 7f * cellStep - cellGap;
            float cardW = cardPadX * 2f + dayLabelW + gridW;
            float cardH = cardPadY * 2f + monthLabelH + gridH + legendH;
            float cardX = (w - cardW) / 2f;
            float cardY = Math.Max(8f, (h - cardH) / 2f);

            using (var cardPath = UiTheme.RoundedRect(cardX, cardY, cardW, cardH, 10f))
            using (var cardPen = new Pen(UiTheme.CardBorder, 1.2f))
            {
                g.DrawPath(cardPen, cardPath);
            }

            float gridX = cardX + cardPadX + dayLabelW;
            float gridY = cardY + cardPadY + monthLabelH;

            using (var fAxis = new Font("Segoe UI", 8.5f))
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
                    if (mx > lastRight + 6f)
                    {
                        g.DrawString(mTxt, fAxis, bMuted, mx, cardY + cardPadY);
                        lastRight = mx + g.MeasureString(mTxt, fAxis).Width;
                    }
                }
            }

            _cells.Clear();
            for (int d = 0; d < daysInYear; d++)
            {
                DateTime dt = yearStart.AddDays(d);
                int col = (firstDow + d) / 7;
                int row = (firstDow + d) % 7;
                float cx = gridX + col * cellStep;
                float cy = gridY + row * cellStep;
                bool isFuture = dt > today;

                _cells.Add(new DayCell
                {
                    Date = dt,
                    Rect = new RectangleF(cx, cy, cellSize, cellSize),
                    IsFuture = isFuture
                });

                ActivityEntry entry;
                bool hasEntry = _store.TryGetEntry(dt, out entry);
                Color fill, border;
                if (hasEntry)
                {
                    fill = UiTheme.ColorForLevel(entry.Level);
                    border = UiTheme.BorderForLevel(entry.Level);
                }
                else if (dt < today)
                {
                    fill = UiTheme.UnloggedPastFill;
                    border = UiTheme.UnloggedPastBorder;
                }
                else
                {
                    fill = UiTheme.EmptyFill;
                    border = UiTheme.EmptyBorder;
                }

                using (var p = UiTheme.RoundedRect(cx, cy, cellSize, cellSize, radius))
                using (var b = new SolidBrush(fill))
                using (var pen = new Pen(border, 0.9f))
                {
                    g.FillPath(b, p);
                    g.DrawPath(pen, p);

                    if (dt == _selectedDate)
                    {
                        using (var selPen = new Pen(UiTheme.TextPrimary, 2.0f))
                            g.DrawPath(selPen, p);
                    }
                    else if (_hoveredDate.HasValue && dt == _hoveredDate.Value)
                    {
                        using (var hovPen = new Pen(UiTheme.Info, 1.6f))
                            g.DrawPath(hovPen, p);
                    }
                    else if (dt == today)
                    {
                        using (var tdPen = new Pen(UiTheme.Accent, 1.4f))
                            g.DrawPath(tdPen, p);
                    }
                }

                // Tiny crisp dot in top-right corner when the day has a note
                if (hasEntry && !string.IsNullOrWhiteSpace(entry.Note) && cellSize >= 9f)
                {
                    float dr = Math.Max(2.2f, cellSize * 0.22f);
                    float dx = cx + cellSize - dr - 1.2f;
                    float dy = cy + 1.2f;
                    Color dotCol = entry.Level == ActivityStore.LevelPeak ? ColorTranslator.FromHtml("#0b120e") : UiTheme.TextPrimary;
                    using (var db = new SolidBrush(dotCol))
                        g.FillEllipse(db, dx, dy, dr, dr);
                }
            }

            // Legend row
            float lyRow = gridY + gridH + 10f;
            using (var fLeg = new Font("Consolas", 8f))
            using (var bDim = new SolidBrush(UiTheme.TextDim))
            {
                g.DrawString("● Dot indicates day has a note", fLeg, bDim, gridX, lyRow + 1f);

                float lCell = 11f, lGap = 4f, cursor = gridX + gridW;
                int[] seq = { ActivityStore.LevelPeak, ActivityStore.LevelDeep, ActivityStore.LevelGood, ActivityStore.LevelLow, ActivityStore.LevelMissed, ActivityStore.LevelRest };
                foreach (int lvl in seq)
                {
                    cursor -= lCell;
                    using (var sp = UiTheme.RoundedRect(cursor, lyRow + 2f, lCell, lCell, 2f))
                    using (var sb = new SolidBrush(UiTheme.ColorForLevel(lvl)))
                    using (var pen = new Pen(UiTheme.BorderForLevel(lvl), 0.8f))
                    {
                        g.FillPath(sb, sp);
                        g.DrawPath(pen, sp);
                    }
                    cursor -= lGap;
                }
                string legLbl = "Rest / 0–4 ";
                float lw = g.MeasureString(legLbl, fLeg).Width;
                g.DrawString(legLbl, fLeg, bDim, cursor - lw, lyRow + 1f);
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
                    _gridPanel.Invalidate();
                }
            }
            else
            {
                _gridPanel.Cursor = Cursors.Default;
                if (_hoveredDate.HasValue)
                {
                    _hoveredDate = null;
                    _lblHover.Text = "Click any past day or Today to backfill rating & note · Double-click to open Quick Rate popup";
                    _gridPanel.Invalidate();
                }
            }
        }

        private void OnGridMouseClick(object sender, MouseEventArgs e)
        {
            DayCell hit;
            if (!TryHitCell(e.Location, out hit) || hit.IsFuture) return;
            _selectedDate = hit.Date;
            _lblSelectedLevel.ForeColor = UiTheme.TextMuted;
            UpdateInspector();
            _gridPanel.Invalidate();
        }

        private void OnGridMouseDoubleClick(object sender, MouseEventArgs e)
        {
            DayCell hit;
            if (!TryHitCell(e.Location, out hit) || hit.IsFuture) return;
            _selectedDate = hit.Date;
            if (_onOpenQuickRate != null) _onOpenQuickRate(_selectedDate);
        }
    }

    sealed class StatsForm : Form
    {
        private readonly ActivityStore _store;
        private int _year;
        private bool _updatingYears;
        private readonly Button _btnPrev;
        private readonly ComboBox _cmbYear;
        private readonly Button _btnNext;
        private readonly DoubleBufferedPanel _canvas;

        public StatsForm(ActivityStore store, int initialYear)
        {
            _store = store;
            _year = initialYear;

            Text = "Year Grid — Stats & Year in Review";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 680);
            ClientSize = new Size(840, 728);
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            KeyPreview = true;

            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = UiTheme.Bg
            };

            var lblTitle = new Label
            {
                Text = "Year in Review",
                Location = new Point(20, 13),
                Size = new Size(160, 26),
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary
            };

            _btnPrev = UiTheme.CreateButton("‹", false, false);
            _btnPrev.Location = new Point(190, 12);
            _btnPrev.Size = new Size(30, 28);
            _btnPrev.Click += (s, e) => SelectYear(_year - 1);

            _cmbYear = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(226, 13),
                Size = new Size(84, 28),
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold)
            };
            _cmbYear.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingYears || _cmbYear.SelectedItem == null) return;
                int y;
                if (int.TryParse(_cmbYear.SelectedItem.ToString(), out y)) SelectYear(y);
            };

            _btnNext = UiTheme.CreateButton("›", false, false);
            _btnNext.Location = new Point(316, 12);
            _btnNext.Size = new Size(30, 28);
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
            using (var p = UiTheme.RoundedRect(x, y, w, h, 8f))
            using (var bg = new SolidBrush(UiTheme.Surface))
            using (var pen = new Pen(UiTheme.CardBorder, 1f))
            {
                g.FillPath(bg, p);
                g.DrawPath(pen, p);
            }
            if (!string.IsNullOrEmpty(title))
            {
                using (var f = new Font("Segoe UI", 8f, FontStyle.Bold))
                using (var b = new SolidBrush(UiTheme.TextMuted))
                    g.DrawString(title, f, b, x + 14f, y + 10f);
            }
        }

        private void OnCanvasPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(UiTheme.Bg);

            DateTime today = DateTime.Now.Date;
            YearStats st = _store.GetYearStats(_year, today);
            YearStats prev = _store.GetYearStats(_year - 1, today);
            List<int> allYears = _store.GetAvailableYears(today.Year);

            float pad = 18f;
            float w = _canvas.ClientSize.Width - pad * 2f;
            float y = 6f;

            // 1. KPI Strip (6 cards)
            float kpiGap = 10f;
            float kpiW = (w - kpiGap * 5f) / 6f;
            float kpiH = 82f;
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
                st.NotesCount + " note(s)"
            };
            Color[] kColors = { UiTheme.Accent, UiTheme.Green3, UiTheme.TextPrimary, UiTheme.TextPrimary, UiTheme.Info, st.UnloggedPastDays > 0 ? UiTheme.Warning : UiTheme.TextDim };

            using (var fLbl = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (var fVal = new Font("Consolas", 16f, FontStyle.Bold))
            using (var fSub = new Font("Segoe UI", 7.4f))
            {
                for (int i = 0; i < 6; i++)
                {
                    float kx = pad + i * (kpiW + kpiGap);
                    DrawCard(g, kx, y, kpiW, kpiH, null);
                    using (var bl = new SolidBrush(UiTheme.TextDim))
                        g.DrawString(kLabels[i], fLbl, bl, kx + 10f, y + 10f);
                    using (var bv = new SolidBrush(kColors[i]))
                        g.DrawString(kVals[i], fVal, bv, kx + 10f, y + 28f);
                    using (var bs = new SolidBrush(UiTheme.TextDim))
                        g.DrawString(kSubs[i], fSub, bs, new RectangleF(kx + 10f, y + 58f, kpiW - 16f, 18f));
                }
            }
            y += kpiH + 14f;

            // 2. Monthly Average Trend Bars
            float monthH = 192f;
            DrawCard(g, pad, y, w, monthH, "MONTHLY AVERAGE TREND (" + _year + ")");
            float chartX = pad + 34f;
            float chartY = y + 38f;
            float chartW = w - 52f;
            float chartH = 112f;

            using (var gridPen = new Pen(UiTheme.CardBorder, 1f))
            using (var fAxis = new Font("Consolas", 7.5f))
            using (var bDim = new SolidBrush(UiTheme.TextDim))
            using (var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
            {
                for (int level = 0; level <= 4; level++)
                {
                    float gy = chartY + chartH - (chartH * level / 4f);
                    g.DrawLine(gridPen, chartX, gy, chartX + chartW, gy);
                    g.DrawString(level.ToString(CultureInfo.InvariantCulture), fAxis, bDim, chartX - 6f, gy, sfRight);
                }

                float slotW = chartW / 12f;
                float barW = Math.Max(10f, Math.Min(34f, slotW * 0.6f));
                string[] months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
                for (int m = 0; m < 12; m++)
                {
                    float cx = chartX + m * slotW + slotW / 2f;
                    int cnt = st.MonthlyWorkCount[m];
                    if (cnt > 0)
                    {
                        double avg = st.MonthlyAvg[m];
                        float bh = Math.Max(4f, (float)(chartH * avg / 4.0));
                        float bx = cx - barW / 2f;
                        float by = chartY + chartH - bh;
                        using (var bp = UiTheme.RoundedRect(bx, by, barW, bh, 3f))
                        using (var bb = new SolidBrush(ColorForAverage(avg)))
                            g.FillPath(bb, bp);
                        using (var bPri = new SolidBrush(UiTheme.TextPrimary))
                            g.DrawString(avg.ToString("F1", CultureInfo.InvariantCulture), fAxis, bPri, cx, by - 14f, sfCenter);
                        g.DrawString(cnt + "d", fAxis, bDim, cx, chartY + chartH + 20f, sfCenter);
                    }
                    else
                    {
                        g.DrawString("–", fAxis, bDim, cx, chartY + chartH - 14f, sfCenter);
                    }
                    using (var bMut = new SolidBrush(UiTheme.TextMuted))
                        g.DrawString(months[m], fAxis, bMut, cx, chartY + chartH + 6f, sfCenter);
                }
            }
            y += monthH + 14f;

            // 3. Lower two-column section: Rating Distribution & Weekday Performance
            float midH = 212f;
            float colGap = 14f;
            float colW = (w - colGap) / 2f;

            // Left: Rating Distribution
            DrawCard(g, pad, y, colW, midH, "RATING DISTRIBUTION");
            int[] distLevels = { ActivityStore.LevelPeak, ActivityStore.LevelDeep, ActivityStore.LevelGood, ActivityStore.LevelLow, ActivityStore.LevelMissed, ActivityStore.LevelRest };
            string[] distNames = { "4 · Peak", "3 · Deep", "2 · Good", "1 · Low", "0 · Missed", "Rest / Off" };
            int totalLogged = st.RatedWorkDays + st.RestDays;
            float dy = y + 36f;
            float rowH = 27f;
            using (var fRow = new Font("Consolas", 8.5f))
            using (var bPri = new SolidBrush(UiTheme.TextPrimary))
            using (var bDim = new SolidBrush(UiTheme.TextDim))
            using (var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near })
            {
                for (int i = 0; i < distLevels.Length; i++)
                {
                    int lvl = distLevels[i];
                    int cnt = st.GetLevelCount(lvl);
                    float pct = totalLogged > 0 ? (float)cnt / totalLogged : 0f;

                    using (var sw = UiTheme.RoundedRect(pad + 14f, dy + 3f, 11f, 11f, 2f))
                    using (var sb = new SolidBrush(UiTheme.ColorForLevel(lvl)))
                    using (var sp = new Pen(UiTheme.BorderForLevel(lvl), 0.8f))
                    {
                        g.FillPath(sb, sw);
                        g.DrawPath(sp, sw);
                    }
                    g.DrawString(distNames[i], fRow, bPri, pad + 32f, dy);

                    float bx = pad + 116f;
                    float bw = colW - 208f;
                    using (var trk = UiTheme.RoundedRect(bx, dy + 4f, bw, 10f, 5f))
                    using (var tb = new SolidBrush(UiTheme.Bg))
                        g.FillPath(tb, trk);
                    if (pct > 0f)
                    {
                        float fw = Math.Max(4f, bw * pct);
                        using (var fp = UiTheme.RoundedRect(bx, dy + 4f, fw, 10f, 5f))
                        using (var fb = new SolidBrush(lvl == ActivityStore.LevelMissed ? UiTheme.MissedBorder : UiTheme.ColorForLevel(lvl)))
                            g.FillPath(fb, fp);
                    }

                    string rightTxt = string.Format(CultureInfo.InvariantCulture, "{0,3} ({1:0}%)", cnt, pct * 100f);
                    g.DrawString(rightTxt, fRow, bDim, pad + colW - 14f, dy, sfRight);
                    dy += rowH;
                }
            }

            // Right: Weekday Performance
            float rx = pad + colW + colGap;
            DrawCard(g, rx, y, colW, midH, "WEEKDAY PERFORMANCE (Mon–Sun)");
            int[] dayOrder = { 1, 2, 3, 4, 5, 6, 0 }; // Monday..Sunday
            string[] dayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            float wy = y + 36f;
            float wRowH = 23.5f;
            using (var fRow = new Font("Consolas", 8.5f))
            using (var fTag = new Font("Segoe UI", 7f, FontStyle.Bold))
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

                    g.DrawString(dayNames[dow], fRow, isBest ? bAcc : bPri, rx + 14f, wy);

                    float bx = rx + 54f;
                    float bw = colW - 196f;
                    using (var trk = UiTheme.RoundedRect(bx, wy + 4f, bw, 9f, 4.5f))
                    using (var tb = new SolidBrush(UiTheme.Bg))
                        g.FillPath(tb, trk);
                    if (cnt > 0 && avg > 0)
                    {
                        float fw = Math.Max(4f, (float)(bw * avg / 4.0));
                        using (var fp = UiTheme.RoundedRect(bx, wy + 4f, fw, 9f, 4.5f))
                        using (var fb = new SolidBrush(ColorForAverage(avg)))
                            g.FillPath(fb, fp);
                    }

                    string tag = isBest ? "BEST" : (isWorst ? "LOW" : "");
                    if (tag.Length > 0)
                    {
                        Color tc = isBest ? UiTheme.Accent : UiTheme.Warning;
                        using (var bTag = new SolidBrush(tc))
                            g.DrawString(tag, fTag, bTag, bx + bw + 8f, wy + 2f);
                    }

                    string valTxt = cnt > 0
                        ? string.Format(CultureInfo.InvariantCulture, "{0:F2} ({1}d)", avg, cnt)
                        : "—";
                    g.DrawString(valTxt, fRow, bDim, rx + colW - 14f, wy, sfRight);
                    wy += wRowH;
                }
            }
            y += midH + 14f;

            // 4. Year-over-Year Comparison Card
            float yoyH = Math.Max(118f, _canvas.ClientSize.Height - y - 14f);
            DrawCard(g, pad, y, w, yoyH, string.Format(CultureInfo.InvariantCulture, "YEAR-OVER-YEAR COMPARISON ({0} vs {1})", _year, _year - 1));
            bool hasPrev = (prev.RatedWorkDays + prev.RestDays) > 0;
            using (var fLbl = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (var fVal = new Font("Consolas", 10.5f, FontStyle.Bold))
            using (var fSub = new Font("Consolas", 8f))
            {
                    if (!hasPrev)
                {
                    using (var fEmpty = new Font("Segoe UI", 9f))
                    using (var bDim = new SolidBrush(UiTheme.TextDim))
                    {
                        g.DrawString(
                            "No logged entries found for " + (_year - 1) + " yet. Comparison metrics appear automatically once multiple years exist.",
                            fEmpty, bDim, pad + 14f, y + 36f);
                    }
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

                    float slot = (w - 28f) / 5f;
                    for (int i = 0; i < 5; i++)
                    {
                        float cx = pad + 14f + i * slot;
                        using (var bl = new SolidBrush(UiTheme.TextDim))
                            g.DrawString(titles[i], fLbl, bl, cx, y + 32f);
                        using (var bv = new SolidBrush(UiTheme.TextPrimary))
                            g.DrawString(curVals[i], fVal, bv, cx, y + 48f);
                        Color dc = UiTheme.TextDim;
                        if (goodIfPos[i] && rawDelta[i] > 0.005) dc = UiTheme.Accent;
                        else if (goodIfPos[i] && rawDelta[i] < -0.005) dc = UiTheme.Warning;
                        using (var bd = new SolidBrush(dc))
                            g.DrawString(deltas[i], fSub, bd, cx, y + 70f);
                    }
                }

                if (allYears.Count > 1)
                {
                    using (var penSep = new Pen(UiTheme.CardBorder, 1f))
                        g.DrawLine(penSep, pad + 14f, y + yoyH - 30f, pad + w - 14f, y + yoyH - 30f);
                    using (var fFoot = new Font("Consolas", 8f))
                    using (var bDim = new SolidBrush(UiTheme.TextDim))
                    {
                        g.DrawString(
                            "Years logged: " + string.Join(", ", allYears.ConvertAll(delegate(int yr) { return yr.ToString(CultureInfo.InvariantCulture); }).ToArray()) +
                            "  ·  All-time best streak: " + st.AllTimeLongestStreak + "d",
                            fFoot, bDim, pad + 14f, y + yoyH - 22f);
                    }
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
    }

    sealed class RemindersForm : Form
    {
        private readonly ActivityStore _store;
        private readonly Action _onSendTest;
        private readonly CheckBox _chkEnabled;
        private readonly ListBox _lstTimes;
        private readonly DateTimePicker _dtpTime;
        private readonly NumericUpDown _numSnoozeMins;
        private readonly NumericUpDown _numMaxSnoozes;
        private readonly CheckBox _chkToast;
        private readonly Label _lblToastNote;

        public RemindersForm(ActivityStore store, bool winRtCompiled, Action onSendTest)
        {
            _store = store;
            _onSendTest = onSendTest;

            Text = "Reminders & Notifications";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(440, 386);
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            KeyPreview = true;

            _chkEnabled = new CheckBox
            {
                Text = "Enable daily unrated reminders",
                Checked = _store.NudgeEnabled,
                Location = new Point(20, 18),
                Size = new Size(340, 24),
                ForeColor = UiTheme.TextPrimary,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold)
            };

            var lblTimes = new Label
            {
                Text = "REMINDER TIMES (24-hour HH:mm — supports multiple)",
                Location = new Point(20, 52),
                Size = new Size(390, 18),
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted
            };

            _lstTimes = new ListBox
            {
                Location = new Point(20, 74),
                Size = new Size(190, 108),
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 10.5f)
            };
            foreach (TimeSpan ts in ReminderScheduler.ParseTimes(_store.ReminderTimes))
            {
                _lstTimes.Items.Add(string.Format(CultureInfo.InvariantCulture, "{0:D2}:{1:D2}", ts.Hours, ts.Minutes));
            }

            _dtpTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                Value = DateTime.Today.AddHours(21).AddMinutes(30),
                Location = new Point(226, 74),
                Size = new Size(100, 28),
                Font = new Font("Consolas", 10.5f)
            };

            var btnAdd = UiTheme.CreateButton("Add Time", false, false);
            btnAdd.Location = new Point(332, 73);
            btnAdd.Size = new Size(88, 28);
            btnAdd.Click += (s, e) => AddSelectedTime();

            var btnRemove = UiTheme.CreateButton("Remove Selected", false, true);
            btnRemove.Location = new Point(226, 110);
            btnRemove.Size = new Size(194, 28);
            btnRemove.Click += (s, e) =>
            {
                if (_lstTimes.SelectedIndex >= 0) _lstTimes.Items.RemoveAt(_lstTimes.SelectedIndex);
            };

            var lblTimesHint = new Label
            {
                Text = "Each time fires once per day if Today is still unrated.",
                Location = new Point(226, 146),
                Size = new Size(196, 36),
                Font = new Font("Segoe UI", 8f),
                ForeColor = UiTheme.TextDim
            };

            var lblSnooze = new Label
            {
                Text = "Snooze duration (minutes):",
                Location = new Point(20, 200),
                Size = new Size(200, 22),
                ForeColor = UiTheme.TextMuted
            };
            _numSnoozeMins = new NumericUpDown
            {
                Minimum = 5,
                Maximum = 240,
                Increment = 5,
                Value = Math.Max(5, Math.Min(240, _store.SnoozeMinutes)),
                Location = new Point(250, 198),
                Size = new Size(80, 26),
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary
            };

            var lblMax = new Label
            {
                Text = "Max snoozes per day:",
                Location = new Point(20, 234),
                Size = new Size(200, 22),
                ForeColor = UiTheme.TextMuted
            };
            _numMaxSnoozes = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 10,
                Value = Math.Max(0, Math.Min(10, _store.MaxSnoozes)),
                Location = new Point(250, 232),
                Size = new Size(80, 26),
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary
            };

            _chkToast = new CheckBox
            {
                Text = "Use Windows toast notifications with quick-rate buttons",
                Checked = _store.ToastActionsEnabled,
                Location = new Point(20, 272),
                Size = new Size(400, 24),
                ForeColor = UiTheme.TextPrimary
            };

            _lblToastNote = new Label
            {
                Text = winRtCompiled
                    ? "Falls back automatically to tray balloon if blocked by Windows / Focus Assist."
                    : "WinRT toast metadata not present at build time; tray balloon will be used.",
                Location = new Point(38, 296),
                Size = new Size(382, 32),
                Font = new Font("Segoe UI", 8f),
                ForeColor = UiTheme.TextDim
            };

            var btnTest = UiTheme.CreateButton("Send Test", false, false);
            btnTest.Location = new Point(20, 338);
            btnTest.Size = new Size(100, 32);
            btnTest.Click += (s, e) =>
            {
                SaveSettings();
                if (_onSendTest != null) _onSendTest();
            };

            var btnCancel = UiTheme.CreateButton("Cancel", false, false);
            btnCancel.Location = new Point(232, 338);
            btnCancel.Size = new Size(88, 32);
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSave = UiTheme.CreateButton("Save", true, false);
            btnSave.Location = new Point(328, 338);
            btnSave.Size = new Size(92, 32);
            btnSave.Click += (s, e) =>
            {
                SaveSettings();
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.Add(_chkEnabled);
            Controls.Add(lblTimes);
            Controls.Add(_lstTimes);
            Controls.Add(_dtpTime);
            Controls.Add(btnAdd);
            Controls.Add(btnRemove);
            Controls.Add(lblTimesHint);
            Controls.Add(lblSnooze);
            Controls.Add(_numSnoozeMins);
            Controls.Add(lblMax);
            Controls.Add(_numMaxSnoozes);
            Controls.Add(_chkToast);
            Controls.Add(_lblToastNote);
            Controls.Add(btnTest);
            Controls.Add(btnCancel);
            Controls.Add(btnSave);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) => UiTheme.ApplyDarkTitleBar(this);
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
    }

    sealed class MergeConflictForm : Form
    {
        private readonly MergePlan _plan;
        private readonly Dictionary<string, MergeChoice> _choices = new Dictionary<string, MergeChoice>(StringComparer.Ordinal);
        private readonly RadioButton _rbMerge;
        private readonly RadioButton _rbReplace;
        private readonly Button _btnAllLocal;
        private readonly Button _btnAllIncoming;
        private readonly Panel _scrollPanel;
        private readonly List<ConflictRow> _rows = new List<ConflictRow>();

        public bool ReplaceAll { get { return _rbReplace.Checked; } }
        public Dictionary<string, MergeChoice> Choices { get { return _choices; } }

        private sealed class ConflictRow
        {
            public string DateKey;
            public Button BtnLocal;
            public Button BtnIncoming;
        }

        public MergeConflictForm(MergePlan plan, string sourceLabel, bool allowReplace)
        {
            _plan = plan;
            for (int i = 0; i < plan.Conflicts.Count; i++)
            {
                _choices[plan.Conflicts[i].DateKey] = MergeChoice.KeepLocal;
            }

            Text = "Sync & Restore — Merge Activity";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(680, 380);
            ClientSize = new Size(760, plan.Conflicts.Count > 0 ? 540 : 270);
            BackColor = UiTheme.Bg;
            ForeColor = UiTheme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            KeyPreview = true;

            var lblTitle = new Label
            {
                Text = "Incoming data from " + sourceLabel,
                Location = new Point(20, 14),
                Size = new Size(720, 26),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary
            };

            var lblSummary = new Label
            {
                Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "+{0} new day(s)   ·   {1} conflict(s)   ·   {2} identical   ·   {3} local-only kept",
                    plan.OnlyIncoming.Count, plan.Conflicts.Count, plan.IdenticalCount, plan.OnlyLocal.Count),
                Location = new Point(20, 44),
                Size = new Size(720, 22),
                Font = new Font("Consolas", 9.2f),
                ForeColor = plan.Conflicts.Count > 0 ? UiTheme.Warning : UiTheme.Accent
            };

            _rbMerge = new RadioButton
            {
                Text = "Merge by date (recommended — preserves local-only days)",
                Checked = true,
                Location = new Point(20, 74),
                Size = new Size(420, 24),
                ForeColor = UiTheme.TextPrimary
            };
            _rbReplace = new RadioButton
            {
                Text = "Replace entire file with incoming backup",
                Checked = false,
                Visible = allowReplace,
                Location = new Point(20, 100),
                Size = new Size(420, 24),
                ForeColor = UiTheme.TextMuted
            };

            int topAfterMode = allowReplace ? 132 : 108;

            _btnAllLocal = UiTheme.CreateButton("All Local", false, false);
            _btnAllLocal.Location = new Point(552, topAfterMode - 4);
            _btnAllLocal.Size = new Size(90, 26);
            _btnAllLocal.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAllLocal.Visible = plan.Conflicts.Count > 0;
            _btnAllLocal.Click += (s, e) => SetAllChoices(MergeChoice.KeepLocal);

            _btnAllIncoming = UiTheme.CreateButton("All Incoming", false, false);
            _btnAllIncoming.Location = new Point(648, topAfterMode - 4);
            _btnAllIncoming.Size = new Size(92, 26);
            _btnAllIncoming.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAllIncoming.Visible = plan.Conflicts.Count > 0;
            _btnAllIncoming.Click += (s, e) => SetAllChoices(MergeChoice.UseIncoming);

            var lblConflicts = new Label
            {
                Text = plan.Conflicts.Count > 0 ? "CHOOSE WHICH VERSION TO KEEP FOR EACH CONFLICTING DATE:" : "No conflicting dates — all entries merge cleanly.",
                Location = new Point(20, topAfterMode),
                Size = new Size(520, 20),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted
            };

            _scrollPanel = new Panel
            {
                Location = new Point(20, topAfterMode + 26),
                Size = new Size(ClientSize.Width - 40, Math.Max(40, ClientSize.Height - topAfterMode - 90)),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoScroll = true,
                BackColor = UiTheme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = plan.Conflicts.Count > 0
            };

            int ry = 8;
            for (int i = 0; i < plan.Conflicts.Count; i++)
            {
                MergeConflict c = plan.Conflicts[i];
                string dk = c.DateKey;

                var rowCard = new Panel
                {
                    Location = new Point(8, ry),
                    Size = new Size(_scrollPanel.ClientSize.Width - 34, 62),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = UiTheme.Bg
                };

                var lblDate = new Label
                {
                    Text = dk,
                    Location = new Point(10, 20),
                    Size = new Size(92, 20),
                    Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                    ForeColor = UiTheme.TextPrimary
                };

                var btnLocal = new Button
                {
                    Text = FormatEntryChoice("LOCAL", c.Local),
                    Location = new Point(108, 6),
                    Size = new Size(276, 50),
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Segoe UI", 8.2f),
                    Cursor = Cursors.Hand
                };
                btnLocal.Click += (s, e) => { _choices[dk] = MergeChoice.KeepLocal; UpdateRowVisuals(); };

                var btnInc = new Button
                {
                    Text = FormatEntryChoice("INCOMING", c.Incoming),
                    Location = new Point(392, 6),
                    Size = new Size(276, 50),
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Segoe UI", 8.2f),
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left
                };
                btnInc.Click += (s, e) => { _choices[dk] = MergeChoice.UseIncoming; UpdateRowVisuals(); };

                rowCard.Controls.Add(lblDate);
                rowCard.Controls.Add(btnLocal);
                rowCard.Controls.Add(btnInc);
                rowCard.Resize += (s, e) =>
                {
                    int half = Math.Max(140, (rowCard.ClientSize.Width - 122) / 2);
                    btnLocal.Width = half;
                    btnInc.Left = 108 + half + 8;
                    btnInc.Width = half;
                };
                _scrollPanel.Controls.Add(rowCard);

                _rows.Add(new ConflictRow { DateKey = dk, BtnLocal = btnLocal, BtnIncoming = btnInc });
                ry += 68;
            }

            var lblSafe = new Label
            {
                Text = "A safety copy of your current activity.json will be saved under output\\backups\\ first.",
                Location = new Point(20, ClientSize.Height - 44),
                Size = new Size(490, 20),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = UiTheme.TextDim
            };

            var btnCancel = UiTheme.CreateButton("Cancel", false, false);
            btnCancel.Location = new Point(ClientSize.Width - 210, ClientSize.Height - 48);
            btnCancel.Size = new Size(88, 32);
            btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnApply = UiTheme.CreateButton("Apply", true, false);
            btnApply.Location = new Point(ClientSize.Width - 112, ClientSize.Height - 48);
            btnApply.Size = new Size(92, 32);
            btnApply.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnApply.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };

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
            Controls.Add(lblSafe);
            Controls.Add(btnCancel);
            Controls.Add(btnApply);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) =>
            {
                UiTheme.ApplyDarkTitleBar(this);
                UpdateRowVisuals();
                ToggleMode();
            };
        }

        private static string FormatEntryChoice(string tag, ActivityEntry entry)
        {
            string lvl = ActivityStore.LevelLabel(entry.Level);
            string note = (entry.Note ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (note.Length == 0) return tag + ":  " + lvl + "\n(no note)";
            if (note.Length > 42) note = note.Substring(0, 39) + "…";
            return tag + ":  " + lvl + "\n\"" + note + "\"";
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
                bool loc = c == MergeChoice.KeepLocal;

                r.BtnLocal.BackColor = loc ? ColorTranslator.FromHtml("#153520") : UiTheme.Surface;
                r.BtnLocal.ForeColor = loc ? UiTheme.TextPrimary : UiTheme.TextMuted;
                r.BtnLocal.FlatAppearance.BorderSize = loc ? 2 : 1;
                r.BtnLocal.FlatAppearance.BorderColor = loc ? UiTheme.Accent : UiTheme.Border;

                r.BtnIncoming.BackColor = !loc ? ColorTranslator.FromHtml("#172d47") : UiTheme.Surface;
                r.BtnIncoming.ForeColor = !loc ? UiTheme.TextPrimary : UiTheme.TextMuted;
                r.BtnIncoming.FlatAppearance.BorderSize = !loc ? 2 : 1;
                r.BtnIncoming.FlatAppearance.BorderColor = !loc ? UiTheme.Info : UiTheme.Border;
            }
        }
    }
}
