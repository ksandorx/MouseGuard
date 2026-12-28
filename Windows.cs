using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MouseGuard
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect
        {
            public int Left, Top, Right, Bottom;
            internal Rectangle Bounds { get { return Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Cursor
        {
            public int Size, Flags;
            public IntPtr Handle;
            public Point Position;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct ThreadInfo
        {
            public int Size, Flags;
            public IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
            public Rect Area;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Monitor
        {
            public int Size;
            public Rect Area, Work;
            public int Flags;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Device
        {
            public ushort Page, Usage;
            public uint Flags;
            public IntPtr Window;
        }

        [DllImport("user32.dll")] internal static extern bool GetClipCursor(out Rect area);
        [DllImport("user32.dll")] internal static extern bool ClipCursor(IntPtr none);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point pos);
        [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref Cursor cursor);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect bounds);
        [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(Point pt, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr handle, ref Monitor info);
        [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref ThreadInfo info);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern bool RegisterRawInputDevices(ref Device dev, uint count, uint size);
        [DllImport("user32.dll")] private static extern uint GetRawInputData(IntPtr handle, uint cmd, IntPtr data, ref uint size, uint headerSize);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr wnd, int id, uint mods, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr wnd, int id);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string cls, string name);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] internal static extern bool DestroyIcon(IntPtr handle);

        internal static Rectangle Desktop()
        {
            return new Rectangle(GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79));
        }
        internal static int Displays { get { return GetSystemMetrics(80); } }
        private static Rectangle Bounds(IntPtr h)
        {
            Monitor m = new Monitor(); m.Size = Marshal.SizeOf(typeof(Monitor));
            if (h == IntPtr.Zero || !GetMonitorInfo(h, ref m)) return Rectangle.Empty;
            return m.Area.Bounds;
        }
        private static bool Fullscreen(IntPtr wnd)
        {
            if (wnd == GetShellWindow()) return false;
            Rect win;
            if (!GetWindowRect(wnd, out win)) return true;
            Rectangle screen = Bounds(MonitorFromWindow(wnd, 2));
            // A maximized window with a normal title bar is still a desktop app.
            if (screen.IsEmpty || !win.Bounds.Contains(screen)) return false;
            return win.Bounds == screen || (GetWindowLong(wnd, -16) & 0x00C00000) == 0;
        }
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetWindowLong(IntPtr wnd, int index);
        private static bool ButtonDown()
        {
            return GetAsyncKeyState(1) < 0 || GetAsyncKeyState(2) < 0 || GetAsyncKeyState(4) < 0 ||
                GetAsyncKeyState(5) < 0 || GetAsyncKeyState(6) < 0;
        }
        internal static bool Read(out Frame f)
        {
            f = new Frame();
            Rect clip;
            Cursor cursor = new Cursor(); cursor.Size = Marshal.SizeOf(typeof(Cursor));
            f.Desktop = Desktop();
            if (f.Desktop.Width < 1 || f.Desktop.Height < 1 ||
                !GetClipCursor(out clip) || !GetCursorInfo(ref cursor) || !GetCursorPos(out f.Point)) return false;
            f.Clip = clip.Bounds;
            f.Window = GetForegroundWindow();
            f.Screen = Bounds(MonitorFromPoint(f.Point, 0));
            ThreadInfo thread = new ThreadInfo(); thread.Size = Marshal.SizeOf(typeof(ThreadInfo));
            f.Suspended = cursor.Flags != 1 || f.Window == IntPtr.Zero || ButtonDown() ||
                !GetGUIThreadInfo(0, ref thread) || thread.Capture != IntPtr.Zero ||
                (thread.Flags & 0x1e) != 0 || Fullscreen(f.Window);
            return true;
        }

        internal static bool Release(out bool changed)
        {
            changed = false;
            Rect before, after;
            Rectangle desktop = Desktop();
            if (desktop.Width <= 0 || desktop.Height <= 0 || !GetClipCursor(out before)) return false;
            if (before.Bounds.Contains(desktop)) return true;
            changed = true;
            return ClipCursor(IntPtr.Zero) && GetClipCursor(out after) && after.Bounds.Contains(desktop);
        }
        internal static bool Apply(Frame expected, ActionPlan plan)
        {
            Frame f;
            if (!Read(out f) || f.Suspended || f.Window != expected.Window || f.Clip != expected.Clip ||
                f.Screen != expected.Screen || f.Desktop != expected.Desktop) return false;
            if (plan.Release)
            {
                bool changed;
                return f.Restricted && Release(out changed) && changed;
            }
            if (plan.Move.IsEmpty || f.Restricted || f.Point != expected.Point) return false;
            Point dest = new Point(f.Point.X + plan.Move.X, f.Point.Y + plan.Move.Y);
            Point check;
            return f.Screen.Contains(dest) && SetCursorPos(dest.X, dest.Y) && GetCursorPos(out check) && check == dest;
        }

        internal static bool Listen(IntPtr handle)
        {
            // Generic Desktop / Mouse only. Never suppress input to another program.
            Device d = new Device();
            d.Page = 1; d.Usage = 2;
            d.Flags = handle == IntPtr.Zero ? 1u : 0x2100u; // REMOVE or INPUTSINK | DEVNOTIFY
            d.Window = handle;
            return RegisterRawInputDevices(ref d, 1, (uint)Marshal.SizeOf(typeof(Device)));
        }
        internal static bool RelativeDelta(IntPtr h, IntPtr buf, out int x, out int y)
        {
            x = y = 0;
            uint size = 128;
            int header = 8 + 2 * IntPtr.Size;
            uint read = GetRawInputData(h, 0x10000003, buf, ref size, (uint)header);
            if (read == uint.MaxValue || read < header + 24 || Marshal.ReadInt32(buf) != 0 ||
                Marshal.ReadIntPtr(buf, 8) == IntPtr.Zero || (Marshal.ReadInt16(buf, header) & 1) != 0)
                return false;
            x = Marshal.ReadInt32(buf, header + 12);
            y = Marshal.ReadInt32(buf, header + 16);
            return x != 0 || y != 0;
        }
    }

    internal sealed class Receiver : NativeWindow, IDisposable
    {
        internal const string Title = "MouseGuard.6731A929.C9EB.44FB";
        internal static readonly int ShowMessage = Native.RegisterWindowMessage(Title + ".Show");
        internal event Action<int, int> Delta;
        internal event Action<bool> DeviceChanged;
        internal event Action ShowPanel, Rescue, DisplayChanged;
        internal bool Listening { get; private set; }
        internal string Shortcut { get; private set; }
        private IntPtr buffer = Marshal.AllocHGlobal(128);
        internal Receiver()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = Title; cp.ExStyle = 0x80; cp.Style = unchecked((int)0x80000000);
            CreateHandle(cp);
            if (Native.RegisterHotKey(Handle, 1, 0x4003, (uint)Keys.F9)) Shortcut = "Ctrl+Alt+F9";
            else if (Native.RegisterHotKey(Handle, 1, 0x4007, (uint)Keys.F9)) Shortcut = "Ctrl+Alt+Shift+F9";
        }
        internal void Listen(bool on)
        {
            if (Listening == on) return;
            if (on) Listening = Native.Listen(Handle);
            else { Native.Listen(IntPtr.Zero); Listening = false; }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0xFF && Listening && Delta != null)
            {
                int x, y;
                if (Native.RelativeDelta(m.LParam, buffer, out x, out y)) Delta(x, y);
            }
            else if (m.Msg == 0xFE && Listening && DeviceChanged != null)
                DeviceChanged(m.WParam.ToInt64() == 1);
            else if (m.Msg == 0x312 && Rescue != null && m.WParam.ToInt64() == 1) Rescue();
            else if (m.Msg == ShowMessage && ShowPanel != null) ShowPanel();
            else if (m.Msg == 0x7E && DisplayChanged != null) DisplayChanged();
            base.WndProc(ref m);
        }
        public void Dispose()
        {
            Listen(false);
            if (Shortcut != null) Native.UnregisterHotKey(Handle, 1);
            DestroyHandle();
            Marshal.FreeHGlobal(buffer);
        }
    }
}
