using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("MouseGuard")]
[assembly: AssemblyDescription("Cursor boundary monitor for Windows")]
[assembly: AssemblyProduct("MouseGuard")]
[assembly: AssemblyVersion("1.2.0.0")]

namespace MouseGuard
{
    internal static class Settings
    {
        private const string Run = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Key = @"HKEY_CURRENT_USER\Software\MouseGuard";
        private const string Entry = "MouseGuard";
        internal static bool Assist
        {
            get { try { return Convert.ToInt32(Registry.GetValue(Key, "Assist", 1) ?? 1) != 0; } catch { return true; } }
            set { Registry.SetValue(Key, "Assist", value ? 1 : 0, RegistryValueKind.DWord); }
        }
        internal static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }
        internal static bool Startup
        {
            get
            {
                try { return string.Equals(Registry.GetValue(Run, Entry, "") as string, Command, StringComparison.OrdinalIgnoreCase); }
                catch { return false; }
            }
            set
            {
                object old = Registry.GetValue(Run, Entry, null);
                if (old != null && !Startup)
                    throw new InvalidOperationException(Words.Collision);
                if (value) Registry.SetValue(Run, Entry, Command, RegistryValueKind.String);
                else if (old != null)
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                        if (k != null) k.DeleteValue(Entry, false);
                }
            }
        }
    }

    internal sealed class Service
    {
        internal readonly Stopwatch Clock = Stopwatch.StartNew();
        internal readonly DateTime Started = DateTime.Now;
        internal int Freed, Helps, Removals;
        internal long LastInput = -1;
        internal bool Paused, Available, Limited, Suspended, Problem, Assist = true;
        internal Rectangle Desktop;
        private Func<string> lastAction;
        private string lastTime;
        internal string Last { get { return lastAction == null ? Words.NoAction : lastTime + "    " + lastAction(); } }
        private readonly Guard guard = new Guard();
        private readonly Motion input = new Motion();
        private long retryAt;
        internal void Clear()
        {
            guard.Reset(); input.Clear();
            Limited = Suspended = Problem = false;
            retryAt = 0;
        }
        internal void Delta(int x, int y)
        {
            if (Paused) return;
            LastInput = Clock.ElapsedMilliseconds;
            input.Add(x, y, LastInput);
        }
        internal void Record(Func<string> text)
        {
            lastTime = DateTime.Now.ToString("HH:mm:ss");
            lastAction = text;
        }
        internal void Device(bool arrived)
        {
            Clear();
            if (Clock.ElapsedMilliseconds < 1200) return;
            if (!arrived) Removals++;
            Record(() => arrived ? Words.Connected : Words.Disconnected);
        }
        internal void Tick()
        {
            if (Paused) return;
            long now = Clock.ElapsedMilliseconds;
            Frame f;
            if (!Native.Read(out f))
            {
                Available = false;
                Clear();
                return;
            }
            Available = true; Desktop = f.Desktop;
            Limited = f.Restricted; Suspended = f.Suspended;
            if (!Limited) Problem = false;
            ActionPlan plan = guard.Evaluate(f, input.Take(now), now, Assist);
            if (now < retryAt || (!plan.Release && plan.Move.IsEmpty)) return;
            bool done = Native.Apply(f, plan);
            if (plan.Release)
            {
                if (done)
                {
                    Freed++; Limited = Problem = false;
                    Record(() => Words.AutoFreed);
                }
                else
                {
                    Problem = true; retryAt = now + 800;
                    Record(() => Words.Retry);
                }
            }
            else if (done)
            {
                Helps++;
                Record(() => Words.Nudged);
            }
        }
        internal string Rescue()
        {
            Clear();
            bool changed;
            bool ok = Native.Release(out changed);
            if (ok && changed) Freed++;
            if (!Paused) Tick();
            Func<string> message = () => !ok ? Words.Denied :
                changed ? Words.ManualFreed : Words.AlreadyFree;
            Record(message);
            return message();
        }
    }

    internal sealed class Tray : ApplicationContext
    {
        internal readonly Service Service = new Service();
        internal readonly Receiver Receiver = new Receiver();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly Icon[] badges = { Badge.Create(State.On), Badge.Create(State.Paused), Badge.Create(State.Waiting) };
        private readonly Timer timer = new Timer();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem pause, auto, assist;
        private Dashboard view;
        private LanguagePicker picker;
        private long nextUi, retryListen;
        private State shown = (State)(-1);
        internal State Status
        {
            get
            {
                if (Service.Paused) return State.Paused;
                if (!Service.Available || Service.Problem || !Receiver.Listening ||
                    (Service.Limited && Service.Suspended)) return State.Waiting;
                return State.On;
            }
        }
        internal string Headline
        {
            get
            {
                if (Service.Paused) return Words.Paused;
                if (!Service.Available) return Words.Waiting;
                if (Service.Problem) return Words.Rechecking;
                if (Service.Limited && Service.Suspended) return Words.Captured;
                if (!Receiver.Listening) return Words.Basic;
                return Words.Active;
            }
        }
        internal Tray()
        {
            Service.Assist = Settings.Assist;
            Receiver.Delta += Service.Delta;
            Receiver.DeviceChanged += Service.Device;
            Receiver.Rescue += delegate { Rescue(true); };
            Receiver.ShowPanel += ShowPanel;
            Receiver.DisplayChanged += Service.Clear;
            Receiver.Listen(true);
            Service.Tick();
            ToolStripItem open = menu.Items.Add(Words.Title, null, delegate { ShowPanel(); });
            open.Font = new Font(menu.Font, FontStyle.Bold);
            ToolStripMenuItem release = new ToolStripMenuItem(Words.Release, null, delegate { Rescue(true); });
            release.ShortcutKeyDisplayString = Receiver.Shortcut ?? "";
            menu.Items.Add(release);
            pause = new ToolStripMenuItem(Words.MenuPause, null, delegate { Toggle(); });
            menu.Items.Add(pause);
            menu.Items.Add(new ToolStripSeparator());
            assist = new ToolStripMenuItem(Words.Assist, null, delegate { SetAssist(!Service.Assist); });
            auto = new ToolStripMenuItem(Words.Startup, null, delegate { SetStartup(!Settings.Startup); });
            menu.Items.Add(assist); menu.Items.Add(auto);
            menu.Items.Add(new ToolStripSeparator());
            ToolStripItem language = menu.Items.Add(Words.Language, null, delegate { ChooseLanguage(); });
            ToolStripItem license = menu.Items.Add(Words.License, null, delegate
            {
                using (var stream = typeof(Tray).Assembly.GetManifestResourceStream("LICENSE"))
                using (var reader = new System.IO.StreamReader(stream))
                    MessageBox.Show(reader.ReadToEnd(), "MouseGuard 1.2.0 — MIT", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            ToolStripItem exit = menu.Items.Add(Words.Exit, null, delegate { ExitThread(); });
            menu.Opening += delegate
            {
                open.Text = Words.Title;
                release.Text = Words.Release;
                assist.Text = Words.Assist;
                auto.Text = Words.Startup;
                language.Text = "◎  " + Words.Language + (Words.Language == "Language" ? "" : " / Language") + "…";
                menu.RightToLeft = Words.Rtl ? RightToLeft.Yes : RightToLeft.No;
                license.Text = Words.License;
                exit.Text = Words.Exit;
                pause.Text = Service.Paused ? Words.MenuResume : Words.MenuPause;
                assist.Checked = Service.Assist;
                auto.Checked = Settings.Startup;
            };
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowPanel(); };
            UpdateBadge();
            tray.Visible = true;
            timer.Interval = 40;
            timer.Tick += delegate { Poll(); };
            timer.Start();
        }
        private void Poll()
        {
            long now = Service.Clock.ElapsedMilliseconds;
            if (!Service.Paused && !Receiver.Listening && now >= retryListen)
            {
                Receiver.Listen(true); retryListen = now + 5000;
            }
            Service.Tick();
            int interval = Service.Paused ? 500 : !Service.Available ? 400 :
                !Service.Limited && now - Service.LastInput > 2000 && view == null ? 120 : 40;
            if (timer.Interval != interval) timer.Interval = interval;
            if (now >= nextUi || shown != Status)
            {
                UpdateBadge();
                if (view != null) view.RefreshData();
                nextUi = now + 250;
            }
        }
        private void UpdateBadge()
        {
            if (Status != shown) { shown = Status; tray.Icon = badges[(int)shown]; }
            string text = Words.Title + " · " + Headline;
            if (text.Length > 63) text = text.Substring(0, 60).TrimEnd() + "…";
            if (tray.Text != text) tray.Text = text;
        }
        internal void ShowPanel()
        {
            if (picker != null) { picker.Activate(); return; }
            if (view == null)
            {
                view = new Dashboard(this, badges[0]);
                view.FormClosed += delegate { view = null; };
            }
            view.RefreshData();
            view.Show(); view.WindowState = FormWindowState.Normal; view.Activate();
        }
        internal void Toggle()
        {
            Service.Paused = !Service.Paused;
            Service.Clear();
            Receiver.Listen(!Service.Paused);
            Service.LastInput = -1;
            nextUi = 0;
            Poll();
        }
        internal void Rescue(bool notify)
        {
            string message = Service.Rescue();
            UpdateBadge();
            if (view != null) view.RefreshData();
            else if (notify) tray.ShowBalloonTip(2200, Words.Title, message, ToolTipIcon.Info);
        }
        internal void ChooseLanguage()
        {
            if (picker != null) { picker.Activate(); return; }
            using (var dialog = new LanguagePicker(badges[0]))
            {
                picker = dialog;
                try
                {
                    if (dialog.ShowDialog(view) == DialogResult.OK) SetLanguage(dialog.Selected);
                }
                finally { picker = null; }
            }
        }
        private void SetLanguage(int index)
        {
            if (index == Words.Choice) return;
            try { Words.Select(index, true); }
            catch (Exception ex) { MessageBox.Show(ex.Message, Words.Language); }
            UpdateBadge();
            if (view != null) view.ApplyLanguage();
        }
        internal void SetAssist(bool value)
        {
            try { Settings.Assist = value; Service.Assist = value; Service.Clear(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, Words.Settings); }
            if (view != null) view.SyncSettings();
        }
        internal void SetStartup(bool value)
        {
            try { Settings.Startup = value; }
            catch (Exception ex) { MessageBox.Show(ex.Message, Words.Login); }
            if (view != null) view.SyncSettings();
        }
        protected override void ExitThreadCore()
        {
            timer.Stop();
            if (view != null) view.Close();
            tray.Visible = false;
            tray.Dispose(); menu.Dispose(); Receiver.Dispose(); timer.Dispose();
            foreach (Icon icon in badges) icon.Dispose();
            base.ExitThreadCore();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool first;
            using (var mutex = new System.Threading.Mutex(true, @"Local\" + Receiver.Title, out first))
            {
                if (!first)
                {
                    IntPtr wnd = Native.FindWindow(null, Receiver.Title);
                    if (wnd != IntPtr.Zero) Native.PostMessage(wnd, Receiver.ShowMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                Words.Load();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (Tray tray = new Tray())
                {
                    if (args.Length == 1 && args[0] == "--status") tray.ShowPanel();
                    Application.Run(tray);
                }
                mutex.ReleaseMutex();
            }
        }
    }
}
