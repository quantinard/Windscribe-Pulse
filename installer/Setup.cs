using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Windscribe Pulse Setup")]
[assembly: AssemblyProduct("Windscribe Pulse")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace WindscribePulseSetup
{
    static class Program
    {
        public const string AppVersion = "1.0.0";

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
                SetupEngine.Install(null);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }

    static class SetupEngine
    {
        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windscribe Pulse"); }
        }

        public static string AppExePath
        {
            get { return Path.Combine(InstallDir, "WindscribePulse.exe"); }
        }

        public static void Install(Action<int, string> onProgress)
        {
            Action<int, string> report = (pct, msg) => { if (onProgress != null) onProgress(pct, msg); };
            string installDir = InstallDir;
            string appExePath = AppExePath;
            string uninstExePath = Path.Combine(installDir, "Uninstall.exe");

            report(12, "Stopping active instances...");
            try
            {
                Process[] running = Process.GetProcessesByName("WindscribePulse");
                for (int i = 0; i < running.Length; i++)
                {
                    try { running[i].Kill(); running[i].WaitForExit(3000); } catch { }
                }
            }
            catch { }

            report(28, "Creating Program Files directory...");
            if (!Directory.Exists(installDir))
                Directory.CreateDirectory(installDir);

            report(48, "Installing WindscribePulse.exe...");
            ExtractGZipResource("WindscribePulse.Setup.app.gz", appExePath);

            report(68, "Installing Uninstall.exe...");
            ExtractGZipResource("WindscribePulse.Setup.uninst.gz", uninstExePath);

            long totalBytes = new FileInfo(appExePath).Length + new FileInfo(uninstExePath).Length;
            int estimatedKb = Math.Max(64, (int)(totalBytes / 1024));

            report(82, "Registering in Windows Installed Apps...");
            using (RegistryKey hklm64 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            {
                using (RegistryKey uninstKey = hklm64.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\WindscribePulse"))
                {
                    if (uninstKey != null)
                    {
                        uninstKey.SetValue("DisplayName", "Windscribe Pulse", RegistryValueKind.String);
                        uninstKey.SetValue("DisplayVersion", Program.AppVersion, RegistryValueKind.String);
                        uninstKey.SetValue("Publisher", "Windscribe Pulse", RegistryValueKind.String);
                        uninstKey.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                        uninstKey.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);
                        uninstKey.SetValue("DisplayIcon", appExePath + ",0", RegistryValueKind.String);
                        uninstKey.SetValue("UninstallString", "\"" + uninstExePath + "\"", RegistryValueKind.String);
                        uninstKey.SetValue("QuietUninstallString", "\"" + uninstExePath + "\" /S", RegistryValueKind.String);
                        uninstKey.SetValue("EstimatedSize", estimatedKb, RegistryValueKind.DWord);
                        uninstKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        uninstKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }

                using (RegistryKey appPathKey = hklm64.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\WindscribePulse.exe"))
                {
                    if (appPathKey != null)
                    {
                        appPathKey.SetValue("", appExePath, RegistryValueKind.String);
                        appPathKey.SetValue("Path", installDir, RegistryValueKind.String);
                    }
                }
            }

            report(92, "Creating Start Menu and Desktop shortcuts...");
            string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Windscribe Pulse");
            if (!Directory.Exists(startDir)) Directory.CreateDirectory(startDir);
            CreateShortcut(Path.Combine(startDir, "Windscribe Pulse.lnk"), appExePath, installDir, "Windscribe Pulse", appExePath + ",0");
            CreateShortcut(Path.Combine(startDir, "Uninstall Windscribe Pulse.lnk"), uninstExePath, installDir, "Uninstall Windscribe Pulse", uninstExePath + ",0");

            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Windscribe Pulse.lnk");
            CreateShortcut(desktopLnk, appExePath, installDir, "Windscribe Pulse", appExePath + ",0");

            try { SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); } catch { }

            report(100, "Installed successfully.");
        }

        private static void ExtractGZipResource(string resourceName, string destinationPath)
        {
            using (Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (resStream == null)
                    throw new InvalidOperationException("Missing embedded payload: " + resourceName);

                string tmp = destinationPath + ".tmp";
                using (GZipStream gz = new GZipStream(resStream, CompressionMode.Decompress))
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                {
                    gz.CopyTo(fs);
                }
                if (File.Exists(destinationPath)) File.Delete(destinationPath);
                File.Move(tmp, destinationPath);
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string iconLocation)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                Type scType = sc.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { targetPath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
                if (!string.IsNullOrEmpty(iconLocation))
                    scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconLocation });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                Marshal.ReleaseComObject(sc);
            }
            finally
            {
                Marshal.ReleaseComObject(shell);
            }
        }
    }

    static class HudStyle
    {
        public static readonly Color BgBase = Color.FromArgb(7, 11, 20);
        public static readonly Color BgTitle = Color.FromArgb(10, 15, 28);
        public static readonly Color BgCard = Color.FromArgb(13, 20, 36);
        public static readonly Color BgInput = Color.FromArgb(20, 32, 54);
        public static readonly Color BorderSubtle = Color.FromArgb(30, 48, 78);
        public static readonly Color InkPrimary = Color.FromArgb(238, 244, 255);
        public static readonly Color InkMuted = Color.FromArgb(136, 156, 188);
        public static readonly Color Cyan = Color.FromArgb(0, 229, 255);
        public static readonly Color Azure = Color.FromArgb(37, 130, 255);
        public static readonly Color Emerald = Color.FromArgb(16, 185, 129);
        public static readonly Color Crimson = Color.FromArgb(244, 63, 94);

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

    class SetupButton : Control
    {
        public Color FillA { get; set; }
        public Color FillB { get; set; }
        public bool IsPrimary { get; set; }
        private bool _hover = false;

        public SetupButton()
        {
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Consolas", 9.0f, FontStyle.Bold);
            this.ForeColor = HudStyle.InkPrimary;
            this.FillA = HudStyle.BgInput;
            this.FillB = HudStyle.Cyan;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; this.Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; this.Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF r = new RectangleF(1.5f, 1.5f, this.Width - 3f, this.Height - 3f);
            using (GraphicsPath gp = HudStyle.RoundedRect(r, r.Height / 2f))
            {
                if (!this.Enabled)
                {
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(24, 34, 52)))
                    using (Pen pn = new Pen(HudStyle.BorderSubtle, 1.1f))
                    { g.FillPath(sb, gp); g.DrawPath(pn, gp); }
                }
                else if (IsPrimary)
                {
                    using (LinearGradientBrush lg = new LinearGradientBrush(r, FillA, FillB, 0f))
                        g.FillPath(lg, gp);
                    if (_hover)
                        using (SolidBrush sh = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                            g.FillPath(sh, gp);
                }
                else
                {
                    using (SolidBrush sb = new SolidBrush(_hover ? Color.FromArgb(30, 46, 72) : FillA))
                    using (Pen pn = new Pen(_hover ? FillB : HudStyle.BorderSubtle, 1.2f))
                    { g.FillPath(sb, gp); g.DrawPath(pn, gp); }
                }
            }

            Color txt = !this.Enabled ? HudStyle.InkMuted : (IsPrimary ? Color.FromArgb(6, 14, 28) : this.ForeColor);
            using (SolidBrush tb = new SolidBrush(txt))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(this.Text, this.Font, tb, r, sf);
            }
        }
    }

    class SetupForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private SetupButton _btnInstall;
        private SetupButton _btnClose;
        private SetupButton _btnWinClose;

        private System.Windows.Forms.Timer _timer;
        private float _displayPct = 0f;
        private float _targetPct = 0f;
        private string _statusText = "Ready to install Windscribe Pulse v" + Program.AppVersion;
        private bool _installed = false;
        private bool _hasError = false;

        public SetupForm()
        {
            this.Text = "Windscribe Pulse Setup";
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(500, 280);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = HudStyle.BgBase;
            this.DoubleBuffered = true;

            try
            {
                Stream ico = Assembly.GetExecutingAssembly().GetManifestResourceStream("WindscribePulse.Setup.app.ico");
                if (ico != null) this.Icon = new Icon(ico);
                else this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            _btnWinClose = new SetupButton();
            _btnWinClose.Text = "X";
            _btnWinClose.FillA = HudStyle.BgCard;
            _btnWinClose.FillB = HudStyle.Crimson;
            _btnWinClose.SetBounds(454, 10, 34, 34);
            _btnWinClose.Click += (s, e) => this.Close();

            _btnInstall = new SetupButton();
            _btnInstall.Text = "INSTALL";
            _btnInstall.IsPrimary = true;
            _btnInstall.FillA = HudStyle.Azure;
            _btnInstall.FillB = HudStyle.Cyan;
            _btnInstall.SetBounds(24, 214, 310, 40);
            _btnInstall.Click += async (s, e) => await StartInstallAsync();

            _btnClose = new SetupButton();
            _btnClose.Text = "CANCEL";
            _btnClose.SetBounds(346, 214, 130, 40);
            _btnClose.Click += (s, e) => this.Close();

            this.Controls.Add(_btnWinClose);
            this.Controls.Add(_btnInstall);
            this.Controls.Add(_btnClose);

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 16;
            _timer.Tick += (s, e) =>
            {
                if (Math.Abs(_displayPct - _targetPct) > 0.1f)
                {
                    _displayPct += (_targetPct - _displayPct) * 0.22f;
                    this.Invalidate();
                }
            };
            _timer.Start();
            this.FormClosing += (s, e) => { if (_timer != null) _timer.Stop(); };
        }

        private async Task StartInstallAsync()
        {
            if (_installed)
            {
                if (File.Exists(SetupEngine.AppExePath))
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = SetupEngine.AppExePath;
                    psi.WorkingDirectory = SetupEngine.InstallDir;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                this.Close();
                return;
            }

            _btnInstall.Enabled = false;
            _btnClose.Enabled = false;
            _hasError = false;

            try
            {
                await Task.Run(() =>
                {
                    SetupEngine.Install((pct, msg) =>
                    {
                        this.BeginInvoke((Action)(() =>
                        {
                            _targetPct = pct;
                            _statusText = msg;
                            this.Invalidate();
                        }));
                        System.Threading.Thread.Sleep(140);
                    });
                });

                _installed = true;
                _btnInstall.Text = "LAUNCH & FINISH";
                _btnInstall.FillA = HudStyle.Emerald;
                _btnInstall.FillB = HudStyle.Cyan;
                _btnInstall.Enabled = true;
                _btnClose.Text = "CLOSE";
                _btnClose.Enabled = true;
                this.Invalidate();
            }
            catch (Exception ex)
            {
                _hasError = true;
                _statusText = "Error: " + ex.Message;
                _btnInstall.Enabled = true;
                _btnClose.Enabled = true;
                this.Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 54)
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

            using (Pen border = new Pen(HudStyle.BorderSubtle, 1.2f))
                g.DrawRectangle(border, 0, 0, this.Width - 1, this.Height - 1);

            using (SolidBrush hdr = new SolidBrush(HudStyle.BgTitle))
            using (Pen div = new Pen(HudStyle.BorderSubtle, 1f))
            {
                g.FillRectangle(hdr, 1, 1, this.Width - 2, 54);
                g.DrawLine(div, 1, 55, this.Width - 1, 55);
            }

            DrawLogoMark(g, 16f, 9f, 36f);

            using (Font fBrand = new Font("Segoe UI", 12f, FontStyle.Bold))
            using (Font fVer = new Font("Consolas", 8.2f, FontStyle.Bold))
            using (SolidBrush bW = new SolidBrush(HudStyle.InkPrimary))
            using (SolidBrush bC = new SolidBrush(HudStyle.Cyan))
            {
                g.DrawString("WINDSCRIBE PULSE", fBrand, bW, 60f, 10f);
                g.DrawString("SETUP // v" + Program.AppVersion, fVer, bC, 62f, 32f);
            }

            RectangleF infoCard = new RectangleF(24f, 72f, this.Width - 48f, 64f);
            using (GraphicsPath icp = HudStyle.RoundedRect(infoCard, 10f))
            using (SolidBrush icb = new SolidBrush(HudStyle.BgCard))
            using (Pen icpen = new Pen(HudStyle.BorderSubtle, 1f))
            {
                g.FillPath(icb, icp);
                g.DrawPath(icpen, icp);
            }

            using (Font fLbl = new Font("Consolas", 8.0f, FontStyle.Bold))
            using (Font fVal = new Font("Consolas", 9.0f, FontStyle.Bold))
            using (SolidBrush bM = new SolidBrush(HudStyle.InkMuted))
            using (SolidBrush bW = new SolidBrush(HudStyle.InkPrimary))
            {
                g.DrawString("INSTALL LOCATION", fLbl, bM, 38f, 84f);
                g.DrawString(SetupEngine.InstallDir, fVal, bW, 38f, 104f);
            }

            Color statusCol = _hasError ? HudStyle.Crimson : (_installed ? HudStyle.Emerald : HudStyle.Cyan);
            using (Font fSt = new Font("Consolas", 8.5f, FontStyle.Bold))
            using (SolidBrush bSt = new SolidBrush(statusCol))
                g.DrawString(_statusText, fSt, bSt, new RectangleF(24f, 156f, this.Width - 48f, 20f));

            RectangleF track = new RectangleF(24f, 182f, this.Width - 48f, 12f);
            using (GraphicsPath tp = HudStyle.RoundedRect(track, 6f))
            using (SolidBrush tb = new SolidBrush(HudStyle.BgInput))
                g.FillPath(tb, tp);

            if (_displayPct > 0.5f)
            {
                float fw = track.Width * Math.Min(1.0f, _displayPct / 100.0f);
                RectangleF fill = new RectangleF(track.X, track.Y, Math.Max(12f, fw), track.Height);
                using (GraphicsPath fp = HudStyle.RoundedRect(fill, 6f))
                using (LinearGradientBrush lg = new LinearGradientBrush(track, _installed ? HudStyle.Emerald : HudStyle.Azure, HudStyle.Cyan, 0f))
                    g.FillPath(lg, fp);
            }
        }

        private static void DrawLogoMark(Graphics g, float x, float y, float size)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(size / 256.0f, size / 256.0f);

            using (GraphicsPath badge = HudStyle.RoundedRect(new RectangleF(4f, 4f, 248f, 248f), 56f))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new PointF(4f, 4f), new PointF(252f, 252f), Color.FromArgb(9, 25, 47), Color.FromArgb(20, 59, 112)))
                    g.FillPath(bg, badge);
                using (Pen rim = new Pen(Color.FromArgb(145, 56, 189, 248), 5f))
                    g.DrawPath(rim, badge);
            }

            using (SolidBrush b1 = new SolidBrush(Color.White))
                g.FillPolygon(b1, new PointF[] { new PointF(38f, 66f), new PointF(74f, 66f), new PointF(100f, 190f), new PointF(64f, 190f) });
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(186, 230, 253)))
                g.FillPolygon(b2, new PointF[] { new PointF(78f, 190f), new PointF(108f, 96f), new PointF(140f, 96f), new PointF(110f, 190f) });
            using (SolidBrush b3 = new SolidBrush(Color.White))
                g.FillPolygon(b3, new PointF[] { new PointF(114f, 96f), new PointF(146f, 96f), new PointF(172f, 190f), new PointF(140f, 190f) });
            using (LinearGradientBrush b4 = new LinearGradientBrush(new PointF(150f, 190f), new PointF(222f, 66f), Color.FromArgb(16, 185, 129), Color.FromArgb(0, 229, 255)))
                g.FillPolygon(b4, new PointF[] { new PointF(150f, 190f), new PointF(184f, 66f), new PointF(222f, 66f), new PointF(186f, 190f) });

            g.Restore(st);
        }
    }
}
