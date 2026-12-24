using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("GameShade")]
[assembly: AssemblyDescription("Blacks out the portrait display while a game has focus")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace GameShade
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            const string exitName = @"Local\GameShade.Exit.1";
            if (args.Length == 1 && args[0] == "--exit") {
                EventWaitHandle signal;
                if (EventWaitHandle.TryOpenExisting(exitName, out signal)) {
                    using (signal) signal.Set();
                }
                return;
            }
            bool first;
            using (var instance = new Mutex(true, @"Local\GameShade.Tray.1", out first)) {
                if (!first) return;
                using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, exitName)) {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var tray = new Tray(signal)) Application.Run(tray);
                }
            }
        }
    }

    internal sealed class Shade : Form
    {
        internal Shade()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            ControlBox = MaximizeBox = MinimizeBox = false;
            BackColor = Color.Black;
            Text = "GameShade Blackout";
            TopMost = true;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0021) { m.Result = new IntPtr(3); return; } // MA_NOACTIVATE
            base.WndProc(ref m);
        }

        internal void Cover(Rectangle r)
        {
            Desktop.Rect actual;
            if (Visible && Desktop.GetWindowRect(Handle, out actual) && actual.Bounds == r) return;
            Hide();
            Bounds = r;
            // Confirm the physical coordinates before showing a topmost window.
            if (!Place(r)) return;
            Show();
            if (!Place(r)) Hide();
        }

        private bool Place(Rectangle r)
        {
            Desktop.Rect actual;
            return Desktop.SetWindowPos(Handle, new IntPtr(-1), r.X, r.Y, r.Width, r.Height, 0x0010)
                && Desktop.GetWindowRect(Handle, out actual) && actual.Bounds == r;
        }
    }

    internal sealed class Shortcut : NativeWindow, IDisposable
    {
        internal readonly bool Available;
        private readonly Action action;
        internal Shortcut(Action onToggle)
        {
            action = onToggle;
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
            Available = Desktop.RegisterHotKey(Handle, 1, 0x4007, (uint)Keys.B); // Ctrl+Alt+Shift+B, no repeat
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && m.WParam.ToInt32() == 1) action();
            else base.WndProc(ref m);
        }
        public void Dispose()
        {
            if (Available) Desktop.UnregisterHotKey(Handle, 1);
            DestroyHandle();
        }
    }

    internal sealed class Tray : ApplicationContext
    {
        private readonly string folder = AppDomain.CurrentDomain.BaseDirectory;
        private readonly EventWaitHandle exit;
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 200 };
        private readonly Shade shade = new Shade();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem pause = new ToolStripMenuItem("Pause");
        private readonly NotifyIcon icon = new NotifyIcon();
        private readonly Shortcut toggle;
        private GameRules rules;
        private IntPtr lastWindow, revealed;
        private uint lastPid;
        private bool game, paused, showingDialog;
        private int retry, retryLoad;

        internal Tray(EventWaitHandle signal)
        {
            exit = signal;
            toggle = new Shortcut(TogglePause);
            if (toggle.Available) pause.ShortcutKeyDisplayString = "Ctrl+Alt+Shift+B";
            pause.Click += delegate { TogglePause(); };
            menu.Items.Add(pause);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Add a game...", null, delegate { Pick(true); });
            menu.Items.Add("Ignore an app...", null, delegate { Pick(false); });
            menu.Items.Add("Reload game list", null, delegate { Reload(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit GameShade", null, delegate { ExitThread(); });
            icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            LoadAtStartup();
            icon.ContextMenuStrip = menu;
            icon.DoubleClick += delegate { TogglePause(); };
            icon.Visible = true;
            shade.MouseDown += delegate {
                revealed = lastWindow;
                shade.Hide();
            };
            timer.Tick += delegate { Tick(); };
            timer.Start();
        }

        private void TogglePause()
        {
            paused = !paused;
            revealed = IntPtr.Zero;
            if (paused) shade.Hide();
            pause.Text = paused ? "Resume" : "Pause";
            UpdateTip();
        }

        private void UpdateTip()
        {
            icon.Text = paused ? "GameShade - Paused" : rules == null
                ? "GameShade - Waiting for game list" : "GameShade - Automatic";
        }

        private void LoadAtStartup()
        {
            try { rules = new GameRules(folder); }
            catch (IOException) { retryLoad = 25; }
            catch (UnauthorizedAccessException) { retryLoad = 25; }
            UpdateTip();
        }

        private void Reload()
        {
            try {
                rules = new GameRules(folder);
                lastWindow = IntPtr.Zero;
                UpdateTip();
            } catch (Exception ex) {
                MessageBox.Show(ex.Message, "GameShade could not reload the game list");
            }
        }

        private void Pick(bool add)
        {
            showingDialog = true;
            shade.Hide();
            try {
                if (rules == null) { Reload(); if (rules == null) return; }
                using (var dialog = new OpenFileDialog()) {
                    dialog.Title = add ? "Select a game executable" : "Select an app to ignore";
                    dialog.Filter = "Applications (*.exe)|*.exe";
                    dialog.RestoreDirectory = true;
                    if (dialog.ShowDialog() == DialogResult.OK) {
                        rules.SetGame(dialog.FileName, add);
                        lastWindow = IntPtr.Zero;
                    }
                }
            } catch (Exception ex) {
                MessageBox.Show(ex.Message, "GameShade could not update the game list");
                Reload();
            } finally { showingDialog = false; }
        }

        private void Tick()
        {
            if (exit.WaitOne(0)) { ExitThread(); return; }
            if (rules == null) {
                if (--retryLoad <= 0) LoadAtStartup();
                return;
            }
            try {
                Rectangle target;
                if (paused || showingDialog || !ShouldCover(out target)) {
                    if (shade.Visible) shade.Hide();
                } else shade.Cover(target);
            } catch (Exception) {
                // Prefer a visible desktop if the display layout or process changed mid-query.
                shade.Hide();
                lastWindow = IntPtr.Zero;
            }
        }

        private bool ShouldCover(out Rectangle target)
        {
            target = Rectangle.Empty;
            IntPtr window = Desktop.GetForegroundWindow();
            if (window != revealed) revealed = IntPtr.Zero;
            if (window == IntPtr.Zero || window == revealed || Desktop.IsIconic(window)
                || !Desktop.IsWindowVisible(window)) return false;
            uint pid;
            if (Desktop.GetWindowThreadProcessId(window, out pid) == 0 || pid == 0) return false;
            if (window != lastWindow || pid != lastPid || (retry > 0 && --retry == 0)) {
                string path = Desktop.Executable(pid);
                game = rules.Matches(path);
                lastWindow = window;
                lastPid = pid;
                retry = path == null ? 10 : 0;
            }
            return game && Desktop.FindTarget(window, out target) && Desktop.GetForegroundWindow() == window;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) {
                timer.Dispose();
                shade.Dispose();
                toggle.Dispose();
                icon.Visible = false;
                Icon image = icon.Icon;
                icon.Dispose();
                if (image != null) image.Dispose();
                menu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
