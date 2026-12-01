using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Windscribe Pulse Uninstaller")]
[assembly: AssemblyProduct("Windscribe Pulse")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace WindscribePulseUninstaller
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool silent = false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = (args[i] ?? string.Empty).Trim().ToLowerInvariant();
                if (a == "/s" || a == "--silent" || a == "-s") silent = true;
            }

            if (silent)
            {
                UninstallEngine.Execute(null);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new UninstallForm());
        }
    }

    static class UninstallEngine
    {
        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static string GetInstallDir()
        {
            string exeDir = Path.GetDirectoryName(Application.ExecutablePath) ?? string.Empty;
            string expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windscribe Pulse");
            if (exeDir.EndsWith("Windscribe Pulse", StringComparison.OrdinalIgnoreCase))
                return exeDir;
            return expected;
        }

        public static void Execute(Action<int, string> onProgress)
        {
            Action<int, string> report = (pct, msg) => { if (onProgress != null) onProgress(pct, msg); };
            string installDir = GetInstallDir();

            report(15, "Stopping Windscribe Pulse...");
            try
            {
                Process[] procs = Process.GetProcessesByName("WindscribePulse");
                for (int i = 0; i < procs.Length; i++)
                {
                    try { procs[i].Kill(); procs[i].WaitForExit(3000); } catch { }
                }
            }
            catch { }

            report(35, "Removing shortcuts...");
            string[] desktopLinks = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Windscribe Pulse.lnk"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "Windscribe Pulse.lnk")
            };
            for (int i = 0; i < desktopLinks.Length; i++)
            {
                if (File.Exists(desktopLinks[i]))
                {
                    try { File.Delete(desktopLinks[i]); } catch { }
                }
            }

            string[] startDirs = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Windscribe Pulse"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Windscribe Pulse")
            };
            for (int i = 0; i < startDirs.Length; i++)
            {
                if (Directory.Exists(startDirs[i]))
                {
                    try { Directory.Delete(startDirs[i], true); } catch { }
                }
            }

            report(55, "Removing Windows registry entries...");
            try
            {
                using (RegistryKey hklm64 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                {
                    hklm64.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\WindscribePulse", false);
                    hklm64.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\WindscribePulse.exe", false);
                }
            }
            catch { }

            report(75, "Cleaning application data...");
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dataDir = Path.Combine(localApp, "WindscribePulse");
            if (Directory.Exists(dataDir))
            {
                try { Directory.Delete(dataDir, true); } catch { }
            }

            report(90, "Removing program files...");
            string mainExe = Path.Combine(installDir, "WindscribePulse.exe");
            if (File.Exists(mainExe))
            {
                try { File.Delete(mainExe); } catch { }
            }

            try { SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); } catch { }

            if (Directory.Exists(installDir) && installDir.EndsWith("Windscribe Pulse", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = "cmd.exe";
                    psi.Arguments = string.Format("/C ping 127.0.0.1 -n 3 > NUL & rmdir /S /Q \"{0}\"", installDir);
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);
                }
                catch { }
            }

            report(100, "Windscribe Pulse has been uninstalled.");
        }
    }

    static class UiStyle
    {
        public static readonly Color BgBase = Color.FromArgb(7, 11, 20);
        public static readonly Color BgTitle = Color.FromArgb(10, 15, 28);
        public static readonly Color BgInput = Color.FromArgb(20, 32, 54);
        public static readonly Color BorderSubtle = Color.FromArgb(30, 48, 78);
        public static readonly Color InkPrimary = Color.FromArgb(238, 244, 255);
        public static readonly Color InkMuted = Color.FromArgb(136, 156, 188);
        public static readonly Color Cyan = Color.FromArgb(0, 229, 255);
        public static readonly Color Crimson = Color.FromArgb(244, 63, 94);
        public static readonly Color Emerald = Color.FromArgb(16, 185, 129);

        public static GraphicsPath RoundedRect(RectangleF b, float r)
        {
            float rad = Math.Max(1f, Math.Min(r, Math.Min(b.Width, b.Height) / 2f));
            float d = rad * 2f;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(b.X, b.Y, d, d, 180f, 90f);
            p.AddArc(b.Right - d, b.Y, d, d, 270f, 90f);
            p.AddArc(b.Right - d, b.Bottom - d, d, d, 0f, 90f);
            p.AddArc(b.X, b.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }
    }

    class HudButton : Control
    {
        public Color FillA { get; set; }
        public Color FillB { get; set; }
        public bool IsGradient { get; set; }
        private bool _hover = false;

        public HudButton()
        {
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Consolas", 8.8f, FontStyle.Bold);
            this.ForeColor = UiStyle.InkPrimary;
            this.FillA = UiStyle.BgInput;
            this.FillB = UiStyle.Cyan;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; this.Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; this.Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF r = new RectangleF(1.5f, 1.5f, this.Width - 3f, this.Height - 3f);
            using (GraphicsPath gp = UiStyle.RoundedRect(r, r.Height / 2f))
            {
                if (!this.Enabled)
                {
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(24, 34, 52)))
                    using (Pen pn = new Pen(UiStyle.BorderSubtle, 1.1f))
                    { g.FillPath(sb, gp); g.DrawPath(pn, gp); }
                }
                else if (IsGradient)
                {
                    using (LinearGradientBrush lg = new LinearGradientBrush(r, FillA, FillB, 0f))
                        g.FillPath(lg, gp);
                    if (_hover)
                        using (SolidBrush sh = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
                            g.FillPath(sh, gp);
                }
                else
                {
                    using (SolidBrush sb = new SolidBrush(_hover ? Color.FromArgb(32, 46, 72) : FillA))
                    using (Pen pn = new Pen(_hover ? FillB : UiStyle.BorderSubtle, 1.2f))
                    { g.FillPath(sb, gp); g.DrawPath(pn, gp); }
                }
            }

            Color txt = !this.Enabled ? UiStyle.InkMuted : (IsGradient ? Color.White : this.ForeColor);
            using (SolidBrush tb = new SolidBrush(txt))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(this.Text, this.Font, tb, r, sf);
            }
        }
    }

    class UninstallForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private HudButton _btnRemove;
        private HudButton _btnCancel;
        private int _progress = 0;
        private string _status = "Remove Windscribe Pulse v1.0.0 from this computer?";
        private bool _done = false;

        public UninstallForm()
        {
            this.Text = "Uninstall Windscribe Pulse";
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(460, 235);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = UiStyle.BgBase;
            this.DoubleBuffered = true;

            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            _btnRemove = new HudButton();
            _btnRemove.Text = "UNINSTALL";
            _btnRemove.IsGradient = true;
            _btnRemove.FillA = Color.FromArgb(190, 24, 65);
            _btnRemove.FillB = UiStyle.Crimson;
            _btnRemove.SetBounds(24, 174, 200, 38);
            _btnRemove.Click += async (s, e) => await RunUninstallAsync();

            _btnCancel = new HudButton();
            _btnCancel.Text = "CANCEL";
            _btnCancel.SetBounds(236, 174, 200, 38);
            _btnCancel.Click += (s, e) => this.Close();

            this.Controls.Add(_btnRemove);
            this.Controls.Add(_btnCancel);
        }

        private async Task RunUninstallAsync()
        {
            if (_done) { this.Close(); return; }
            _btnRemove.Enabled = false;
            _btnCancel.Enabled = false;

            await Task.Run(() =>
            {
                UninstallEngine.Execute((pct, msg) =>
                {
                    this.BeginInvoke((Action)(() =>
                    {
                        _progress = pct;
                        _status = msg;
                        this.Invalidate();
                    }));
                    System.Threading.Thread.Sleep(140);
                });
            });

            _done = true;
            _btnRemove.Text = "FINISH";
            _btnRemove.FillA = Color.FromArgb(14, 140, 100);
            _btnRemove.FillB = UiStyle.Emerald;
            _btnRemove.Enabled = true;
            this.Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 48)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0xA1, 0x2, 0);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Pen border = new Pen(UiStyle.BorderSubtle, 1.2f))
                g.DrawRectangle(border, 0, 0, this.Width - 1, this.Height - 1);

            using (SolidBrush hdr = new SolidBrush(UiStyle.BgTitle))
            using (Pen div = new Pen(UiStyle.BorderSubtle, 1f))
            {
                g.FillRectangle(hdr, 1, 1, this.Width - 2, 46);
                g.DrawLine(div, 1, 47, this.Width - 1, 47);
            }

            using (Font fHdr = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (Font fSub = new Font("Consolas", 8.4f))
            using (SolidBrush bW = new SolidBrush(UiStyle.InkPrimary))
            using (SolidBrush bM = new SolidBrush(UiStyle.InkMuted))
            using (SolidBrush bSt = new SolidBrush(_done ? UiStyle.Emerald : UiStyle.Cyan))
            {
                g.DrawString("UNINSTALL WINDSCRIBE PULSE", fHdr, bW, 24f, 13f);
                g.DrawString(UninstallEngine.GetInstallDir(), fSub, bM, 24f, 66f);
                g.DrawString(_status, fSub, bSt, new RectangleF(24f, 94f, this.Width - 48f, 24f));
            }

            RectangleF track = new RectangleF(24f, 134f, this.Width - 48f, 12f);
            using (GraphicsPath tp = UiStyle.RoundedRect(track, 6f))
            using (SolidBrush tb = new SolidBrush(UiStyle.BgInput))
                g.FillPath(tb, tp);

            if (_progress > 0)
            {
                float fw = track.Width * (_progress / 100.0f);
                RectangleF fill = new RectangleF(track.X, track.Y, Math.Max(12f, fw), track.Height);
                using (GraphicsPath fp = UiStyle.RoundedRect(fill, 6f))
                using (LinearGradientBrush lg = new LinearGradientBrush(track, _done ? UiStyle.Emerald : UiStyle.Crimson, _done ? UiStyle.Cyan : Color.FromArgb(255, 110, 140), 0f))
                    g.FillPath(lg, fp);
            }
        }
    }
}
