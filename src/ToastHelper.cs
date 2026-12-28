using System;
using System.Collections.Generic;
using System.Security;
using Microsoft.Win32;
#if WINRT_TOAST
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;
#endif

namespace YearGridWidget
{
    sealed class ToastActionEventArgs : EventArgs
    {
        public string Action { get; set; }
        public int? Level { get; set; }
        public string Note { get; set; }
    }

    sealed class ToastHelper : IDisposable
    {
        public const string AppId = "YearGridWidget";
#if !WINRT_TOAST
#pragma warning disable 0067
#endif
        public event EventHandler<ToastActionEventArgs> ActionActivated;
#if !WINRT_TOAST
#pragma warning restore 0067
#endif

#if WINRT_TOAST
        private ToastNotifier _notifier;
        private readonly List<ToastNotification> _activeToasts = new List<ToastNotification>();
        private readonly object _lock = new object();
        private bool _initAttempted;
        private bool _available;
#endif

        public bool IsCompiledWithWinRt
        {
            get
            {
#if WINRT_TOAST
                return true;
#else
                return false;
#endif
            }
        }

        public static string BuildReminderXml(string title, string body, int snoozeMinutes, bool canSnooze)
        {
            string escTitle = SecurityElement.Escape(title ?? "Log today's focus") ?? "Log today's focus";
            string escBody = SecurityElement.Escape(body ?? "Pick a rating or open the note popup.") ?? "";
            string snoozeLabel = "Snooze " + Math.Max(5, snoozeMinutes) + "m";

            var sb = new System.Text.StringBuilder();
            sb.Append("<toast activationType=\"foreground\" launch=\"action=open\">");
            sb.Append("<visual><binding template=\"ToastGeneric\">");
            sb.Append("<text>").Append(escTitle).Append("</text>");
            sb.Append("<text>").Append(escBody).Append("</text>");
            sb.Append("</binding></visual>");
            sb.Append("<actions>");
            sb.Append("<input id=\"level\" type=\"selection\" defaultInput=\"3\">");
            sb.Append("<selection id=\"4\" content=\"4 · Peak (7h+)\"/>");
            sb.Append("<selection id=\"3\" content=\"3 · Deep (~5-6h)\"/>");
            sb.Append("<selection id=\"2\" content=\"2 · Good (~3-4h)\"/>");
            sb.Append("<selection id=\"1\" content=\"1 · Low (~1-2h)\"/>");
            sb.Append("<selection id=\"0\" content=\"0 · Missed\"/>");
            sb.Append("<selection id=\"-1\" content=\"Rest / Off\"/>");
            sb.Append("</input>");
            sb.Append("<action content=\"Save Rating\" arguments=\"action=save\" hint-inputId=\"level\" activationType=\"foreground\"/>");
            sb.Append("<action content=\"Note…\" arguments=\"action=open\" activationType=\"foreground\"/>");
            if (canSnooze)
            {
                sb.Append("<action content=\"").Append(SecurityElement.Escape(snoozeLabel)).Append("\" arguments=\"action=snooze\" activationType=\"foreground\"/>");
            }
            sb.Append("</actions>");
            sb.Append("</toast>");
            return sb.ToString();
        }

        public static void EnsureAumidRegistered()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AppUserModelId\" + AppId))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "Year Grid Widget", RegistryValueKind.String);
                    }
                }
            }
            catch { }
        }

        public bool ShowReminderToast(string title, string body, int snoozeMinutes, bool canSnooze, out string error)
        {
            error = null;
#if WINRT_TOAST
            try
            {
                if (!_initAttempted)
                {
                    _initAttempted = true;
                    EnsureAumidRegistered();
                    _notifier = ToastNotificationManager.CreateToastNotifier(AppId);
                    _available = _notifier != null;
                }
                if (!_available || _notifier == null)
                {
                    error = "Toast notifier unavailable.";
                    return false;
                }

                string xmlText = BuildReminderXml(title, body, snoozeMinutes, canSnooze);
                var doc = new XmlDocument();
                doc.LoadXml(xmlText);
                var toast = new ToastNotification(doc);
                toast.Tag = "reminder";
                toast.Group = "yeargrid";
                toast.Activated += OnToastActivated;
                toast.Dismissed += OnToastDismissed;

                lock (_lock)
                {
                    _activeToasts.Add(toast);
                    while (_activeToasts.Count > 5)
                    {
                        var old = _activeToasts[0];
                        _activeToasts.RemoveAt(0);
                        try { old.Activated -= OnToastActivated; old.Dismissed -= OnToastDismissed; } catch { }
                    }
                }

                _notifier.Show(toast);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
#else
            error = "Compiled without WinRT toast support.";
            return false;
#endif
        }

        public static ToastActionEventArgs ParseToastArguments(string rawArgs, string selectedLevelText)
        {
            var res = new ToastActionEventArgs { Action = "open" };
            if (!string.IsNullOrEmpty(rawArgs))
            {
                string[] parts = rawArgs.Split('&');
                for (int i = 0; i < parts.Length; i++)
                {
                    int eq = parts[i].IndexOf('=');
                    if (eq <= 0) continue;
                    string k = parts[i].Substring(0, eq).Trim();
                    string v = parts[i].Substring(eq + 1).Trim();
                    if (string.Equals(k, "action", StringComparison.OrdinalIgnoreCase))
                    {
                        res.Action = v.ToLowerInvariant();
                    }
                    else if (string.Equals(k, "level", StringComparison.OrdinalIgnoreCase))
                    {
                        int lvl;
                        if (int.TryParse(v, out lvl)) res.Level = lvl;
                    }
                }
            }
            if (res.Action == "save" && !res.Level.HasValue && !string.IsNullOrEmpty(selectedLevelText))
            {
                int lvl;
                if (int.TryParse(selectedLevelText.Trim(), out lvl))
                {
                    res.Level = lvl;
                }
            }
            return res;
        }

#if WINRT_TOAST
        private void OnToastActivated(ToastNotification sender, object args)
        {
            try
            {
                string argStr = "";
                string levelStr = "";
                var ta = args as ToastActivatedEventArgs;
                if (ta != null)
                {
                    argStr = ta.Arguments ?? "";
                    if (ta.UserInput != null)
                    {
                        object val;
                        if (ta.UserInput.TryGetValue("level", out val) && val != null)
                        {
                            levelStr = val.ToString();
                        }
                    }
                }
                ToastActionEventArgs parsed = ParseToastArguments(argStr, levelStr);
                var handler = ActionActivated;
                if (handler != null) handler(this, parsed);
            }
            catch { }
        }

        private void OnToastDismissed(ToastNotification sender, ToastDismissedEventArgs args)
        {
            lock (_lock)
            {
                _activeToasts.Remove(sender);
            }
            try
            {
                sender.Activated -= OnToastActivated;
                sender.Dismissed -= OnToastDismissed;
            }
            catch { }
        }
#endif

        public void Dispose()
        {
#if WINRT_TOAST
            lock (_lock)
            {
                for (int i = 0; i < _activeToasts.Count; i++)
                {
                    try
                    {
                        _activeToasts[i].Activated -= OnToastActivated;
                        _activeToasts[i].Dismissed -= OnToastDismissed;
                    }
                    catch { }
                }
                _activeToasts.Clear();
            }
#endif
        }
    }
}
