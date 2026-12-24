using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace GameShade
{
    internal static class Desktop
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect
        {
            internal int Left, Top, Right, Bottom;
            internal Rectangle Bounds { get { return Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            internal int Size;
            internal Rect Monitor, Work;
            internal uint Flags;
        }

        private delegate bool MonitorEnum(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);
        [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorEnum callback, IntPtr data);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect bounds);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int length);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

        internal static string Executable(uint pid)
        {
            IntPtr process = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if (process == IntPtr.Zero) return null;
            try {
                int size = 32768;
                var buffer = new StringBuilder(size);
                return QueryFullProcessImageName(process, 0, buffer, ref size) ? buffer.ToString() : null;
            } finally { CloseHandle(process); }
        }

        // Use the screen with the largest part of the game. Never rely on Windows display numbers.
        internal static bool FindTarget(IntPtr game, out Rectangle target)
        {
            IntPtr active = MonitorFromWindow(game, 0);
            target = Rectangle.Empty;
            if (active == IntPtr.Zero) return false;
            int portraits = 0;
            Rectangle primary = Rectangle.Empty, side = Rectangle.Empty;
            bool complete = EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data) {
                var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                if (!GetMonitorInfo(monitor, ref info)) return false;
                Rectangle bounds = info.Monitor.Bounds;
                if ((info.Flags & 1) != 0) {
                    if (active == monitor && bounds.Width > bounds.Height) primary = bounds;
                }
                else if (bounds.Height > bounds.Width) {
                    portraits++;
                    side = bounds;
                }
                return true;
            }, IntPtr.Zero);
            if (!complete || primary.IsEmpty || portraits != 1 || primary.IntersectsWith(side)) return false;
            target = side;
            return true;
        }
    }
}
