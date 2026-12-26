using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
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

    sealed class ActivityStore
    {
        public const int LevelRest = -1;
        public const int LevelMissed = 0;
        public const int LevelLow = 1;
        public const int LevelGood = 2;
        public const int LevelDeep = 3;
        public const int LevelPeak = 4;

        private readonly string _path;
        private readonly string _prefsPath;
        private readonly Dictionary<string, int> _ratings = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _notes = new Dictionary<string, string>(StringComparer.Ordinal);
        private DateTime _lastWriteUtc = DateTime.MinValue;

        public bool NudgeEnabled { get; set; }
        public bool AutoBackupEnabled { get; set; }
        public string BackupFolder { get; set; }
        public string GitBackupDir { get; set; }
        public string LastBackupUtc { get; set; }
        public string LastBackupStatus { get; set; }
        public int Version { get; private set; }
        public int Count { get { return _ratings.Count; } }

        public ActivityStore(string path, string prefsPath)
        {
            _path = path;
            _prefsPath = prefsPath;
            NudgeEnabled = true;
            AutoBackupEnabled = true;
            BackupFolder = "";
            GitBackupDir = "";
            LastBackupUtc = "";
            LastBackupStatus = "Never";
            LoadPrefs();
            Load();
        }

        public string FilePath { get { return _path; } }

        public static string DateKey(DateTime dt)
        {
            return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public static string LevelLabel(int level)
        {
            switch (level)
            {
                case LevelRest: return "Rest / Off";
                case LevelMissed: return "0 · Missed";
                case LevelLow: return "1 · Low";
                case LevelGood: return "2 · Good";
                case LevelDeep: return "3 · Deep";
                case LevelPeak: return "4 · Peak";
                default: return "Unrated";
            }
        }

        public static string LevelShort(int level)
        {
            switch (level)
            {
                case LevelRest: return "Rest";
                case LevelMissed: return "0";
                case LevelLow: return "1";
                case LevelGood: return "2";
                case LevelDeep: return "3";
                case LevelPeak: return "4";
                default: return "—";
            }
        }

        public bool TryGetLevel(DateTime date, out int level)
        {
            return _ratings.TryGetValue(DateKey(date), out level);
        }

        public bool HasToday(DateTime now)
        {
            return _ratings.ContainsKey(DateKey(now));
        }

        public void SetLevel(DateTime date, int? level)
        {
            string key = DateKey(date);
            if (level.HasValue)
            {
                _ratings[key] = Math.Max(LevelRest, Math.Min(LevelPeak, level.Value));
            }
            else
            {
                _ratings.Remove(key);
                _notes.Remove(key);
            }
            Version++;
            Save();
        }

        public void SetNudge(bool enabled)
        {
            NudgeEnabled = enabled;
            SavePrefs();
        }

        public void SavePrefs()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("nudge=" + (NudgeEnabled ? "1" : "0"));
                sb.AppendLine("autoBackup=" + (AutoBackupEnabled ? "1" : "0"));
                sb.AppendLine("backupFolder=" + (BackupFolder ?? ""));
                sb.AppendLine("gitBackupDir=" + (GitBackupDir ?? ""));
                sb.AppendLine("lastBackupUtc=" + (LastBackupUtc ?? ""));
                sb.AppendLine("lastBackupStatus=" + (LastBackupStatus ?? "Never").Replace("\r", " ").Replace("\n", " "));
                string tmp = _prefsPath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(_prefsPath)) File.Delete(_prefsPath);
                File.Move(tmp, _prefsPath);
            }
            catch { }
        }

        public void ReloadNow()
        {
            Load();
        }

        public void EnsureFileExists()
        {
            if (!File.Exists(_path)) Save();
        }

        public static bool ValidateJsonFile(string path, out int entryCount, out string error)
        {
            entryCount = 0;
            error = null;
            try
            {
                if (!File.Exists(path)) { error = "File not found."; return false; }
                string json = File.ReadAllText(path, Encoding.UTF8).Trim();
                if (json.Length == 0 || !json.StartsWith("{") || !json.EndsWith("}"))
                {
                    error = "File is not a valid JSON object.";
                    return false;
                }
                var dates = new HashSet<string>(StringComparer.Ordinal);
                foreach (Match m in Regex.Matches(json, "\"(\\d{4}-\\d{2}-\\d{2})\"\\s*:\\s*\\{[^}]*\"level\"\\s*:\\s*(-?\\d+)[^}]*\\}"))
                    dates.Add(m.Groups[1].Value);
                foreach (Match m in Regex.Matches(json, "\"(\\d{4}-\\d{2}-\\d{2})\"\\s*:\\s*(-?\\d+)"))
                    dates.Add(m.Groups[1].Value);
                entryCount = dates.Count;
                string inner = json.Substring(1, json.Length - 2).Trim();
                if (inner.Length > 0 && entryCount == 0)
                {
                    error = "No valid YYYY-MM-DD rating entries found.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public int ComputeStreak(DateTime today)
        {
            int streak = 0;
            DateTime cursor = today.Date;
            int todayLevel;
            if (!TryGetLevel(cursor, out todayLevel))
            {
                // Keep streak alive in the morning before today is rated
                cursor = cursor.AddDays(-1);
            }
            for (int i = 0; i < 400; i++)
            {
                int lvl;
                if (!TryGetLevel(cursor, out lvl)) break;
                if (lvl == LevelRest)
                {
                    cursor = cursor.AddDays(-1);
                    continue;
                }
                if (lvl >= LevelLow)
                {
                    streak++;
                    cursor = cursor.AddDays(-1);
                    continue;
                }
                break; // LevelMissed
            }
            return streak;
        }

        public double ComputeAverage(int year, out int ratedWorkDays)
        {
            string prefix = year.ToString(CultureInfo.InvariantCulture) + "-";
            int sum = 0;
            ratedWorkDays = 0;
            foreach (var kv in _ratings)
            {
                if (!kv.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (kv.Value >= LevelMissed)
                {
                    sum += kv.Value;
                    ratedWorkDays++;
                }
            }
            return ratedWorkDays > 0 ? (double)sum / ratedWorkDays : 0.0;
        }

        public bool ReloadIfChanged()
        {
            try
            {
                if (!File.Exists(_path)) return false;
                DateTime wt = File.GetLastWriteTimeUtc(_path);
                if (wt > _lastWriteUtc)
                {
                    Load();
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void LoadPrefs()
        {
            try
            {
                if (!File.Exists(_prefsPath)) return;
                foreach (string raw in File.ReadAllLines(_prefsPath, Encoding.UTF8))
                {
                    int idx = raw.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = raw.Substring(0, idx).Trim();
                    string v = raw.Substring(idx + 1).Trim();
                    if (string.Equals(k, "nudge", StringComparison.OrdinalIgnoreCase)) NudgeEnabled = v != "0";
                    else if (string.Equals(k, "autoBackup", StringComparison.OrdinalIgnoreCase)) AutoBackupEnabled = v != "0";
                    else if (string.Equals(k, "backupFolder", StringComparison.OrdinalIgnoreCase)) BackupFolder = v;
                    else if (string.Equals(k, "gitBackupDir", StringComparison.OrdinalIgnoreCase)) GitBackupDir = v;
                    else if (string.Equals(k, "lastBackupUtc", StringComparison.OrdinalIgnoreCase)) LastBackupUtc = v;
                    else if (string.Equals(k, "lastBackupStatus", StringComparison.OrdinalIgnoreCase) && v.Length > 0) LastBackupStatus = v;
                }
            }
            catch { }
        }

        private void Load()
        {
            _ratings.Clear();
            _notes.Clear();
            try
            {
                if (!File.Exists(_path)) { _lastWriteUtc = DateTime.MinValue; return; }
                string json = File.ReadAllText(_path, Encoding.UTF8);
                _lastWriteUtc = File.GetLastWriteTimeUtc(_path);

                // Match "YYYY-MM-DD": 3  OR  "YYYY-MM-DD": { "level": 3, "note": "..." }
                var objMatches = Regex.Matches(json, "\"(\\d{4}-\\d{2}-\\d{2})\"\\s*:\\s*\\{([^}]*)\\}");
                foreach (Match m in objMatches)
                {
                    string date = m.Groups[1].Value;
                    string body = m.Groups[2].Value;
                    var lm = Regex.Match(body, "\"level\"\\s*:\\s*(-?\\d+)");
                    if (lm.Success)
                    {
                        int lvl;
                        if (int.TryParse(lm.Groups[1].Value, out lvl))
                            _ratings[date] = Math.Max(LevelRest, Math.Min(LevelPeak, lvl));
                    }
                    var nm = Regex.Match(body, "\"note\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
                    if (nm.Success)
                        _notes[date] = nm.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
                }

                var intMatches = Regex.Matches(json, "\"(\\d{4}-\\d{2}-\\d{2})\"\\s*:\\s*(-?\\d+)");
                foreach (Match m in intMatches)
                {
                    string date = m.Groups[1].Value;
                    int lvl;
                    if (int.TryParse(m.Groups[2].Value, out lvl) && !_ratings.ContainsKey(date))
                        _ratings[date] = Math.Max(LevelRest, Math.Min(LevelPeak, lvl));
                }
                Version++;
            }
            catch { }
        }

        private void Save()
        {
            try
            {
                var keys = new List<string>(_ratings.Keys);
                keys.Sort(StringComparer.Ordinal);
                var sb = new StringBuilder();
                sb.AppendLine("{");
                for (int i = 0; i < keys.Count; i++)
                {
                    string k = keys[i];
                    int v = _ratings[k];
                    string comma = i < keys.Count - 1 ? "," : "";
                    string note;
                    if (_notes.TryGetValue(k, out note) && !string.IsNullOrEmpty(note))
                    {
                        string esc = note.Replace("\\", "\\\\").Replace("\"", "\\\"");
                        sb.AppendFormat(CultureInfo.InvariantCulture, "  \"{0}\": {{ \"level\": {1}, \"note\": \"{2}\" }}{3}\r\n", k, v, esc, comma);
                    }
                    else
                    {
                        sb.AppendFormat(CultureInfo.InvariantCulture, "  \"{0}\": {1}{2}\r\n", k, v, comma);
                    }
                }
                sb.AppendLine("}");

                string dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string tmp = _path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(_path)) File.Delete(_path);
                File.Move(tmp, _path);
                _lastWriteUtc = File.GetLastWriteTimeUtc(_path);
            }
            catch { }
        }
    }

    static class BackupManager
    {
        public static bool RunGit(string workDir, string args, int timeoutMs, out string output, out string error)
        {
            output = "";
            error = "";
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = args,
                    WorkingDirectory = workDir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                psi.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
                using (var p = System.Diagnostics.Process.Start(psi))
                {
                    var stdout = p.StandardOutput.ReadToEnd();
                    var stderr = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        error = "git " + args + " timed out.";
                        return false;
                    }
                    output = (stdout ?? "").Trim();
                    error = (stderr ?? "").Trim();
                    return p.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static void AtomicCopy(string src, string dst)
        {
            string dir = Path.GetDirectoryName(dst);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string tmp = dst + ".tmp";
            File.Copy(src, tmp, true);
            if (File.Exists(dst)) File.Delete(dst);
            File.Move(tmp, dst);
        }

        public static string SaveSafetyBackup(string activityPath, string appDir)
        {
            if (!File.Exists(activityPath)) return null;
            string dir = Path.Combine(appDir, "output", "backups");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string dst = Path.Combine(dir, "activity-before-restore-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".json");
            File.Copy(activityPath, dst, true);
            return dst;
        }

        public static bool RunBackup(string activityPath, string backupFolder, string gitBackupDir, bool allowGit, out string summary, out string error)
        {
            var done = new List<string>();
            var errs = new List<string>();

            if (!File.Exists(activityPath))
            {
                summary = "";
                error = "No activity.json yet.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(backupFolder))
            {
                try
                {
                    if (!Directory.Exists(backupFolder)) Directory.CreateDirectory(backupFolder);
                    AtomicCopy(activityPath, Path.Combine(backupFolder, "activity.json"));
                    string snapDir = Path.Combine(backupFolder, "year-grid-snapshots");
                    if (!Directory.Exists(snapDir)) Directory.CreateDirectory(snapDir);
                    AtomicCopy(activityPath, Path.Combine(snapDir, "activity-" + DateTime.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture) + ".json"));
                    done.Add("Cloud folder");
                }
                catch (Exception ex)
                {
                    errs.Add("Folder: " + ex.Message);
                }
            }

            if (allowGit && !string.IsNullOrWhiteSpace(gitBackupDir))
            {
                try
                {
                    if (!Directory.Exists(Path.Combine(gitBackupDir, ".git")))
                    {
                        errs.Add("GitHub folder is not a git repo.");
                    }
                    else
                    {
                        string dst = Path.Combine(gitBackupDir, "activity.json");
                        AtomicCopy(activityPath, dst);
                        string o, e;
                        if (!RunGit(gitBackupDir, "add activity.json", 15000, out o, out e))
                        {
                            errs.Add("git add: " + e);
                        }
                        else
                        {
                            RunGit(gitBackupDir, "status --porcelain -- activity.json", 10000, out o, out e);
                            if (string.IsNullOrWhiteSpace(o))
                            {
                                done.Add("GitHub (up to date)");
                            }
                            else
                            {
                                string msg = "Backup activity " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                                if (!RunGit(gitBackupDir, "commit -m \"" + msg + "\"", 15000, out o, out e))
                                {
                                    errs.Add("git commit: " + (string.IsNullOrEmpty(e) ? o : e));
                                }
                                else if (!RunGit(gitBackupDir, "push", 30000, out o, out e))
                                {
                                    errs.Add("git push: " + (string.IsNullOrEmpty(e) ? o : e));
                                }
                                else
                                {
                                    done.Add("GitHub");
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    errs.Add("GitHub: " + ex.Message);
                }
            }

            summary = done.Count > 0 ? string.Join(" + ", done.ToArray()) : "";
            error = errs.Count > 0 ? string.Join("; ", errs.ToArray()) : "";
            return errs.Count == 0 && done.Count > 0;
        }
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
        private readonly Color _cEmptyBorder = ColorTranslator.FromHtml("#2a313c");
        private readonly Color _cGreen1 = ColorTranslator.FromHtml("#0e4429");
        private readonly Color _cGreen2 = ColorTranslator.FromHtml("#006d32");
        private readonly Color _cGreen3 = ColorTranslator.FromHtml("#26a641");
        private readonly Color _cGreen4 = ColorTranslator.FromHtml("#39d353");
        private readonly Color _cRestFill = ColorTranslator.FromHtml("#2b3f54");
        private readonly Color _cRestBorder = ColorTranslator.FromHtml("#3c5873");
        private readonly Color _cMissedFill = ColorTranslator.FromHtml("#11151b");
        private readonly Color _cMissedBorder = ColorTranslator.FromHtml("#1c222b");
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
        private Font _fYearTitle, _fHeaderSub, _fClock, _fClockTz;
        private Font _fAxisLabel, _fLegend, _fProgLabel, _fProgBig, _fProgRight;
        private Font _fSubLabel, _fSubVal;

        // Cached daily base canvas (Format24bppRgb: no alpha overhead)
        private string _cachedKey = "";
        private Bitmap _canvas;
        private Graphics _g;
        private Bitmap _todayPatch;
        private int _todayPatchX, _todayPatchY;
        private int _lastTodayMinute = -1;
        private int _lastActivityVersion = -1;
        private string _lastYearPctStr = "";
        private int _lastYearFillPx = -1;
        private string _lastHourLabel = "";
        private readonly string[] _lastSubRight = { "", "", "" };
        private readonly int[] _lastSubFillPx = { -1, -1, -1 };
        private ActivityStore _activity;

        // Layout metrics for dirty-rect invalidation
        private float _s, _contentX, _cardW, _headerY, _headerH, _cellRadius, _clockRightR;
        private float _progY, _yearPctX, _barY, _barH;
        private float _subsY, _subW, _subGap, _subBarH;
        private RectangleF _todayRect;
        private DateTime _yearStart, _yearEnd, _monthStart, _monthEnd, _dayStart, _dayEnd;
        private int _width, _height;

        public Rectangle DirtyClock { get; private set; }
        public Rectangle DirtyYearPct { get; private set; }
        public Rectangle DirtyYearRem { get; private set; }
        public Rectangle DirtyYearBar { get; private set; }
        public Rectangle[] DirtySubVals { get; private set; }
        public Rectangle[] DirtySubBars { get; private set; }
        public Rectangle DirtyToday { get; private set; }
        public bool YearPctChanged { get; private set; }
        public bool YearBarChanged { get; private set; }
        public bool TodayChanged { get; private set; }
        public bool[] SubValChanged { get; private set; }
        public bool[] SubBarChanged { get; private set; }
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

            DirtySubVals = new Rectangle[3];
            DirtySubBars = new Rectangle[3];
            SubValChanged = new bool[3];
            SubBarChanged = new bool[3];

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
            _fClockTz = new Font(_monoName, 15f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fAxisLabel = new Font(_sansName, 15f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fLegend = new Font(_monoName, 14.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fProgLabel = new Font(_monoName, 15f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fProgBig = new Font(_monoName, 21f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fProgRight = new Font(_monoName, 16f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            _fSubLabel = new Font(_monoName, 14f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            _fSubVal = new Font(_monoName, 14.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);

            _pCardBorder.Width = 1.2f * s;
            _pTrackBorder.Width = 1.0f * s;
            _pEmptyBorder.Width = 1.0f * s;
            _pPassedBorder.Width = 0.8f * s;
            _pTodayBorder.Width = 1.75f * s;
            _fontScale = s;
        }

        private void DisposeFonts()
        {
            Font[] list = { _fYearTitle, _fHeaderSub, _fClock, _fClockTz, _fAxisLabel, _fLegend, _fProgLabel, _fProgBig, _fProgRight, _fSubLabel, _fSubVal };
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
            _lastYearPctStr = "";
            _lastYearFillPx = -1;
            _lastHourLabel = "";
            for (int i = 0; i < 3; i++) { _lastSubRight[i] = ""; _lastSubFillPx[i] = -1; }
        }

        public void SetActivityStore(ActivityStore store)
        {
            _activity = store;
            _cachedKey = "";
            _lastActivityVersion = -1;
        }

        private Color ColorForLevel(int level)
        {
            switch (level)
            {
                case ActivityStore.LevelRest: return _cRestFill;
                case ActivityStore.LevelMissed: return _cMissedFill;
                case ActivityStore.LevelLow: return _cGreen1;
                case ActivityStore.LevelGood: return _cGreen2;
                case ActivityStore.LevelDeep: return _cGreen3;
                case ActivityStore.LevelPeak: return _cGreen4;
                default: return _cEmptyFill;
            }
        }

        public bool Update(DateTime now, int width, int height, bool showSeconds)
        {
            int actVer = _activity != null ? _activity.Version : 0;
            string key = string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd}|{1}x{2}|v{3}", now.Date, width, height, actVer);
            bool rebuilt = false;
            if (_cachedKey != key || _canvas == null || _lastActivityVersion != actVer)
            {
                BuildBaseLayer(now, width, height);
                _cachedKey = key;
                _lastActivityVersion = actVer;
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

            float totalBlockH = _headerH + gapHeaderCard + cardH + gapCardProg + yearProgH + gapProgSubs + subProgH;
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
                        int ratedLevel;
                        if (_activity != null && _activity.TryGetLevel(date, out ratedLevel))
                        {
                            Color fillCol = ColorForLevel(ratedLevel);
                            Color borderCol = ratedLevel == ActivityStore.LevelRest
                                ? _cRestBorder
                                : (ratedLevel == ActivityStore.LevelMissed ? _cMissedBorder : Color.FromArgb(14 + ratedLevel * 3, 255, 255, 255));
                            using (var b = new SolidBrush(fillCol))
                            using (var p = new Pen(borderCol, 0.9f * s))
                            {
                                _g.FillPath(b, cellPath);
                                _g.DrawPath(p, cellPath);
                            }
                        }
                        else
                        {
                            // Unlogged past day: faint dull dark so only logged days light up
                            using (var b = new SolidBrush(ColorTranslator.FromHtml("#12171e")))
                            using (var p = new Pen(ColorTranslator.FromHtml("#1c222b"), 0.8f * s))
                            {
                                _g.FillPath(b, cellPath);
                                _g.DrawPath(p, cellPath);
                            }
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
            bool hasActivity = _activity != null && _activity.Count > 0;
            string summary;
            if (hasActivity)
            {
                int streak = _activity.ComputeStreak(now);
                int ratedWork;
                double avg = _activity.ComputeAverage(year, out ratedWork);
                string leftTxt = daysLeftFull == 0 ? "final day" : (daysLeftFull == 1 ? "1d left" : daysLeftFull + "d left");
                summary = ratedWork > 0
                    ? string.Format(CultureInfo.InvariantCulture, "Day {0} of {1}   ·   Streak: {2}d   ·   Avg: {3:F1}/4   ·   {4}", dayOfYear, daysInYear, streak, avg, leftTxt)
                    : string.Format(CultureInfo.InvariantCulture, "Day {0} of {1}   ·   Streak: {2}d   ·   {3}", dayOfYear, daysInYear, streak, leftTxt);
            }
            else
            {
                summary = daysLeftFull == 1
                    ? "Day " + dayOfYear + " of " + daysInYear + "   ·   1 day remaining after today"
                    : (daysLeftFull == 0
                        ? "Day " + dayOfYear + " of " + daysInYear + "   ·   final day of " + year
                        : "Day " + dayOfYear + " of " + daysInYear + "   ·   " + daysLeftFull + " days remaining after today");
            }
            _g.DrawString(summary, _fLegend, _bMuted, gridX, legendY + 2f * s, _sfLeft);

            float lCell = 13f * s, lGap = 4f * s, lRadius = 2.5f * s;
            float cursorX = gridX + gridW;

            cursorX -= _g.MeasureString("Now", _fLegend).Width;
            _g.DrawString("Now", _fLegend, _bMuted, cursorX, legendY + 2f * s, _sfLeft);
            cursorX -= (8f * s + lCell);

            using (var swToday = RoundedRect(cursorX, legendY + 3f * s, lCell, lCell, lRadius))
            {
                _g.FillPath(_bEmpty, swToday);
                _g.SetClip(swToday);
                _g.FillRectangle(_bGreens[3], cursorX, legendY + 3f * s + lCell * 0.35f, lCell, lCell);
                _g.ResetClip();
                using (var tp = new Pen(_cTodayBorder, 1.4f * s)) _g.DrawPath(tp, swToday);
            }

            cursorX -= 22f * s;
            int[] levels = { ActivityStore.LevelMissed, ActivityStore.LevelLow, ActivityStore.LevelGood, ActivityStore.LevelDeep, ActivityStore.LevelPeak };
            for (int i = levels.Length - 1; i >= 0; i--)
            {
                cursorX -= lCell;
                Color lc = ColorForLevel(levels[i]);
                Color lb = levels[i] == ActivityStore.LevelMissed ? _cMissedBorder : _pPassedBorder.Color;
                using (var sp = RoundedRect(cursorX, legendY + 3f * s, lCell, lCell, lRadius))
                using (var sb = new SolidBrush(lc))
                using (var lp = new Pen(lb, 0.9f * s))
                {
                    _g.FillPath(sb, sp);
                    _g.DrawPath(lp, sp);
                }
                if (i > 0) cursorX -= lGap;
            }
            cursorX -= (_g.MeasureString("0–4", _fLegend).Width + 6f * s);
            _g.DrawString("0–4", _fLegend, _bMuted, cursorX, legendY + 2f * s, _sfLeft);

            cursorX -= (18f * s + lCell);
            using (var spRest = RoundedRect(cursorX, legendY + 3f * s, lCell, lCell, lRadius))
            using (var rb = new SolidBrush(_cRestFill))
            using (var rp = new Pen(_cRestBorder, 0.9f * s))
            {
                _g.FillPath(rb, spRest);
                _g.DrawPath(rp, spRest);
            }
            cursorX -= (_g.MeasureString("Rest", _fLegend).Width + 6f * s);
            _g.DrawString("Rest", _fLegend, _bMuted, cursorX, legendY + 2f * s, _sfLeft);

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

            // Static timezone label (drawn once instead of every second)
            float rightX = _contentX + _cardW;
            float tzW = _g.MeasureString(_tzLabel, _fClockTz).Width;
            _g.DrawString(_tzLabel, _fClockTz, _bDim, rightX, _headerY + 27f * s, _sfRight);
            _clockRightR = rightX - tzW - 8f * s;

            // Precompute tight non-overlapping dirty regions (avoids full-grid WM_PAINT merges)
            float clockW = 290f * s;
            DirtyClock = Rectangle.Ceiling(new RectangleF(_clockRightR - clockW, _headerY + 2f * s, clockW + 6f * s, 50f * s));
            DirtyYearPct = Rectangle.Ceiling(new RectangleF(_yearPctX - 2f * s, _progY - 2f * s, 160f * s, 30f * s));
            DirtyYearRem = Rectangle.Ceiling(new RectangleF(_contentX + _cardW - 260f * s, _progY - 2f * s, 264f * s, 30f * s));
            DirtyYearBar = Rectangle.Ceiling(new RectangleF(_contentX - 4f * s, _barY - 4f * s, _cardW + 8f * s, _barH + 8f * s));
            for (int i = 0; i < 3; i++)
            {
                float sx0 = _contentX + i * (_subW + _subGap);
                float clearX = i == 2 ? sx0 - 2f * s : sx0 + _subW * 0.34f;
                float clearW = i == 2 ? _subW + 4f * s : _subW * 0.66f + 4f * s;
                DirtySubVals[i] = Rectangle.Ceiling(new RectangleF(clearX, _subsY - 2f * s, clearW, 24f * s));
                DirtySubBars[i] = Rectangle.Ceiling(new RectangleF(sx0 - 2f * s, _subsY + 24f * s, _subW + 4f * s, _subBarH + 4f * s));
            }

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

            YearPctChanged = false;
            YearBarChanged = false;
            TodayChanged = false;

            // 1. Live Clock (HH:mm:ss + breathing green dot — IST stays cached on base layer)
            _g.FillRectangle(_bBg, DirtyClock);

            string clockStr = showSeconds
                ? now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)
                : now.ToString("HH:mm", CultureInfo.InvariantCulture);
            float clockW = _g.MeasureString(clockStr, _fClock).Width;
            _g.DrawString(clockStr, _fClock, _bPrimary, _clockRightR + 4f * s, _headerY + 6f * s, _sfRight);

            float dotR = 4.0f * s;
            float dotX = _clockRightR - clockW - 10f * s;
            float dotY = _headerY + 28f * s;
            bool brightBeat = !showSeconds || (now.Second % 2 == 0);
            _g.FillEllipse(brightBeat ? _bGlow1 : _bGlow1Dim, dotX - dotR * 1.9f, dotY - dotR * 1.9f, dotR * 3.8f, dotR * 3.8f);
            _g.FillEllipse(brightBeat ? _bAccent : _bGreens[2], dotX - dotR, dotY - dotR, dotR * 2f, dotR * 2f);

            // 2. Today Cell (redraw only once per minute or on rebuild)
            if (forceAll || now.Minute != _lastTodayMinute)
            {
                _g.DrawImageUnscaled(_todayPatch, _todayPatchX, _todayPatchY);
                float dayT = (float)Math.Min(1.0, Math.Max(0.0, dayPct / 100.0));

                int todayRated = 0;
                bool isTodayRated = _activity != null && _activity.TryGetLevel(now.Date, out todayRated);
                Color glowBase = _cGreen4;
                if (isTodayRated)
                {
                    if (todayRated == ActivityStore.LevelRest) glowBase = Color.FromArgb(0x6b, 0x9b, 0xc7);
                    else if (todayRated == ActivityStore.LevelMissed) glowBase = Color.FromArgb(0x3a, 0x42, 0x4d);
                    else glowBase = ColorForLevel(todayRated);
                }

                using (var halo2 = RoundedRect(_todayRect.X - 5f * s, _todayRect.Y - 5f * s, _todayRect.Width + 10f * s, _todayRect.Height + 10f * s, _cellRadius + 3f * s))
                using (var hb2 = new SolidBrush(Color.FromArgb(isTodayRated && todayRated == ActivityStore.LevelMissed ? 14 : 26, glowBase.R, glowBase.G, glowBase.B)))
                    _g.FillPath(hb2, halo2);
                using (var halo1 = RoundedRect(_todayRect.X - 2.5f * s, _todayRect.Y - 2.5f * s, _todayRect.Width + 5f * s, _todayRect.Height + 5f * s, _cellRadius + 1.5f * s))
                using (var hb1 = new SolidBrush(Color.FromArgb(isTodayRated && todayRated == ActivityStore.LevelMissed ? 22 : 55, glowBase.R, glowBase.G, glowBase.B)))
                    _g.FillPath(hb1, halo1);

                using (var tPath = RoundedRect(_todayRect.X, _todayRect.Y, _todayRect.Width, _todayRect.Height, _cellRadius))
                {
                    if (isTodayRated)
                    {
                        using (var rb = new SolidBrush(ColorForLevel(todayRated)))
                            _g.FillPath(rb, tPath);
                    }
                    else
                    {
                        using (var baseTint = new SolidBrush(BlendColor(_cEmptyFill, _cGreen4, 0.08f + 0.28f * dayT)))
                            _g.FillPath(baseTint, tPath);

                        _g.SetClip(tPath);
                        float fillH = _todayRect.Height * dayT;
                        if (fillH > 0.5f)
                        {
                            using (var progFill = new SolidBrush(BlendColor(_cGreen1, _cGreen4, 0.25f + 0.75f * dayT)))
                                _g.FillRectangle(progFill, _todayRect.X, _todayRect.Y + (_todayRect.Height - fillH), _todayRect.Width, fillH + 1f);
                        }
                        _g.ResetClip();
                    }

                    using (var trackBorder = new Pen(Color.FromArgb(65, 240, 246, 252), 1.3f * s))
                        _g.DrawPath(trackBorder, tPath);
                    using (var progBorder = new Pen(_cTodayBorder, 2.0f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        DrawRoundedRectProgress(_g, progBorder, _todayRect.X, _todayRect.Y, _todayRect.Width, _todayRect.Height, _cellRadius, dayT);
                }
                _lastTodayMinute = now.Minute;
                TodayChanged = true;
            }

            // 3. Year Progress Text + Bar (gradient bar only repaints when pixel width changes)
            string pctFmt = yearPct.ToString("F2", CultureInfo.InvariantCulture) + "%";
            if (forceAll || pctFmt != _lastYearPctStr)
            {
                _g.FillRectangle(_bBg, DirtyYearPct);
                _g.DrawString(pctFmt, _fProgBig, _bAccent, _yearPctX, _progY + 0.5f * s, _sfLeft);
                _lastYearPctStr = pctFmt;
                YearPctChanged = true;
            }

            _g.FillRectangle(_bBg, DirtyYearRem);
            _g.DrawString(FormatRemaining(yearRem, showSeconds), _fProgRight, _bPrimary, _contentX + _cardW, _progY + 4.5f * s, _sfRight);

            float fillW = (float)(_cardW * (yearPct / 100.0));
            int fillPx = (int)Math.Round(fillW);
            if (forceAll || fillPx != _lastYearFillPx)
            {
                _g.FillRectangle(_bBg, DirtyYearBar);
                using (var barPath = RoundedRect(_contentX, _barY, _cardW, _barH, _barH / 2f))
                {
                    _g.FillPath(_bTrack, barPath);
                    if (fillW > 0.2f)
                    {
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
                        _g.ResetClip();

                        float needleX = Math.Min(_contentX + _cardW - 3f * s, Math.Max(_contentX + 1f * s, _contentX + fillW - 1.5f * s));
                        _g.FillRectangle(_bPrimary, needleX, _barY - 2f * s, 2.5f * s, _barH + 4f * s);
                    }
                    _g.DrawPath(_pTrackBorder, barPath);
                }
                _lastYearFillPx = fillPx;
                YearBarChanged = true;
            }

            // 4. Three Sub-bars (Month / Today / Hour — bars only repaint when pixel width changes)
            double[] pcts = { monthPct, dayPct, hourPct };
            TimeSpan[] rems = { monthRem, dayRem, hourRem };
            string hourLabel = "HOUR (" + now.ToString("HH", CultureInfo.InvariantCulture) + "h)";
            bool hourChanged = forceAll || hourLabel != _lastHourLabel;
            if (hourChanged) _lastHourLabel = hourLabel;

            for (int i = 0; i < 3; i++)
            {
                float sx0 = _contentX + i * (_subW + _subGap);
                string subRight = string.Format(CultureInfo.InvariantCulture, "{0:F0}%  ·  {1}", pcts[i], FormatRemaining(rems[i], showSeconds));
                bool valChanged = forceAll || (i == 2 && hourChanged) || subRight != _lastSubRight[i];
                SubValChanged[i] = valChanged;

                if (valChanged)
                {
                    _g.FillRectangle(_bBg, DirtySubVals[i]);
                    if (i == 2)
                    {
                        _g.DrawString(hourLabel, _fSubLabel, _bMuted, sx0, _subsY, _sfLeft);
                    }
                    _g.DrawString(subRight, _fSubVal, _bPrimary, sx0 + _subW, _subsY, _sfRight);
                    _lastSubRight[i] = subRight;
                }

                float sfw = (float)(_subW * (Math.Min(100.0, Math.Max(0.0, pcts[i])) / 100.0));
                int subFillPx = (int)Math.Round(sfw);
                bool barChanged = forceAll || subFillPx != _lastSubFillPx[i];
                SubBarChanged[i] = barChanged;

                if (barChanged)
                {
                    float sby = _subsY + 26f * s;
                    _g.FillRectangle(_bBg, DirtySubBars[i]);
                    using (var sbp = RoundedRect(sx0, sby, _subW, _subBarH, _subBarH / 2f))
                    {
                        _g.FillPath(_bTrack, sbp);
                        if (sfw > 1f)
                        {
                            _g.SetClip(sbp);
                            _g.FillRectangle(_bGreens[2], sx0, sby, sfw, _subBarH);
                            if (sfw > 12f * s) _g.FillRectangle(_bGreens[3], sx0 + sfw - 8f * s, sby, 8f * s, _subBarH);
                            _g.ResetClip();
                        }
                        _g.DrawPath(_pTrackBorder, sbp);
                    }
                    _lastSubFillPx[i] = subFillPx;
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
        private readonly ActivityStore _activity;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _miStatus;
        private readonly ToolStripMenuItem _miToday;
        private readonly ToolStripMenuItem _miYesterday;
        private readonly ToolStripMenuItem _miLast7;
        private readonly ToolStripMenuItem _miNudge;
        private readonly ToolStripMenuItem _miBackup;
        private readonly ToolStripMenuItem _miBackupStatus;
        private readonly ToolStripMenuItem _miAutoBackup;
        private readonly ToolStripMenuItem _miAuto;
        private readonly ToolStripMenuItem _miLive;
        private readonly ToolStripMenuItem _miEco;
        private readonly ToolStripMenuItem _miPause;
        private readonly ToolStripMenuItem _miStartup;
        private readonly System.Windows.Forms.Timer _backupDebounceTimer;
        private readonly uint _wmTaskbarCreated;
        private readonly bool _allowAttach;
        private readonly string _startupLnk;
        private readonly string _appDir;

        private UpdateMode _mode = UpdateMode.Auto;
        private bool _sessionLocked = false;
        private bool _suspended = false;
        private bool _attached = false;
        private bool _backupBusy = false;
        private int _lastMinute = -1;
        private bool? _iconRatedState = null;
        private string _lastNudgeDate = "";
        private Size _screenSize = Size.Empty;
        private Icon _trayIcon;

        public DesktopWidgetForm(bool allowAttach)
        {
            _allowAttach = allowAttach;
            _appDir = Path.GetDirectoryName(Application.ExecutablePath);
            _startupLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "YearGridWidget.lnk");
            _wmTaskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = ColorTranslator.FromHtml("#0d1117");
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true);

            _activity = new ActivityStore(
                Path.Combine(_appDir, "activity.json"),
                Path.Combine(_appDir, "settings.ini"));
            _renderer = new YearGridRenderer();
            _renderer.SetActivityStore(_activity);

            // Tray context menu
            _menu = new ContextMenuStrip();
            _miStatus = new ToolStripMenuItem("Year Grid Widget") { Enabled = false };
            _miToday = new ToolStripMenuItem("Today");
            _miYesterday = new ToolStripMenuItem("Yesterday");
            _miLast7 = new ToolStripMenuItem("Last 7 Days");
            _miNudge = new ToolStripMenuItem("Evening Nudge (21:30)", null, (s, e) =>
            {
                _activity.SetNudge(!_activity.NudgeEnabled);
                UpdateMenuChecks();
            });
            var miEditAct = new ToolStripMenuItem("Edit activity.json", null, (s, e) => OpenActivityFile());

            // Backup & Restore submenu
            _miBackup = new ToolStripMenuItem("Backup && Restore");
            _miBackupStatus = new ToolStripMenuItem("Last backup: " + _activity.LastBackupStatus) { Enabled = false };
            _miAutoBackup = new ToolStripMenuItem("Auto-Backup on Change", null, (s, e) =>
            {
                _activity.AutoBackupEnabled = !_activity.AutoBackupEnabled;
                _activity.SavePrefs();
                UpdateMenuChecks();
            });
            var miBackupNow = new ToolStripMenuItem("Backup Now", null, (s, e) => TriggerBackup(true, true));
            var miSetCloud = new ToolStripMenuItem("Set Cloud Folder (Google Drive / OneDrive)…", null, (s, e) => ChooseBackupFolder());
            var miSetGit = new ToolStripMenuItem("Set Private GitHub Backup Repo…", null, (s, e) => ChooseGitBackupRepo());
            var miClearTargets = new ToolStripMenuItem("Clear Backup Targets", null, (s, e) => ClearBackupTargets());
            var miRestoreCloud = new ToolStripMenuItem("Restore from Cloud Folder…", null, (s, e) => RestoreFromCloudFolder());
            var miRestoreGit = new ToolStripMenuItem("Restore from GitHub Repo…", null, (s, e) => RestoreFromGitRepo());
            var miExport = new ToolStripMenuItem("Export Backup File…", null, (s, e) => ExportBackupFile());
            var miImport = new ToolStripMenuItem("Import / Restore File…", null, (s, e) => ImportBackupFile());

            _miBackup.DropDownItems.Add(_miBackupStatus);
            _miBackup.DropDownItems.Add(_miAutoBackup);
            _miBackup.DropDownItems.Add(miBackupNow);
            _miBackup.DropDownItems.Add(new ToolStripSeparator());
            _miBackup.DropDownItems.Add(miSetCloud);
            _miBackup.DropDownItems.Add(miSetGit);
            _miBackup.DropDownItems.Add(miClearTargets);
            _miBackup.DropDownItems.Add(new ToolStripSeparator());
            _miBackup.DropDownItems.Add(miRestoreCloud);
            _miBackup.DropDownItems.Add(miRestoreGit);
            _miBackup.DropDownItems.Add(new ToolStripSeparator());
            _miBackup.DropDownItems.Add(miExport);
            _miBackup.DropDownItems.Add(miImport);

            _miAuto = new ToolStripMenuItem("Auto (1s / Eco on battery)", null, (s, e) => SetMode(UpdateMode.Auto));
            _miLive = new ToolStripMenuItem("Live (1s)", null, (s, e) => SetMode(UpdateMode.Live1s));
            _miEco = new ToolStripMenuItem("Eco (1m)", null, (s, e) => SetMode(UpdateMode.Eco1m));
            _miPause = new ToolStripMenuItem("Paused", null, (s, e) => SetMode(UpdateMode.Paused));
            var miReattach = new ToolStripMenuItem("Re-attach Behind Icons", null, (s, e) => AttachToDesktop());
            _miStartup = new ToolStripMenuItem("Start with Windows", null, (s, e) => ToggleStartup());
            var miOpen = new ToolStripMenuItem("Open Folder", null, (s, e) => OpenAppFolder());
            var miExit = new ToolStripMenuItem("Exit", null, (s, e) => Close());

            _menu.Items.Add(_miStatus);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_miToday);
            _menu.Items.Add(_miYesterday);
            _menu.Items.Add(_miLast7);
            _menu.Items.Add(_miNudge);
            _menu.Items.Add(miEditAct);
            _menu.Items.Add(_miBackup);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_miAuto);
            _menu.Items.Add(_miLive);
            _menu.Items.Add(_miEco);
            _menu.Items.Add(_miPause);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(miReattach);
            _menu.Items.Add(_miStartup);
            _menu.Items.Add(miOpen);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(miExit);

            _menu.Opening += (s, e) => RebuildActivityMenus();

            _trayIcon = CreateGridTrayIcon(false);
            _tray = new NotifyIcon
            {
                Icon = _trayIcon,
                Text = "Year Grid Widget",
                ContextMenuStrip = _menu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => SetMode(_mode == UpdateMode.Paused ? UpdateMode.Auto : UpdateMode.Paused);
            _tray.BalloonTipClicked += (s, e) =>
            {
                try { _menu.Show(Cursor.Position); } catch { }
            };

            _timer = new System.Windows.Forms.Timer();
            _timer.Tick += OnTimerTick;

            _backupDebounceTimer = new System.Windows.Forms.Timer { Interval = 20000 };
            _backupDebounceTimer.Tick += (s, e) =>
            {
                _backupDebounceTimer.Stop();
                if (_activity.AutoBackupEnabled)
                    TriggerBackup(false, !Native.IsLowBatteryOrSaver());
            };

            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            RebuildActivityMenus();
            UpdateMenuChecks();
            UpdateTrayBadgeAndTooltip();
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
            _screenSize = Native.GetPhysicalPrimarySize();
            if (_allowAttach)
            {
                AttachToDesktop();
            }
            else
            {
                Bounds = new Rectangle(0, 0, _screenSize.Width, _screenSize.Height);
                Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, _screenSize.Width, _screenSize.Height, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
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
            // Fast 1:1 integer pixel blit (no alpha blending or resampling)
            e.Graphics.CompositingMode = CompositingMode.SourceCopy;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.None;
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

        private void FlushRect(Rectangle r)
        {
            Invalidate(r);
            Update();
        }

        private void RenderAndInvalidate(bool full)
        {
            DateTime now = DateTime.Now;
            if (now.Minute != _lastMinute)
            {
                if (_activity.ReloadIfChanged()) full = true;
                MaybeShowEveningNudge(now);
            }

            if (_screenSize.IsEmpty) _screenSize = Native.GetPhysicalPrimarySize();
            bool showSeconds = ShouldUseSeconds();
            bool rebuilt = _renderer.Update(now, _screenSize.Width, _screenSize.Height, showSeconds);

            if (full || rebuilt)
            {
                Invalidate();
                UpdateTrayBadgeAndTooltip();
                if (rebuilt) Native.TrimMemory();
            }
            else
            {
                // Flush each tiny dirty rect separately so Windows doesn't merge them
                // into one giant bounding rectangle spanning the entire 365-cell grid.
                FlushRect(_renderer.DirtyClock);
                if (_renderer.YearPctChanged) FlushRect(_renderer.DirtyYearPct);
                FlushRect(_renderer.DirtyYearRem);
                if (_renderer.YearBarChanged) FlushRect(_renderer.DirtyYearBar);
                for (int i = 0; i < 3; i++)
                {
                    if (_renderer.SubValChanged[i]) FlushRect(_renderer.DirtySubVals[i]);
                    if (_renderer.SubBarChanged[i]) FlushRect(_renderer.DirtySubBars[i]);
                }
                if (_renderer.TodayChanged)
                {
                    FlushRect(_renderer.DirtyToday);
                    UpdateTrayBadgeAndTooltip();
                }
            }
            _lastMinute = now.Minute;
        }

        private void MaybeShowEveningNudge(DateTime now)
        {
            if (!_activity.NudgeEnabled) return;
            string todayKey = ActivityStore.DateKey(now);
            if (_lastNudgeDate == todayKey) return;
            if (_activity.HasToday(now)) return;
            if (now.Hour > 21 || (now.Hour == 21 && now.Minute >= 30))
            {
                _lastNudgeDate = todayKey;
                try
                {
                    _tray.ShowBalloonTip(8000, "Log today's focus", "Right-click the tray icon to rate today (Rest or 0–4).", ToolTipIcon.Info);
                }
                catch { }
            }
        }

        private void PopulateRatingSubmenu(ToolStripMenuItem parent, DateTime date)
        {
            parent.DropDownItems.Clear();
            int current;
            bool hasCurrent = _activity.TryGetLevel(date, out current);
            int[] order = { ActivityStore.LevelPeak, ActivityStore.LevelDeep, ActivityStore.LevelGood, ActivityStore.LevelLow, ActivityStore.LevelMissed, ActivityStore.LevelRest };
            foreach (int lvl in order)
            {
                int capturedLvl = lvl;
                DateTime capturedDate = date;
                string label = lvl == ActivityStore.LevelRest ? "Rest / Off"
                    : (lvl == ActivityStore.LevelMissed ? "0 · Missed"
                    : (lvl == ActivityStore.LevelLow ? "1 · Low (~1–2h)"
                    : (lvl == ActivityStore.LevelGood ? "2 · Good (~3–4h)"
                    : (lvl == ActivityStore.LevelDeep ? "3 · Deep (~5–6h)"
                    : "4 · Peak (7h+)"))));
                var item = new ToolStripMenuItem(label, null, (s, e) => ApplyRating(capturedDate, capturedLvl))
                {
                    Checked = hasCurrent && current == lvl
                };
                parent.DropDownItems.Add(item);
            }
            parent.DropDownItems.Add(new ToolStripSeparator());
            var clearItem = new ToolStripMenuItem("Clear rating", null, (s, e) => ApplyRating(date, null))
            {
                Enabled = hasCurrent
            };
            parent.DropDownItems.Add(clearItem);
        }

        private void RebuildActivityMenus()
        {
            DateTime today = DateTime.Now.Date;
            int tLvl;
            string tTxt = _activity.TryGetLevel(today, out tLvl) ? ActivityStore.LevelShort(tLvl) : "Unrated";
            _miToday.Text = string.Format(CultureInfo.InvariantCulture, "Today ({0:MMM dd})  [{1}]", today, tTxt);
            PopulateRatingSubmenu(_miToday, today);

            DateTime yest = today.AddDays(-1);
            int yLvl;
            string yTxt = _activity.TryGetLevel(yest, out yLvl) ? ActivityStore.LevelShort(yLvl) : "Unrated";
            _miYesterday.Text = string.Format(CultureInfo.InvariantCulture, "Yesterday ({0:MMM dd})  [{1}]", yest, yTxt);
            PopulateRatingSubmenu(_miYesterday, yest);

            _miLast7.DropDownItems.Clear();
            for (int d = 0; d < 7; d++)
            {
                DateTime dt = today.AddDays(-d);
                int lvl;
                string tag = _activity.TryGetLevel(dt, out lvl) ? ActivityStore.LevelLabel(lvl) : "Unrated";
                var dayItem = new ToolStripMenuItem(string.Format(CultureInfo.InvariantCulture, "{0:ddd MMM dd}  —  {1}", dt, tag));
                PopulateRatingSubmenu(dayItem, dt);
                _miLast7.DropDownItems.Add(dayItem);
            }
        }

        private void ApplyRating(DateTime date, int? level)
        {
            _activity.SetLevel(date, level);
            RenderAndInvalidate(true);
            UpdateTrayBadgeAndTooltip();
            if (_activity.AutoBackupEnabled && (!string.IsNullOrWhiteSpace(_activity.BackupFolder) || !string.IsNullOrWhiteSpace(_activity.GitBackupDir)))
            {
                _backupDebounceTimer.Stop();
                _backupDebounceTimer.Start();
            }
        }

        private bool HasBackupTarget()
        {
            return !string.IsNullOrWhiteSpace(_activity.BackupFolder) || !string.IsNullOrWhiteSpace(_activity.GitBackupDir);
        }

        private void TriggerBackup(bool showSuccessToast, bool allowGit)
        {
            if (_backupBusy) return;
            if (!HasBackupTarget())
            {
                if (showSuccessToast)
                    MessageBox.Show("Configure a Cloud Folder (Google Drive / OneDrive) or Private GitHub Backup Repo first.", "Year Grid Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _activity.EnsureFileExists();
            _backupBusy = true;
            _miBackupStatus.Text = "Backing up…";

            string actPath = _activity.FilePath;
            string cloudDir = _activity.BackupFolder;
            string gitDir = _activity.GitBackupDir;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                string summary, err;
                bool ok = BackupManager.RunBackup(actPath, cloudDir, gitDir, allowGit, out summary, out err);
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        _backupBusy = false;
                        string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                        if (ok)
                        {
                            _activity.LastBackupUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                            _activity.LastBackupStatus = stamp + " (" + summary + ")";
                            _activity.SavePrefs();
                            UpdateBackupStatusLabel();
                            if (showSuccessToast)
                                _tray.ShowBalloonTip(5000, "Backup complete", "Saved to " + summary + ".", ToolTipIcon.Info);
                        }
                        else
                        {
                            _activity.LastBackupStatus = "Failed: " + (string.IsNullOrEmpty(err) ? "Unknown error" : err);
                            _activity.SavePrefs();
                            UpdateBackupStatusLabel();
                            _tray.ShowBalloonTip(8000, "Backup failed", string.IsNullOrEmpty(err) ? "Check backup settings." : err, ToolTipIcon.Warning);
                        }
                    }));
                }
                catch { _backupBusy = false; }
            });
        }

        private void UpdateBackupStatusLabel()
        {
            string s = _activity.LastBackupStatus ?? "Never";
            if (s.Length > 52) s = s.Substring(0, 49) + "…";
            _miBackupStatus.Text = "Last backup: " + s;
        }

        private void ChooseBackupFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Choose a synced Cloud folder (e.g., Google Drive or OneDrive) for activity.json backups:";
                if (!string.IsNullOrWhiteSpace(_activity.BackupFolder) && Directory.Exists(_activity.BackupFolder))
                    dlg.SelectedPath = _activity.BackupFolder;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    _activity.BackupFolder = dlg.SelectedPath;
                    _activity.SavePrefs();
                    UpdateMenuChecks();
                    TriggerBackup(true, false);
                }
            }
        }

        private void ChooseGitBackupRepo()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select a local clone of a PRIVATE GitHub repo for activity.json backups (never the public app repo):";
                if (!string.IsNullOrWhiteSpace(_activity.GitBackupDir) && Directory.Exists(_activity.GitBackupDir))
                    dlg.SelectedPath = _activity.GitBackupDir;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    string picked = Path.GetFullPath(dlg.SelectedPath).TrimEnd('\\');
                    string appFull = Path.GetFullPath(_appDir).TrimEnd('\\');
                    if (string.Equals(picked, appFull, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("Please pick a separate PRIVATE GitHub backup repo instead of the app folder (so personal logs aren't pushed to the public repo).", "Choose Separate Repo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!Directory.Exists(Path.Combine(picked, ".git")))
                    {
                        MessageBox.Show("That folder is not a Git repository (no .git folder found). Clone your private backup repo first.", "Not a Git Repository", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    _activity.GitBackupDir = picked;
                    _activity.SavePrefs();
                    UpdateMenuChecks();
                    TriggerBackup(true, true);
                }
            }
        }

        private void ClearBackupTargets()
        {
            if (!HasBackupTarget()) return;
            if (MessageBox.Show("Clear configured Cloud Folder and GitHub backup repo paths?", "Clear Backup Targets", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _activity.BackupFolder = "";
                _activity.GitBackupDir = "";
                _activity.SavePrefs();
                UpdateMenuChecks();
            }
        }

        private void RestoreFromCloudFolder()
        {
            if (string.IsNullOrWhiteSpace(_activity.BackupFolder))
            {
                MessageBox.Show("No Cloud Folder is configured yet.", "Restore from Cloud Folder", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string candidate = Path.Combine(_activity.BackupFolder, "activity.json");
            ConfirmAndRestore(candidate, "Cloud Folder");
        }

        private void RestoreFromGitRepo()
        {
            if (string.IsNullOrWhiteSpace(_activity.GitBackupDir))
            {
                MessageBox.Show("No private GitHub backup repo is configured yet.", "Restore from GitHub", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (_backupBusy) return;
            _backupBusy = true;
            string gitDir = _activity.GitBackupDir;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string o, e;
                bool ok = BackupManager.RunGit(gitDir, "pull --ff-only", 30000, out o, out e);
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        _backupBusy = false;
                        if (!ok)
                        {
                            MessageBox.Show("git pull failed:\n" + (string.IsNullOrEmpty(e) ? o : e), "Restore from GitHub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        ConfirmAndRestore(Path.Combine(gitDir, "activity.json"), "GitHub backup repo");
                    }));
                }
                catch { _backupBusy = false; }
            });
        }

        private void ExportBackupFile()
        {
            _activity.EnsureFileExists();
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "Export Year Grid Backup";
                dlg.Filter = "JSON backup (*.json)|*.json|All files (*.*)|*.*";
                dlg.FileName = "year-grid-activity-" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".json";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        BackupManager.AtomicCopy(_activity.FilePath, dlg.FileName);
                        _tray.ShowBalloonTip(5000, "Backup exported", Path.GetFileName(dlg.FileName), ToolTipIcon.Info);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Export failed:\n" + ex.Message, "Export Backup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void ImportBackupFile()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Restore Year Grid Backup";
                dlg.Filter = "JSON backup (*.json)|*.json|All files (*.*)|*.*";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    ConfirmAndRestore(dlg.FileName, Path.GetFileName(dlg.FileName));
                }
            }
        }

        private void ConfirmAndRestore(string backupPath, string sourceLabel)
        {
            int count;
            string err;
            if (!ActivityStore.ValidateJsonFile(backupPath, out count, out err))
            {
                MessageBox.Show("Cannot restore from " + sourceLabel + ":\n" + err, "Restore Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DateTime wt = File.GetLastWriteTime(backupPath);
            string msg = string.Format(CultureInfo.InvariantCulture,
                "Restore {0} logged day(s) from {1}?\nBackup modified: {2:yyyy-MM-dd HH:mm}\n\nA safety copy of your current activity.json will be saved under output\\backups\\.",
                count, sourceLabel, wt);
            if (MessageBox.Show(msg, "Confirm Restore", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                BackupManager.SaveSafetyBackup(_activity.FilePath, _appDir);
                BackupManager.AtomicCopy(backupPath, _activity.FilePath);
                _activity.ReloadNow();
                RenderAndInvalidate(true);
                UpdateTrayBadgeAndTooltip();
                _tray.ShowBalloonTip(5000, "Restore complete", "Restored " + count + " logged day(s).", ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Restore failed:\n" + ex.Message, "Restore Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateTrayBadgeAndTooltip()
        {
            DateTime today = DateTime.Now.Date;
            int tLvl;
            bool rated = _activity.TryGetLevel(today, out tLvl);
            if (!_iconRatedState.HasValue || _iconRatedState.Value != rated)
            {
                Icon next = CreateGridTrayIcon(!rated);
                Icon prev = _trayIcon;
                _trayIcon = next;
                _tray.Icon = _trayIcon;
                if (prev != null) prev.Dispose();
                _iconRatedState = rated;
            }

            string todayStr = rated ? ActivityStore.LevelLabel(tLvl) : "Unrated";
            string tip = _activity.Count > 0
                ? string.Format(CultureInfo.InvariantCulture, "Year Grid · {0} · Streak {1}d", todayStr, _activity.ComputeStreak(today))
                : "Year Grid · " + todayStr;
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _tray.Text = tip;

            if (_mode != UpdateMode.Paused)
            {
                _miStatus.Text = "Today: " + todayStr + (_attached ? " · Behind Icons" : "");
            }
        }

        private void OpenActivityFile()
        {
            try
            {
                if (!File.Exists(_activity.FilePath))
                {
                    File.WriteAllText(_activity.FilePath, "{\r\n}\r\n", new UTF8Encoding(false));
                }
                System.Diagnostics.Process.Start("notepad.exe", "\"" + _activity.FilePath + "\"");
            }
            catch { }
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
            _miNudge.Checked = _activity.NudgeEnabled;
            _miAutoBackup.Checked = _activity.AutoBackupEnabled;
            _miStartup.Checked = File.Exists(_startupLnk);
            UpdateBackupStatusLabel();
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
            _screenSize = Native.GetPhysicalPrimarySize();
            if (_allowAttach) AttachToDesktop();
            RenderAndInvalidate(true);
        }

        private static Icon CreateGridTrayIcon(bool showUnratedDot)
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
                if (showUnratedDot)
                {
                    // Subtle amber dot in top-right until today is logged
                    using (var ring = new SolidBrush(ColorTranslator.FromHtml("#0d1117")))
                        g.FillEllipse(ring, 9, 0, 7, 7);
                    using (var dot = new SolidBrush(ColorTranslator.FromHtml("#f0b429")))
                        g.FillEllipse(dot, 10, 1, 5, 5);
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
                _backupDebounceTimer.Stop();
                _backupDebounceTimer.Dispose();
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
            string activityPath = null;
            bool allowAttach = true;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--preview" && i + 1 < args.Length) previewPath = args[++i];
                else if (args[i] == "--simulate" && i + 1 < args.Length) simDate = args[++i];
                else if (args[i] == "--activity" && i + 1 < args.Length) activityPath = args[++i];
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
                    if (!string.IsNullOrEmpty(activityPath))
                    {
                        r.SetActivityStore(new ActivityStore(activityPath, activityPath + ".ini"));
                    }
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
