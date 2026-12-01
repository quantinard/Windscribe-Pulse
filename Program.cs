using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Windscribe Pulse")]
[assembly: AssemblyProduct("Windscribe Pulse")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace WindscribePulse
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool createdNew = false;
            using (Mutex singleInstance = new Mutex(true, @"Global\WindscribePulse_SingleInstance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Windscribe Pulse is already running.", "Windscribe Pulse", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                ServicePointManager.DefaultConnectionLimit = 128;
                ServicePointManager.Expect100Continue = false;
                ServicePointManager.UseNagleAlgorithm = false;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }

    static class HudTheme
    {
        public static readonly Color BgBase = Color.FromArgb(7, 11, 20);
        public static readonly Color BgTitle = Color.FromArgb(10, 15, 28);
        public static readonly Color BgCard = Color.FromArgb(13, 20, 36);
        public static readonly Color BgCardAlt = Color.FromArgb(17, 27, 46);
        public static readonly Color BgInput = Color.FromArgb(20, 32, 54);
        public static readonly Color BorderSubtle = Color.FromArgb(30, 48, 78);

        public static readonly Color InkPrimary = Color.FromArgb(238, 244, 255);
        public static readonly Color InkMuted = Color.FromArgb(136, 156, 188);
        public static readonly Color InkDim = Color.FromArgb(88, 108, 140);

        public static readonly Color Cyan = Color.FromArgb(0, 229, 255);
        public static readonly Color Azure = Color.FromArgb(37, 130, 255);
        public static readonly Color Violet = Color.FromArgb(168, 85, 247);
        public static readonly Color Emerald = Color.FromArgb(16, 185, 129);
        public static readonly Color Amber = Color.FromArgb(245, 158, 11);
        public static readonly Color Crimson = Color.FromArgb(244, 63, 94);

        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            float r = Math.Max(1f, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f));
            float d = r * 2f;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180f, 90f);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270f, 90f);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0f, 90f);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void DrawHudBrackets(Graphics g, RectangleF r, Color color, float len)
        {
            using (Pen p = new Pen(color, 1.5f))
            {
                g.DrawLine(p, r.Left, r.Top + len, r.Left, r.Top);
                g.DrawLine(p, r.Left, r.Top, r.Left + len, r.Top);
                g.DrawLine(p, r.Right - len, r.Top, r.Right, r.Top);
                g.DrawLine(p, r.Right, r.Top, r.Right, r.Top + len);
                g.DrawLine(p, r.Left, r.Bottom - len, r.Left, r.Bottom);
                g.DrawLine(p, r.Left, r.Bottom, r.Left + len, r.Bottom);
                g.DrawLine(p, r.Right - len, r.Bottom, r.Right, r.Bottom);
                g.DrawLine(p, r.Right, r.Bottom - len, r.Right, r.Bottom);
            }
        }
    }

    enum LucideIconType
    {
        None,
        Minus,
        Square,
        Close,
        Radar,
        OctagonStop,
        PowerOff,
        Trash,
        Star,
        ChevronDown,
        ChevronUp,
        ShieldCheck,
        Copy
    }

    static class LucideVector
    {
        public static void Draw(Graphics g, LucideIconType icon, RectangleF box, Color color, bool filled)
        {
            if (icon == LucideIconType.None) return;
            float sz = Math.Min(box.Width, box.Height);
            if (sz <= 2f) return;

            GraphicsState gState = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(box.X + (box.Width - sz) / 2f, box.Y + (box.Height - sz) / 2f);
            g.ScaleTransform(sz / 24.0f, sz / 24.0f);

            using (Pen p = new Pen(color, 1.85f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                switch (icon)
                {
                    case LucideIconType.Minus:
                        g.DrawLine(p, 5f, 12f, 19f, 12f);
                        break;

                    case LucideIconType.Square:
                        g.DrawRectangle(p, 5f, 5f, 14f, 14f);
                        break;

                    case LucideIconType.Close:
                        g.DrawLine(p, 6f, 6f, 18f, 18f);
                        g.DrawLine(p, 18f, 6f, 6f, 18f);
                        break;

                    case LucideIconType.Radar:
                        g.DrawArc(p, 3f, 3f, 18f, 18f, 35f, 290f);
                        g.DrawArc(p, 7f, 7f, 10f, 10f, 45f, 270f);
                        g.DrawLine(p, 12f, 12f, 19f, 5f);
                        using (SolidBrush dotBrush = new SolidBrush(color))
                            g.FillEllipse(dotBrush, 10.5f, 10.5f, 3f, 3f);
                        break;

                    case LucideIconType.OctagonStop:
                        g.DrawRectangle(p, 6f, 6f, 12f, 12f);
                        break;

                    case LucideIconType.PowerOff:
                        g.DrawLine(p, 12f, 3f, 12f, 11f);
                        g.DrawArc(p, 4.5f, 4.5f, 15f, 15f, -55f, 290f);
                        break;

                    case LucideIconType.Trash:
                        g.DrawLine(p, 4f, 7f, 20f, 7f);
                        g.DrawLine(p, 9f, 7f, 9f, 4f);
                        g.DrawLine(p, 9f, 4f, 15f, 4f);
                        g.DrawLine(p, 15f, 4f, 15f, 7f);
                        g.DrawLine(p, 6f, 7f, 7f, 20f);
                        g.DrawLine(p, 7f, 20f, 17f, 20f);
                        g.DrawLine(p, 17f, 20f, 18f, 7f);
                        break;

                    case LucideIconType.Copy:
                        g.DrawRectangle(p, 9f, 9f, 11f, 11f);
                        g.DrawLine(p, 5f, 15f, 4f, 15f);
                        g.DrawLine(p, 4f, 15f, 4f, 4f);
                        g.DrawLine(p, 4f, 4f, 15f, 4f);
                        g.DrawLine(p, 15f, 4f, 15f, 5f);
                        break;

                    case LucideIconType.Star:
                        PointF[] starPts = new PointF[]
                        {
                            new PointF(12f, 2.5f), new PointF(14.9f, 8.5f), new PointF(21.5f, 9.4f),
                            new PointF(16.7f, 14.0f), new PointF(17.9f, 20.5f), new PointF(12f, 17.4f),
                            new PointF(6.1f, 20.5f), new PointF(7.3f, 14.0f), new PointF(2.5f, 9.4f),
                            new PointF(9.1f, 8.5f)
                        };
                        if (filled)
                        {
                            using (SolidBrush fillBrush = new SolidBrush(color))
                                g.FillPolygon(fillBrush, starPts);
                        }
                        g.DrawPolygon(p, starPts);
                        break;

                    case LucideIconType.ChevronDown:
                        g.DrawLine(p, 6f, 9f, 12f, 15f);
                        g.DrawLine(p, 12f, 15f, 18f, 9f);
                        break;

                    case LucideIconType.ChevronUp:
                        g.DrawLine(p, 6f, 15f, 12f, 9f);
                        g.DrawLine(p, 12f, 9f, 18f, 15f);
                        break;

                    case LucideIconType.ShieldCheck:
                        PointF[] sh = new PointF[]
                        {
                            new PointF(12f, 2.5f), new PointF(20f, 6f), new PointF(19f, 13.5f),
                            new PointF(12f, 21f), new PointF(5f, 13.5f), new PointF(4f, 6f)
                        };
                        using (SolidBrush shieldFill = new SolidBrush(Color.FromArgb(40, color.R, color.G, color.B)))
                            g.FillPolygon(shieldFill, sh);
                        g.DrawPolygon(p, sh);
                        if (filled)
                        {
                            g.DrawLine(p, 8.8f, 12f, 11f, 14.3f);
                            g.DrawLine(p, 11f, 14.3f, 15.5f, 9.5f);
                        }
                        break;
                }
            }

            g.Restore(gState);
        }
    }

    static class CountryFlagRenderer
    {
        private static readonly ConcurrentDictionary<string, Bitmap> FlagCache =
            new ConcurrentDictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        public static string ResolveCountryCode(string regionOrText)
        {
            if (string.IsNullOrWhiteSpace(regionOrText)) return "UN";
            string s = regionOrText.Trim().ToLowerInvariant();

            if (s.StartsWith("us ") || s == "us" || s.Contains("united states") || s.Contains("miami") ||
                s.Contains("new york") || s.Contains("ashburn") || s.Contains("atlanta") || s.Contains("dallas") ||
                s.Contains("chicago") || s.Contains("seattle") || s.Contains("san jose") || s.Contains("los angeles") ||
                s.Contains("denver") || s.Contains("phoenix") || s.Contains("las vegas") || s.Contains("boston"))
                return "US";
            if (s.Contains("united kingdom") || s == "uk" || s.StartsWith("uk ") || s.Contains("london") || s.Contains("manchester") || s.Contains("edinburgh"))
                return "GB";
            if (s.Contains("canada") || s.Contains("toronto") || s.Contains("montreal") || s.Contains("vancouver"))
                return "CA";
            if (s.Contains("germany") || s.Contains("frankfurt") || s.Contains("berlin"))
                return "DE";
            if (s.Contains("netherlands") || s.Contains("amsterdam"))
                return "NL";
            if (s.Contains("france") || s.Contains("paris") || s.Contains("marseille"))
                return "FR";
            if (s.Contains("switzerland") || s.Contains("zurich"))
                return "CH";
            if (s.Contains("sweden") || s.Contains("stockholm"))
                return "SE";
            if (s.Contains("norway") || s.Contains("oslo"))
                return "NO";
            if (s.Contains("finland") || s.Contains("helsinki"))
                return "FI";
            if (s.Contains("denmark") || s.Contains("copenhagen"))
                return "DK";
            if (s.Contains("spain") || s.Contains("madrid") || s.Contains("barcelona"))
                return "ES";
            if (s.Contains("italy") || s.Contains("milan") || s.Contains("rome"))
                return "IT";
            if (s.Contains("austria") || s.Contains("vienna"))
                return "AT";
            if (s.Contains("belgium") || s.Contains("brussels"))
                return "BE";
            if (s.Contains("poland") || s.Contains("warsaw"))
                return "PL";
            if (s.Contains("romania") || s.Contains("bucharest"))
                return "RO";
            if (s.Contains("czech") || s.Contains("prague"))
                return "CZ";
            if (s.Contains("ireland") || s.Contains("dublin"))
                return "IE";
            if (s.Contains("iceland") || s.Contains("reykjavik"))
                return "IS";
            if (s.Contains("portugal") || s.Contains("lisbon"))
                return "PT";
            if (s.Contains("greece") || s.Contains("athens"))
                return "GR";
            if (s.Contains("hungary") || s.Contains("budapest"))
                return "HU";
            if (s.Contains("ukraine") || s.Contains("kyiv"))
                return "UA";
            if (s.Contains("turkey") || s.Contains("istanbul"))
                return "TR";
            if (s.Contains("emirates") || s.Contains("uae") || s.Contains("dubai"))
                return "AE";
            if (s.Contains("israel") || s.Contains("tel aviv"))
                return "IL";
            if (s.Contains("india") || s.Contains("mumbai") || s.Contains("chennai"))
                return "IN";
            if (s.Contains("singapore"))
                return "SG";
            if (s.Contains("japan") || s.Contains("tokyo") || s.Contains("osaka"))
                return "JP";
            if (s.Contains("korea") || s.Contains("seoul"))
                return "KR";
            if (s.Contains("hong kong"))
                return "HK";
            if (s.Contains("taiwan") || s.Contains("taipei"))
                return "TW";
            if (s.Contains("australia") || s.Contains("sydney") || s.Contains("melbourne") || s.Contains("perth"))
                return "AU";
            if (s.Contains("new zealand") || s.Contains("auckland"))
                return "NZ";
            if (s.Contains("brazil") || s.Contains("sao paulo"))
                return "BR";
            if (s.Contains("mexico"))
                return "MX";
            if (s.Contains("argentina") || s.Contains("buenos aires"))
                return "AR";
            if (s.Contains("chile") || s.Contains("santiago"))
                return "CL";
            if (s.Contains("colombia") || s.Contains("bogota"))
                return "CO";
            if (s.Contains("south africa") || s.Contains("johannesburg"))
                return "ZA";
            if (s.Contains("bulgaria") || s.Contains("sofia"))
                return "BG";
            if (s.Contains("croatia") || s.Contains("zagreb"))
                return "HR";
            if (s.Contains("estonia") || s.Contains("tallinn"))
                return "EE";
            if (s.Contains("latvia") || s.Contains("riga"))
                return "LV";
            if (s.Contains("lithuania") || s.Contains("vilnius"))
                return "LT";
            if (s.Contains("slovakia") || s.Contains("bratislava"))
                return "SK";
            if (s.Contains("slovenia") || s.Contains("ljubljana"))
                return "SI";
            if (s.Contains("serbia") || s.Contains("belgrade"))
                return "RS";

            return "UN";
        }

        public static void DrawFlag(Graphics g, string regionOrText, RectangleF rect)
        {
            string code = ResolveCountryCode(regionOrText);
            Bitmap bmp = FlagCache.GetOrAdd(code, RenderHighResFlag);

            GraphicsState gState = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (GraphicsPath clip = HudTheme.RoundedRect(rect, 3.5f))
            {
                g.SetClip(clip);
                g.DrawImage(bmp, rect);
                g.ResetClip();

                using (Pen borderPen = new Pen(Color.FromArgb(145, 200, 225, 255), 1.0f))
                    g.DrawPath(borderPen, clip);
            }

            g.Restore(gState);
        }

        private static Bitmap RenderHighResFlag(string code)
        {
            const int w = 96;
            const int h = 64;
            RectangleF rect = new RectangleF(0, 0, w, h);
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                switch (code)
                {
                    case "US":
                        FillSolid(g, rect, Color.White);
                        using (SolidBrush red = new SolidBrush(Color.FromArgb(188, 15, 48)))
                        {
                            float stripeH = h / 13.0f;
                            for (int i = 0; i < 13; i += 2)
                                g.FillRectangle(red, 0f, i * stripeH, w, stripeH + 0.4f);
                        }
                        float cantonW = w * 0.42f;
                        float cantonH = h * (7.0f / 13.0f);
                        using (SolidBrush navy = new SolidBrush(Color.FromArgb(10, 44, 110)))
                            g.FillRectangle(navy, 0f, 0f, cantonW, cantonH);
                        using (SolidBrush starBrush = new SolidBrush(Color.White))
                        {
                            for (int row = 0; row < 4; row++)
                            {
                                for (int col = 0; col < 5; col++)
                                {
                                    float sx = 5.5f + col * 7.2f;
                                    float sy = 5.0f + row * 7.0f;
                                    g.FillEllipse(starBrush, sx, sy, 3.0f, 3.0f);
                                }
                            }
                        }
                        break;

                    case "GB":
                        FillSolid(g, rect, Color.FromArgb(1, 33, 105));
                        using (Pen wDiag = new Pen(Color.White, 11f))
                        {
                            g.DrawLine(wDiag, 0, 0, w, h);
                            g.DrawLine(wDiag, w, 0, 0, h);
                        }
                        using (Pen rDiag = new Pen(Color.FromArgb(200, 16, 46), 5.5f))
                        {
                            g.DrawLine(rDiag, 0, 0, w, h);
                            g.DrawLine(rDiag, w, 0, 0, h);
                        }
                        using (SolidBrush wh = new SolidBrush(Color.White))
                        {
                            g.FillRectangle(wh, w * 0.40f, 0, w * 0.20f, h);
                            g.FillRectangle(wh, 0, h * 0.36f, w, h * 0.28f);
                        }
                        using (SolidBrush rd = new SolidBrush(Color.FromArgb(200, 16, 46)))
                        {
                            g.FillRectangle(rd, w * 0.435f, 0, w * 0.13f, h);
                            g.FillRectangle(rd, 0, h * 0.415f, w, h * 0.17f);
                        }
                        break;

                    case "CA":
                        DrawVerticalTri(g, rect, Color.FromArgb(216, 6, 33), Color.White, Color.FromArgb(216, 6, 33));
                        using (SolidBrush leaf = new SolidBrush(Color.FromArgb(216, 6, 33)))
                        {
                            PointF[] maple = new PointF[]
                            {
                                new PointF(48f, 13f), new PointF(52f, 24f), new PointF(61f, 22f),
                                new PointF(57f, 33f), new PointF(63f, 37f), new PointF(50f, 43f),
                                new PointF(50f, 52f), new PointF(46f, 52f), new PointF(46f, 43f),
                                new PointF(33f, 37f), new PointF(39f, 33f), new PointF(35f, 22f),
                                new PointF(44f, 24f)
                            };
                            g.FillPolygon(leaf, maple);
                        }
                        break;

                    case "DE":
                        DrawHorizontalTri(g, rect, Color.FromArgb(18, 18, 18), Color.FromArgb(221, 0, 0), Color.FromArgb(255, 206, 0));
                        break;

                    case "NL":
                        DrawHorizontalTri(g, rect, Color.FromArgb(174, 28, 40), Color.White, Color.FromArgb(33, 70, 139));
                        break;

                    case "FR":
                        DrawVerticalTri(g, rect, Color.FromArgb(0, 35, 149), Color.White, Color.FromArgb(237, 41, 57));
                        break;

                    case "IT":
                        DrawVerticalTri(g, rect, Color.FromArgb(0, 146, 70), Color.White, Color.FromArgb(206, 43, 55));
                        break;

                    case "IE":
                        DrawVerticalTri(g, rect, Color.FromArgb(22, 155, 98), Color.White, Color.FromArgb(255, 136, 62));
                        break;

                    case "BE":
                        DrawVerticalTri(g, rect, Color.FromArgb(18, 18, 18), Color.FromArgb(253, 218, 36), Color.FromArgb(239, 51, 64));
                        break;

                    case "RO":
                        DrawVerticalTri(g, rect, Color.FromArgb(0, 43, 127), Color.FromArgb(252, 209, 22), Color.FromArgb(206, 17, 38));
                        break;

                    case "AT":
                        DrawHorizontalTri(g, rect, Color.FromArgb(237, 41, 57), Color.White, Color.FromArgb(237, 41, 57));
                        break;

                    case "ES":
                        DrawHorizontalTri(g, rect, Color.FromArgb(170, 21, 27), Color.FromArgb(241, 191, 0), Color.FromArgb(170, 21, 27));
                        break;

                    case "HU":
                        DrawHorizontalTri(g, rect, Color.FromArgb(206, 41, 57), Color.White, Color.FromArgb(71, 112, 80));
                        break;

                    case "BG":
                        DrawHorizontalTri(g, rect, Color.White, Color.FromArgb(0, 150, 110), Color.FromArgb(214, 38, 18));
                        break;

                    case "EE":
                        DrawHorizontalTri(g, rect, Color.FromArgb(0, 114, 206), Color.FromArgb(18, 18, 18), Color.White);
                        break;

                    case "LT":
                        DrawHorizontalTri(g, rect, Color.FromArgb(253, 185, 19), Color.FromArgb(0, 106, 68), Color.FromArgb(193, 39, 45));
                        break;

                    case "LV":
                        DrawHorizontalTri(g, rect, Color.FromArgb(158, 48, 57), Color.White, Color.FromArgb(158, 48, 57));
                        break;

                    case "PL":
                        DrawHorizontalBi(g, rect, Color.White, Color.FromArgb(220, 20, 60));
                        break;

                    case "UA":
                        DrawHorizontalBi(g, rect, Color.FromArgb(0, 87, 183), Color.FromArgb(255, 215, 0));
                        break;

                    case "CZ":
                        DrawHorizontalBi(g, rect, Color.White, Color.FromArgb(215, 20, 26));
                        using (SolidBrush tri = new SolidBrush(Color.FromArgb(17, 69, 126)))
                            g.FillPolygon(tri, new PointF[] { new PointF(0, 0), new PointF(w * 0.46f, h / 2f), new PointF(0, h) });
                        break;

                    case "CH":
                        FillSolid(g, rect, Color.FromArgb(213, 43, 30));
                        using (SolidBrush wh = new SolidBrush(Color.White))
                        {
                            g.FillRectangle(wh, 41f, 13f, 14f, 38f);
                            g.FillRectangle(wh, 29f, 25f, 38f, 14f);
                        }
                        break;

                    case "SE":
                        DrawNordicCross(g, rect, Color.FromArgb(0, 106, 167), Color.FromArgb(254, 204, 2));
                        break;

                    case "FI":
                        DrawNordicCross(g, rect, Color.White, Color.FromArgb(0, 53, 128));
                        break;

                    case "DK":
                        DrawNordicCross(g, rect, Color.FromArgb(200, 16, 46), Color.White);
                        break;

                    case "NO":
                        DrawNordicCross(g, rect, Color.FromArgb(186, 12, 47), Color.White);
                        using (SolidBrush bl = new SolidBrush(Color.FromArgb(0, 32, 91)))
                        {
                            g.FillRectangle(bl, 30f, 0, 8f, h);
                            g.FillRectangle(bl, 0, 28f, w, 8f);
                        }
                        break;

                    case "IS":
                        DrawNordicCross(g, rect, Color.FromArgb(2, 82, 156), Color.White);
                        using (SolidBrush rd = new SolidBrush(Color.FromArgb(220, 30, 53)))
                        {
                            g.FillRectangle(rd, 30f, 0, 8f, h);
                            g.FillRectangle(rd, 0, 28f, w, 8f);
                        }
                        break;

                    case "JP":
                        FillSolid(g, rect, Color.White);
                        using (SolidBrush sun = new SolidBrush(Color.FromArgb(188, 0, 45)))
                            g.FillEllipse(sun, 30f, 14f, 36f, 36f);
                        break;

                    case "KR":
                        FillSolid(g, rect, Color.White);
                        using (SolidBrush red = new SolidBrush(Color.FromArgb(205, 46, 58)))
                        using (SolidBrush blue = new SolidBrush(Color.FromArgb(0, 71, 160)))
                        {
                            g.FillPie(red, 31f, 15f, 34f, 34f, 180f, 180f);
                            g.FillPie(blue, 31f, 15f, 34f, 34f, 0f, 180f);
                        }
                        break;

                    case "SG":
                        DrawHorizontalBi(g, rect, Color.FromArgb(239, 51, 64), Color.White);
                        using (SolidBrush wh = new SolidBrush(Color.White))
                        using (SolidBrush rd = new SolidBrush(Color.FromArgb(239, 51, 64)))
                        {
                            g.FillEllipse(wh, 12f, 6f, 18f, 18f);
                            g.FillEllipse(rd, 16f, 6f, 18f, 18f);
                        }
                        break;

                    case "TR":
                    case "HK":
                        FillSolid(g, rect, Color.FromArgb(227, 10, 23));
                        using (SolidBrush wh = new SolidBrush(Color.White))
                        using (SolidBrush rd = new SolidBrush(Color.FromArgb(227, 10, 23)))
                        {
                            g.FillEllipse(wh, 28f, 16f, 32f, 32f);
                            g.FillEllipse(rd, 35f, 19f, 26f, 26f);
                        }
                        break;

                    case "AE":
                        DrawHorizontalTri(g, rect, Color.FromArgb(0, 115, 47), Color.White, Color.FromArgb(18, 18, 18));
                        using (SolidBrush rd = new SolidBrush(Color.FromArgb(255, 0, 0)))
                            g.FillRectangle(rd, 0, 0, 24f, h);
                        break;

                    case "IN":
                        DrawHorizontalTri(g, rect, Color.FromArgb(255, 153, 51), Color.White, Color.FromArgb(19, 136, 8));
                        using (Pen wheel = new Pen(Color.FromArgb(0, 0, 128), 2.5f))
                            g.DrawEllipse(wheel, 40f, 24f, 16f, 16f);
                        break;

                    case "BR":
                        FillSolid(g, rect, Color.FromArgb(0, 156, 59));
                        using (SolidBrush yw = new SolidBrush(Color.FromArgb(255, 223, 0)))
                        {
                            g.FillPolygon(yw, new PointF[] {
                                new PointF(48f, 8f), new PointF(86f, 32f),
                                new PointF(48f, 56f), new PointF(10f, 32f)
                            });
                        }
                        using (SolidBrush bl = new SolidBrush(Color.FromArgb(0, 39, 118)))
                            g.FillEllipse(bl, 34f, 18f, 28f, 28f);
                        break;

                    case "AU":
                    case "NZ":
                        FillSolid(g, rect, Color.FromArgb(0, 0, 139));
                        using (SolidBrush canton = new SolidBrush(Color.FromArgb(200, 16, 46)))
                            g.FillRectangle(canton, 0, 0, 44f, 32f);
                        using (SolidBrush st = new SolidBrush(Color.White))
                        {
                            g.FillEllipse(st, 66f, 14f, 6f, 6f);
                            g.FillEllipse(st, 74f, 38f, 6f, 6f);
                            g.FillEllipse(st, 58f, 34f, 5f, 5f);
                        }
                        break;

                    default:
                        FillSolid(g, rect, Color.FromArgb(14, 48, 86));
                        using (Pen gp = new Pen(HudTheme.Cyan, 3.0f))
                        {
                            g.DrawEllipse(gp, 28f, 12f, 40f, 40f);
                            g.DrawLine(gp, 48f, 12f, 48f, 52f);
                            g.DrawLine(gp, 28f, 32f, 68f, 32f);
                        }
                        break;
                }

                using (LinearGradientBrush sheen = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(0, h * 0.55f),
                    Color.FromArgb(35, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)))
                {
                    g.FillRectangle(sheen, 0, 0, w, h * 0.55f);
                }
            }

            return bmp;
        }

        private static void FillSolid(Graphics g, RectangleF r, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, r);
        }

        private static void DrawHorizontalBi(Graphics g, RectangleF r, Color top, Color bottom)
        {
            using (SolidBrush b1 = new SolidBrush(top))
            using (SolidBrush b2 = new SolidBrush(bottom))
            {
                g.FillRectangle(b1, r.X, r.Y, r.Width, r.Height / 2f);
                g.FillRectangle(b2, r.X, r.Y + r.Height / 2f, r.Width, r.Height / 2f);
            }
        }

        private static void DrawHorizontalTri(Graphics g, RectangleF r, Color c1, Color c2, Color c3)
        {
            float h3 = r.Height / 3.0f;
            using (SolidBrush b1 = new SolidBrush(c1))
            using (SolidBrush b2 = new SolidBrush(c2))
            using (SolidBrush b3 = new SolidBrush(c3))
            {
                g.FillRectangle(b1, r.X, r.Y, r.Width, h3 + 0.5f);
                g.FillRectangle(b2, r.X, r.Y + h3, r.Width, h3 + 0.5f);
                g.FillRectangle(b3, r.X, r.Y + h3 * 2f, r.Width, h3 + 0.5f);
            }
        }

        private static void DrawVerticalTri(Graphics g, RectangleF r, Color c1, Color c2, Color c3)
        {
            float w3 = r.Width / 3.0f;
            using (SolidBrush b1 = new SolidBrush(c1))
            using (SolidBrush b2 = new SolidBrush(c2))
            using (SolidBrush b3 = new SolidBrush(c3))
            {
                g.FillRectangle(b1, r.X, r.Y, w3 + 0.5f, r.Height);
                g.FillRectangle(b2, r.X + w3, r.Y, w3 + 0.5f, r.Height);
                g.FillRectangle(b3, r.X + w3 * 2f, r.Y, w3 + 0.5f, r.Height);
            }
        }

        private static void DrawNordicCross(Graphics g, RectangleF r, Color bg, Color cross)
        {
            FillSolid(g, r, bg);
            using (SolidBrush cb = new SolidBrush(cross))
            {
                g.FillRectangle(cb, r.X + r.Width * 0.28f, r.Y, r.Width * 0.16f, r.Height);
                g.FillRectangle(cb, r.X, r.Y + r.Height * 0.38f, r.Width, r.Height * 0.24f);
            }
        }
    }

    static class ProtocolPolicy
    {
        private static readonly HashSet<string> Allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ikev2", "wireguard", "udp", "tcp", "wstunnel", "stealth"
        };

        public static bool IsAllowed(string protocol)
        {
            if (string.IsNullOrWhiteSpace(protocol)) return false;
            return Allowed.Contains(protocol.Trim().ToLowerInvariant());
        }

        public static string NormalizeOrThrow(string protocol)
        {
            if (!IsAllowed(protocol))
                throw new InvalidOperationException("Unsupported or disallowed protocol: " + protocol);
            return protocol.Trim().ToLowerInvariant();
        }
    }

    static class AutoMtuEngine
    {
        public static bool IsAdministrator()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(id);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        public static async Task<int> DiscoverIspLinkMtuAsync(Action<string> log, CancellationToken ct)
        {
            return await Task.Run(() =>
            {
                string[] targets = new string[] { "1.1.1.1", "8.8.8.8", "9.9.9.9" };
                string activeTarget = null;

                using (Ping ping = new Ping())
                {
                    PingOptions opts = new PingOptions(64, true);
                    byte[] smallBuf = new byte[32];

                    for (int i = 0; i < targets.Length; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        try
                        {
                            PingReply r = ping.Send(targets[i], 700, smallBuf, opts);
                            if (r != null && r.Status == IPStatus.Success)
                            {
                                activeTarget = targets[i];
                                break;
                            }
                        }
                        catch { }
                    }

                    if (activeTarget == null)
                    {
                        log("Auto-MTU: ICMP filtered; defaulting direct link MTU to 1500 bytes.");
                        return 1500;
                    }

                    if (CanSendUnfragmented(ping, activeTarget, 1472, opts))
                    {
                        log("Auto-MTU: Direct ISP Path MTU = 1500 bytes (via " + activeTarget + ").");
                        return 1500;
                    }

                    int low = 1200;
                    int high = 1471;
                    int bestPayload = 1252;

                    while (low <= high)
                    {
                        ct.ThrowIfCancellationRequested();
                        int mid = (low + high) / 2;
                        if (CanSendUnfragmented(ping, activeTarget, mid, opts))
                        {
                            bestPayload = mid;
                            low = mid + 1;
                        }
                        else
                        {
                            high = mid - 1;
                        }
                    }

                    int linkMtu = Math.Max(1280, Math.Min(1500, bestPayload + 28));
                    log(string.Format("Auto-MTU: Direct ISP Path MTU = {0} bytes (via {1}).", linkMtu, activeTarget));
                    return linkMtu;
                }
            }, ct);
        }

        private static bool CanSendUnfragmented(Ping ping, string host, int payloadSize, PingOptions opts)
        {
            try
            {
                byte[] buf = new byte[payloadSize];
                PingReply r = ping.Send(host, 550, buf, opts);
                return r != null && r.Status == IPStatus.Success;
            }
            catch
            {
                return false;
            }
        }

        public static int ComputeOptimalTunnelMtu(int ispLinkMtu, string protocol)
        {
            string p = (protocol ?? "ikev2").Trim().ToLowerInvariant();
            if (p == "wireguard")
                return Math.Max(1280, Math.Min(1420, ispLinkMtu - 80));
            int overhead = (p == "ikev2") ? 200 : 160;
            int minFloor = (p == "ikev2") ? 1220 : 1240;
            return Math.Max(minFloor, Math.Min(1380, ispLinkMtu - overhead));
        }

        public static async Task<bool> ApplyToActiveVpnInterfaceAsync(int targetMtu, Action<string> log, CancellationToken ct)
        {
            return await Task.Run(() =>
            {
                try
                {
                    List<string> vpnAliases = FindConnectedVpnInterfaceAliases();
                    if (vpnAliases.Count == 0)
                        return false;

                    bool anyApplied = false;
                    for (int i = 0; i < vpnAliases.Count; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        string alias = vpnAliases[i];
                        string args = string.Format("interface ipv4 set subinterface \"{0}\" mtu={1} store=active", alias, targetMtu);

                        ProcessStartInfo psi = new ProcessStartInfo();
                        psi.FileName = "netsh.exe";
                        psi.Arguments = args;
                        psi.UseShellExecute = false;
                        psi.RedirectStandardOutput = true;
                        psi.RedirectStandardError = true;
                        psi.CreateNoWindow = true;

                        using (Process p = Process.Start(psi))
                        {
                            string stdout = p.StandardOutput.ReadToEnd().Trim();
                            string stderr = p.StandardError.ReadToEnd().Trim();
                            p.WaitForExit(3500);

                            if (p.ExitCode == 0)
                            {
                                anyApplied = true;
                                log(string.Format("Auto-MTU: Calibrated '{0}' -> {1} bytes.", alias, targetMtu));
                            }
                            else
                            {
                                string msg = string.IsNullOrEmpty(stderr) ? stdout : stderr;
                                log(string.Format("Auto-MTU: Skipped '{0}' (exit {1}: {2}).", alias, p.ExitCode, msg));
                            }
                        }
                    }
                    return anyApplied;
                }
                catch (Exception ex)
                {
                    log("Auto-MTU notice: " + ex.Message);
                    return false;
                }
            }, ct);
        }

        public static NetworkInterface FindActiveVpnNic()
        {
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    string name = nic.Name ?? string.Empty;
                    string desc = nic.Description ?? string.Empty;

                    bool isVpn =
                        name.IndexOf("Windscribe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("IKEv2", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("WireGuard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("RAS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Windscribe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("WireGuard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("WAN Miniport (IKEv2)", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("TAP-Windows", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Wintun", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (isVpn) return nic;
                }
            }
            catch { }
            return null;
        }

        private static List<string> FindConnectedVpnInterfaceAliases()
        {
            List<string> aliases = new List<string>();
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    string name = nic.Name ?? string.Empty;
                    string desc = nic.Description ?? string.Empty;

                    bool isVpn =
                        name.IndexOf("Windscribe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("IKEv2", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("WireGuard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("RAS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Windscribe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("WireGuard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("WAN Miniport (IKEv2)", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("TAP-Windows", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Wintun", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (isVpn && !aliases.Contains(name))
                    {
                        aliases.Add(name);
                    }
                }
            }
            catch { }
            return aliases;
        }
    }

    class ServerLocation
    {
        public string RawLine { get; set; }
        public string CleanLine { get; set; }
        public string Region { get; set; }
        public string City { get; set; }
        public string Nickname { get; set; }
        public bool IsUS { get; set; }
        public bool Is10Gbps { get; set; }
        public bool IsWindscribeFavorite { get; set; }
        public List<string> Endpoints { get; set; }

        public ServerLocation()
        {
            Endpoints = new List<string>();
        }

        public string Key
        {
            get { return Region + "|" + City + "|" + Nickname; }
        }

        public string DisplayName
        {
            get { return Region + " - " + City + " - " + Nickname; }
        }

        public string[] GetConnectCandidates()
        {
            List<string> list = new List<string>();
            if (!string.IsNullOrWhiteSpace(Nickname))
                list.Add(SanitizeCliArg(Nickname));
            if (!string.IsNullOrWhiteSpace(City))
                list.Add(SanitizeCliArg(City));
            return list.Where(x => !string.IsNullOrWhiteSpace(x))
                       .Distinct(StringComparer.OrdinalIgnoreCase)
                       .ToArray();
        }

        private static string SanitizeCliArg(string raw)
        {
            return Regex.Replace(raw ?? string.Empty, @"[\r\n\t""\\&|<>^;$`]+", " ").Trim();
        }
    }

    class ProbeCandidate
    {
        public ServerLocation Location { get; set; }
        public string Protocol { get; set; }
        public string Endpoint { get; set; }
        public int ProbeRttMs { get; set; }
        public int NormalizedScoreMs { get; set; }
        public bool Reachable { get; set; }
        public bool IsSavedPriority { get; set; }
        public string Note { get; set; }

        public string PairKey
        {
            get { return Location.Key + "|" + Protocol.ToLowerInvariant(); }
        }
    }

    class CliResult
    {
        public int ExitCode { get; set; }
        public string StdOut { get; set; }
        public string StdErr { get; set; }
        public bool TimedOut { get; set; }
        public string CommandLine { get; set; }

        public string CombinedOutput
        {
            get
            {
                if (string.IsNullOrEmpty(StdErr)) return StdOut ?? string.Empty;
                if (string.IsNullOrEmpty(StdOut)) return StdErr ?? string.Empty;
                return StdOut + "\n" + StdErr;
            }
        }
    }

    class StatusInfo
    {
        public bool IsLoggedIn { get; set; }
        public bool IsConnected { get; set; }
        public string ConnectedLocation { get; set; }
        public string Protocol { get; set; }
        public string IpAddress { get; set; }
        public bool HasInternet { get; set; }
        public string Raw { get; set; }
    }

    class VaultEntry
    {
        public string ServerKey { get; set; }
        public string Protocol { get; set; }
        public int PingMs { get; set; }
        public double DownloadMbps { get; set; }
        public double UploadMbps { get; set; }
        public bool IsPinned { get; set; }
        public DateTime LastUpdatedUtc { get; set; }

        public double CompositeScore
        {
            get
            {
                double pinBoost = IsPinned ? 80.0 : 0.0;
                return DownloadMbps + (UploadMbps * 4.5) - (PingMs * 0.15) + pinBoost;
            }
        }
    }

    class SecureVault
    {
        private readonly string _vaultPath;
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("WP-DPAPI-ENTROPY-V3-GLOBAL");

        public SecureVault()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WindscribePulse");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            _vaultPath = Path.Combine(dir, "winners.vault");
        }

        public List<VaultEntry> Load()
        {
            List<VaultEntry> entries = new List<VaultEntry>();
            if (!File.Exists(_vaultPath)) return entries;

            try
            {
                byte[] blob = File.ReadAllBytes(_vaultPath);
                if (blob.Length <= 32) return entries;

                byte[] storedHash = new byte[32];
                byte[] encrypted = new byte[blob.Length - 32];
                Buffer.BlockCopy(blob, 0, storedHash, 0, 32);
                Buffer.BlockCopy(blob, 32, encrypted, 0, encrypted.Length);

                using (SHA256 sha = SHA256.Create())
                {
                    byte[] computed = sha.ComputeHash(encrypted);
                    for (int i = 0; i < 32; i++)
                    {
                        if (storedHash[i] != computed[i]) return entries;
                    }
                }

                byte[] plain = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
                string text = Encoding.UTF8.GetString(plain);
                string[] lines = text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string[] p = lines[i].Split('\t');
                    if (p.Length < 5) continue;
                    if (!ProtocolPolicy.IsAllowed(p[1])) continue;

                    int ping;
                    double downSpeed;
                    double upSpeed = 0.0;
                    bool isPinned = false;
                    long ticks;

                    if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out ping)) continue;
                    if (!double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out downSpeed)) continue;

                    if (p.Length >= 7)
                    {
                        double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out upSpeed);
                        isPinned = (p[5] == "1");
                        if (!long.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)) continue;
                    }
                    else
                    {
                        if (!long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)) continue;
                    }

                    VaultEntry ve = new VaultEntry();
                    ve.ServerKey = p[0];
                    ve.Protocol = p[1].ToLowerInvariant();
                    ve.PingMs = ping;
                    ve.DownloadMbps = downSpeed;
                    ve.UploadMbps = upSpeed;
                    ve.IsPinned = isPinned;
                    ve.LastUpdatedUtc = new DateTime(ticks, DateTimeKind.Utc);
                    entries.Add(ve);
                }
            }
            catch { }
            return entries;
        }

        public void Save(List<VaultEntry> entries)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < entries.Count; i++)
            {
                VaultEntry e = entries[i];
                if (!ProtocolPolicy.IsAllowed(e.Protocol)) continue;
                sb.Append(e.ServerKey.Replace('\t', ' ')).Append('\t')
                  .Append(e.Protocol.ToLowerInvariant()).Append('\t')
                  .Append(e.PingMs.ToString(CultureInfo.InvariantCulture)).Append('\t')
                  .Append(e.DownloadMbps.ToString("F2", CultureInfo.InvariantCulture)).Append('\t')
                  .Append(e.UploadMbps.ToString("F2", CultureInfo.InvariantCulture)).Append('\t')
                  .Append(e.IsPinned ? "1" : "0").Append('\t')
                  .Append(e.LastUpdatedUtc.Ticks.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }

            byte[] plain = Encoding.UTF8.GetBytes(sb.ToString());
            byte[] encrypted = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            byte[] hash;
            using (SHA256 sha = SHA256.Create())
            {
                hash = sha.ComputeHash(encrypted);
            }

            byte[] blob = new byte[hash.Length + encrypted.Length];
            Buffer.BlockCopy(hash, 0, blob, 0, hash.Length);
            Buffer.BlockCopy(encrypted, 0, blob, hash.Length, encrypted.Length);

            string tmp = _vaultPath + ".tmp";
            File.WriteAllBytes(tmp, blob);
            if (File.Exists(_vaultPath)) File.Delete(_vaultPath);
            File.Move(tmp, _vaultPath);
        }

        public void Clear()
        {
            if (File.Exists(_vaultPath)) File.Delete(_vaultPath);
        }
    }

    static class WindscribeEndpointHarvester
    {
        private static readonly Regex Ipv4Regex = new Regex(
            @"\b(?:(?:25[0-5]|2[0-4]\d|[01]?\d\d?)\.){3}(?:25[0-5]|2[0-4]\d|[01]?\d\d?)\b",
            RegexOptions.Compiled);

        private static readonly Regex HostRegex = new Regex(
            @"\b[a-zA-Z0-9][a-zA-Z0-9\-\.]{2,80}\.(?:windscribe\.com|totallyacdn\.com)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static void EnrichLocations(List<ServerLocation> locations, Action<string> log)
        {
            if (locations == null || locations.Count == 0) return;

            List<string> blobs = new List<string>();
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string progData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

            string[] candidateDirs = new string[]
            {
                Path.Combine(localApp, @"Windscribe\Windscribe2"),
                Path.Combine(localApp, @"Windscribe"),
                Path.Combine(progData, @"Windscribe")
            };

            for (int d = 0; d < candidateDirs.Length; d++)
            {
                string dir = candidateDirs[d];
                if (!Directory.Exists(dir)) continue;

                try
                {
                    string[] files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories);
                    for (int f = 0; f < files.Length; f++)
                    {
                        string file = files[f];
                        try
                        {
                            FileInfo fi = new FileInfo(file);
                            if (fi.Length == 0 || fi.Length > 15 * 1024 * 1024) continue;

                            using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                            {
                                byte[] data = new byte[fi.Length];
                                int read = fs.Read(data, 0, data.Length);
                                if (read > 0)
                                {
                                    char[] chars = new char[read];
                                    for (int i = 0; i < read; i++)
                                    {
                                        byte b = data[i];
                                        chars[i] = (b >= 32 && b <= 126) ? (char)b : ' ';
                                    }
                                    blobs.Add(new string(chars));
                                }
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Windscribe\Windscribe2"))
                {
                    if (key != null)
                    {
                        string[] names = key.GetValueNames();
                        for (int i = 0; i < names.Length; i++)
                        {
                            object val = key.GetValue(names[i]);
                            byte[] bytes = val as byte[];
                            if (bytes != null && bytes.Length > 0 && bytes.Length < 10 * 1024 * 1024)
                            {
                                char[] chars = new char[bytes.Length];
                                for (int c = 0; c < bytes.Length; c++)
                                {
                                    byte b = bytes[c];
                                    chars[c] = (b >= 32 && b <= 126) ? (char)b : ' ';
                                }
                                blobs.Add(new string(chars));
                            }
                            else if (val is string)
                            {
                                blobs.Add((string)val);
                            }
                        }
                    }
                }
            }
            catch { }

            int totalEndpoints = 0;
            for (int b = 0; b < blobs.Count; b++)
            {
                string text = blobs[b];
                if (string.IsNullOrEmpty(text)) continue;

                for (int i = 0; i < locations.Count; i++)
                {
                    ServerLocation loc = locations[i];
                    string[] needles = new string[] { loc.Nickname, loc.City };
                    for (int n = 0; n < needles.Length; n++)
                    {
                        string needle = needles[n];
                        if (string.IsNullOrWhiteSpace(needle) || needle.Length < 3) continue;

                        int pos = 0;
                        while ((pos = text.IndexOf(needle, pos, StringComparison.OrdinalIgnoreCase)) >= 0)
                        {
                            int start = Math.Max(0, pos - 240);
                            int len = Math.Min(text.Length - start, 520);
                            string window = text.Substring(start, len);

                            MatchCollection ipMatches = Ipv4Regex.Matches(window);
                            for (int m = 0; m < ipMatches.Count; m++)
                            {
                                string ip = ipMatches[m].Value;
                                if (IsPublicServerIp(ip) && !loc.Endpoints.Contains(ip))
                                {
                                    loc.Endpoints.Add(ip);
                                    totalEndpoints++;
                                }
                            }

                            MatchCollection hostMatches = HostRegex.Matches(window);
                            for (int m = 0; m < hostMatches.Count; m++)
                            {
                                string host = hostMatches[m].Value.ToLowerInvariant();
                                if (!host.StartsWith("api.") && !host.StartsWith("assets.") && !loc.Endpoints.Contains(host))
                                {
                                    loc.Endpoints.Add(host);
                                    totalEndpoints++;
                                }
                            }

                            pos += needle.Length;
                        }
                    }
                }
            }

            int mappedServers = locations.Count(x => x.Endpoints.Count > 0);
            int mappedUs = locations.Count(x => x.IsUS && x.Endpoints.Count > 0);
            log(string.Format("Endpoint Harvester: mapped {0}/{1} total servers ({2}/{3} US, {4} endpoints).",
                mappedServers, locations.Count, mappedUs, locations.Count(x => x.IsUS), totalEndpoints));
        }

        private static bool IsPublicServerIp(string ip)
        {
            IPAddress addr;
            if (!IPAddress.TryParse(ip, out addr)) return false;
            byte[] b = addr.GetAddressBytes();
            if (b.Length != 4) return false;
            if (b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] >= 224) return false;
            if (b[0] == 169 && b[1] == 254) return false;
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return false;
            if (b[0] == 192 && b[1] == 168) return false;
            if (ip == "1.1.1.1" || ip == "1.0.0.1" || ip == "8.8.8.8" || ip == "8.8.4.4" || ip == "9.9.9.9") return false;
            return true;
        }
    }

    static class ParallelProtocolProber
    {
        private static readonly ConcurrentDictionary<string, IPAddress> DnsCache =
            new ConcurrentDictionary<string, IPAddress>(StringComparer.OrdinalIgnoreCase);

        public static async Task<List<ProbeCandidate>> ProbeAllAsync(
            List<ServerLocation> servers,
            List<string> protocols,
            bool applyUsRegionBonus,
            Action<ProbeCandidate> onResult,
            CancellationToken ct)
        {
            List<ProbeCandidate> jobs = new List<ProbeCandidate>();
            for (int s = 0; s < servers.Count; s++)
            {
                ServerLocation loc = servers[s];
                string[] eps = loc.Endpoints.Take(3).ToArray();
                for (int p = 0; p < protocols.Count; p++)
                {
                    string proto = protocols[p];
                    if (!ProtocolPolicy.IsAllowed(proto)) continue;

                    ProbeCandidate cand = new ProbeCandidate();
                    cand.Location = loc;
                    cand.Protocol = proto;
                    cand.Endpoint = eps.Length > 0 ? eps[0] : null;
                    cand.ProbeRttMs = -1;
                    cand.NormalizedScoreMs = int.MaxValue;
                    cand.Reachable = false;
                    cand.Note = eps.Length == 0 ? "No IP" : "Queued";
                    jobs.Add(cand);
                }
            }

            SemaphoreSlim gate = new SemaphoreSlim(220, 220);
            List<Task> tasks = new List<Task>(jobs.Count);

            for (int i = 0; i < jobs.Count; i++)
            {
                ProbeCandidate job = jobs[i];
                string[] candidateEndpoints = job.Location.Endpoints.Take(3).ToArray();
                if (candidateEndpoints.Length == 0)
                {
                    if (onResult != null) onResult(job);
                    continue;
                }

                tasks.Add(Task.Run(async () =>
                {
                    await gate.WaitAsync(ct);
                    try
                    {
                        ct.ThrowIfCancellationRequested();
                        int bestRtt = -1;
                        string bestEp = candidateEndpoints[0];

                        List<Task<Tuple<string, int>>> epTasks = new List<Task<Tuple<string, int>>>();
                        for (int e = 0; e < candidateEndpoints.Length; e++)
                        {
                            string epStr = candidateEndpoints[e];
                            epTasks.Add(Task.Run(async () =>
                            {
                                IPAddress ip = await ResolveEndpointAsync(epStr);
                                if (ip == null) return Tuple.Create(epStr, -1);
                                int rtt = await ProbeProtocolEndpointAsync(ip, epStr, job.Protocol, ct);
                                return Tuple.Create(epStr, rtt);
                            }, ct));
                        }

                        Tuple<string, int>[] epResults = await Task.WhenAll(epTasks.ToArray());
                        for (int r = 0; r < epResults.Length; r++)
                        {
                            if (epResults[r].Item2 > 0 && (bestRtt < 0 || epResults[r].Item2 < bestRtt))
                            {
                                bestRtt = epResults[r].Item2;
                                bestEp = epResults[r].Item1;
                            }
                        }

                        job.Endpoint = bestEp;
                        if (bestRtt > 0)
                        {
                            job.Reachable = true;
                            job.ProbeRttMs = bestRtt;
                            int divisor = IsTwoRttProtocol(job.Protocol) ? 2 : 1;
                            int baseScore = Math.Max(1, bestRtt / divisor);
                            int regionBonus = 0;
                            if (applyUsRegionBonus)
                            {
                                regionBonus = job.Location.Region.Equals("US East", StringComparison.OrdinalIgnoreCase) ? 25 :
                                              (job.Location.Region.Equals("US Central", StringComparison.OrdinalIgnoreCase) ? 15 : 0);
                            }
                            int favBonus = job.Location.IsWindscribeFavorite ? 20 : 0;
                            job.NormalizedScoreMs = Math.Max(1, baseScore - (job.Location.Is10Gbps ? 15 : 0) - regionBonus - favBonus);
                            job.Note = string.Format("{0} ms", bestRtt);
                        }
                        else
                        {
                            job.Reachable = false;
                            job.ProbeRttMs = -1;
                            job.Note = "Blocked";
                        }

                        if (onResult != null) onResult(job);
                    }
                    catch (OperationCanceledException) { }
                    catch
                    {
                        job.Note = "Err";
                        if (onResult != null) onResult(job);
                    }
                    finally
                    {
                        gate.Release();
                    }
                }, ct));
            }

            await Task.WhenAll(tasks.ToArray());
            return jobs;
        }

        private static bool IsTwoRttProtocol(string proto)
        {
            return proto == "wstunnel" || proto == "stealth" || proto == "tcp";
        }

        private static async Task<IPAddress> ResolveEndpointAsync(string endpoint)
        {
            IPAddress direct;
            if (IPAddress.TryParse(endpoint, out direct)) return direct;

            IPAddress cached;
            if (DnsCache.TryGetValue(endpoint, out cached)) return cached;

            try
            {
                IPAddress[] addrs = await Dns.GetHostAddressesAsync(endpoint);
                IPAddress v4 = addrs.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
                if (v4 != null)
                {
                    DnsCache[endpoint] = v4;
                    return v4;
                }
            }
            catch { }
            return null;
        }

        private static async Task<int> ProbeProtocolEndpointAsync(IPAddress ip, string hostOrIp, string protocol, CancellationToken ct)
        {
            string p = ProtocolPolicy.NormalizeOrThrow(protocol);
            string sniHost = hostOrIp.Contains(".") && !char.IsDigit(hostOrIp[0]) ? hostOrIp : "www.cloudflare.com";

            if (p == "ikev2")
                return await ProbeIkev2Async(ip, 500, 950, ct);
            if (p == "wireguard")
            {
                int r51820 = await ProbeWireGuardUdpAsync(ip, 51820, 950, ct);
                if (r51820 > 0) return r51820;
                int r443 = await ProbeWireGuardUdpAsync(ip, 443, 950, ct);
                if (r443 > 0) return r443;
                return await ProbeWireGuardUdpAsync(ip, 1194, 950, ct);
            }
            if (p == "wstunnel")
                return await ProbeTlsSniAsync(ip, 443, sniHost, 1050, ct);
            if (p == "stealth")
            {
                int r443 = await ProbeTlsSniAsync(ip, 443, sniHost, 950, ct);
                if (r443 > 0) return r443;
                return await ProbeTlsSniAsync(ip, 8443, sniHost, 950, ct);
            }
            if (p == "tcp")
            {
                int r443 = await ProbeOpenVpnTcpAsync(ip, 443, 950, ct);
                if (r443 > 0) return r443;
                return await ProbeOpenVpnTcpAsync(ip, 1194, 950, ct);
            }
            if (p == "udp")
            {
                int r443 = await ProbeOpenVpnUdpAsync(ip, 443, 950, ct);
                if (r443 > 0) return r443;
                return await ProbeOpenVpnUdpAsync(ip, 1194, 950, ct);
            }
            return -1;
        }

        private static async Task<int> ProbeWireGuardUdpAsync(IPAddress ip, int port, int timeoutMs, CancellationToken ct)
        {
            using (UdpClient udp = new UdpClient(AddressFamily.InterNetwork))
            {
                byte[] pkt = new byte[148];
                pkt[0] = 0x01;
                Random rng = new Random(Guid.NewGuid().GetHashCode());
                for (int i = 4; i < 40; i++) pkt[i] = (byte)rng.Next(1, 255);

                IPEndPoint ep = new IPEndPoint(ip, port);
                Stopwatch sw = Stopwatch.StartNew();
                await udp.SendAsync(pkt, pkt.Length, ep);

                Task<UdpReceiveResult> recvTask = udp.ReceiveAsync();
                Task delayTask = Task.Delay(timeoutMs, ct);
                if (await Task.WhenAny(recvTask, delayTask) != recvTask)
                    return -1;

                UdpReceiveResult res = await recvTask;
                sw.Stop();
                if (res.Buffer != null && res.Buffer.Length >= 32 && (res.Buffer[0] == 0x02 || res.Buffer[0] == 0x03))
                    return Math.Max(1, (int)sw.ElapsedMilliseconds);
                return -1;
            }
        }

        private static async Task<int> ProbeIkev2Async(IPAddress ip, int port, int timeoutMs, CancellationToken ct)
        {
            using (UdpClient udp = new UdpClient(AddressFamily.InterNetwork))
            {
                byte[] pkt = BuildIkeSaInitPacket();
                IPEndPoint ep = new IPEndPoint(ip, port);

                Stopwatch sw = Stopwatch.StartNew();
                await udp.SendAsync(pkt, pkt.Length, ep);

                Task<UdpReceiveResult> recvTask = udp.ReceiveAsync();
                Task delayTask = Task.Delay(timeoutMs, ct);
                if (await Task.WhenAny(recvTask, delayTask) != recvTask) return -1;

                UdpReceiveResult res = await recvTask;
                sw.Stop();
                if (res.Buffer != null && res.Buffer.Length >= 28 && res.Buffer[17] == 0x20)
                    return Math.Max(1, (int)sw.ElapsedMilliseconds);
                return -1;
            }
        }

        private static byte[] BuildIkeSaInitPacket()
        {
            byte[] pkt = new byte[68];
            Random rng = new Random(Guid.NewGuid().GetHashCode());
            for (int i = 0; i < 8; i++) pkt[i] = (byte)rng.Next(1, 255);
            pkt[16] = 33; pkt[17] = 0x20; pkt[18] = 34; pkt[19] = 0x08; pkt[27] = 68;
            pkt[28] = 0; pkt[31] = 40;
            pkt[32] = 0; pkt[35] = 36; pkt[36] = 1; pkt[37] = 1; pkt[38] = 0; pkt[39] = 3;
            pkt[40] = 3; pkt[43] = 12; pkt[44] = 1; pkt[47] = 12;
            pkt[48] = 0x80; pkt[49] = 14; pkt[50] = 0x01; pkt[51] = 0x00;
            pkt[52] = 3; pkt[55] = 8; pkt[56] = 2; pkt[59] = 5;
            pkt[60] = 0; pkt[63] = 8; pkt[64] = 4; pkt[67] = 14;
            return pkt;
        }

        private static async Task<int> ProbeTlsSniAsync(IPAddress ip, int port, string sniHost, int timeoutMs, CancellationToken ct)
        {
            using (TcpClient tcp = new TcpClient(AddressFamily.InterNetwork))
            {
                tcp.NoDelay = true;
                Stopwatch sw = Stopwatch.StartNew();
                Task connectTask = tcp.ConnectAsync(ip, port);
                Task delayTask = Task.Delay(timeoutMs, ct);
                if (await Task.WhenAny(connectTask, delayTask) != connectTask || !tcp.Connected)
                    return -1;

                NetworkStream ns = tcp.GetStream();
                byte[] hello = BuildTlsClientHelloWithSni(sniHost);
                await ns.WriteAsync(hello, 0, hello.Length, ct);

                byte[] resp = new byte[8];
                Task<int> readTask = ns.ReadAsync(resp, 0, resp.Length, ct);
                Task readDelay = Task.Delay(timeoutMs, ct);
                if (await Task.WhenAny(readTask, readDelay) != readTask)
                    return -1;

                int n = await readTask;
                sw.Stop();
                if (n >= 5 && (resp[0] == 0x16 || resp[0] == 0x15) && resp[1] == 0x03)
                    return Math.Max(1, (int)sw.ElapsedMilliseconds);
                return -1;
            }
        }

        private static byte[] BuildTlsClientHelloWithSni(string host)
        {
            byte[] hostBytes = Encoding.ASCII.GetBytes(host);
            int sniNameLen = hostBytes.Length;
            int sniListLen = sniNameLen + 3;
            int sniExtLen = sniListLen + 2;
            int totalExtLen = sniExtLen + 4;
            int helloBodyLen = 43 + totalExtLen;
            int recordLen = 4 + helloBodyLen;

            MemoryStream ms = new MemoryStream(5 + recordLen);
            ms.WriteByte(0x16); ms.WriteByte(0x03); ms.WriteByte(0x01);
            ms.WriteByte((byte)((recordLen >> 8) & 0xFF)); ms.WriteByte((byte)(recordLen & 0xFF));
            ms.WriteByte(0x01); ms.WriteByte(0x00);
            ms.WriteByte((byte)((helloBodyLen >> 8) & 0xFF)); ms.WriteByte((byte)(helloBodyLen & 0xFF));
            ms.WriteByte(0x03); ms.WriteByte(0x03);

            byte[] rnd = new byte[32];
            new Random(Guid.NewGuid().GetHashCode()).NextBytes(rnd);
            ms.Write(rnd, 0, 32);

            ms.WriteByte(0x00);
            ms.WriteByte(0x00); ms.WriteByte(0x02); ms.WriteByte(0xC0); ms.WriteByte(0x2F);
            ms.WriteByte(0x01); ms.WriteByte(0x00);
            ms.WriteByte((byte)((totalExtLen >> 8) & 0xFF)); ms.WriteByte((byte)(totalExtLen & 0xFF));
            ms.WriteByte(0x00); ms.WriteByte(0x00);
            ms.WriteByte((byte)((sniExtLen >> 8) & 0xFF)); ms.WriteByte((byte)(sniExtLen & 0xFF));
            ms.WriteByte((byte)((sniListLen >> 8) & 0xFF)); ms.WriteByte((byte)(sniListLen & 0xFF));
            ms.WriteByte(0x00);
            ms.WriteByte((byte)((sniNameLen >> 8) & 0xFF)); ms.WriteByte((byte)(sniNameLen & 0xFF));
            ms.Write(hostBytes, 0, sniNameLen);
            return ms.ToArray();
        }

        private static async Task<int> ProbeOpenVpnTcpAsync(IPAddress ip, int port, int timeoutMs, CancellationToken ct)
        {
            using (TcpClient tcp = new TcpClient(AddressFamily.InterNetwork))
            {
                tcp.NoDelay = true;
                Stopwatch sw = Stopwatch.StartNew();
                Task connectTask = tcp.ConnectAsync(ip, port);
                Task delayTask = Task.Delay(timeoutMs, ct);
                if (await Task.WhenAny(connectTask, delayTask) != connectTask || !tcp.Connected)
                    return -1;

                NetworkStream ns = tcp.GetStream();
                byte[] pkt = new byte[16];
                pkt[0] = 0x00; pkt[1] = 0x0E; pkt[2] = 0x38;
                Random rng = new Random(Guid.NewGuid().GetHashCode());
                for (int i = 3; i < 11; i++) pkt[i] = (byte)rng.Next(1, 255);

                await ns.WriteAsync(pkt, 0, pkt.Length, ct);

                byte[] resp = new byte[8];
                Task<int> readTask = ns.ReadAsync(resp, 0, resp.Length, ct);
                Task readDelay = Task.Delay(timeoutMs, ct);
                if (await Task.WhenAny(readTask, readDelay) != readTask)
                    return -1;

                int n = await readTask;
                sw.Stop();
                if (n >= 3 && ((resp[2] & 0xF8) == 0x40 || resp[0] == 0x16))
                    return Math.Max(1, (int)sw.ElapsedMilliseconds);
                return -1;
            }
        }

        private static async Task<int> ProbeOpenVpnUdpAsync(IPAddress ip, int port, int timeoutMs, CancellationToken ct)
        {
            using (UdpClient udp = new UdpClient(AddressFamily.InterNetwork))
            {
                byte[] pkt = new byte[14];
                pkt[0] = 0x38;
                Random rng = new Random(Guid.NewGuid().GetHashCode());
                for (int i = 1; i < 9; i++) pkt[i] = (byte)rng.Next(1, 255);

                IPEndPoint ep = new IPEndPoint(ip, port);
                Stopwatch sw = Stopwatch.StartNew();
                await udp.SendAsync(pkt, pkt.Length, ep);

                Task<UdpReceiveResult> recvTask = udp.ReceiveAsync();
                Task delayTask = Task.Delay(timeoutMs, ct);
                if (await Task.WhenAny(recvTask, delayTask) != recvTask)
                    return -1;

                UdpReceiveResult res = await recvTask;
                sw.Stop();
                if (res.Buffer != null && res.Buffer.Length >= 9 && (res.Buffer[0] & 0xF8) == 0x40)
                    return Math.Max(1, (int)sw.ElapsedMilliseconds);
                return -1;
            }
        }
    }

    class WindscribeCliClient
    {
        private static readonly Regex AnsiRegex = new Regex(@"\x1B\[[0-9;]*[A-Za-z]", RegexOptions.Compiled);
        private static readonly Regex GbpsRegex = new Regex(@"\s*\(\s*\d+\s*Gbps\s*\)\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public string CliPath { get; private set; }

        public WindscribeCliClient()
        {
            CliPath = FindCliPath();
        }

        private static string FindCliPath()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string[] candidates = new string[]
            {
                Path.Combine(pf, @"Windscribe\windscribe-cli.exe"),
                Path.Combine(pfx86, @"Windscribe\windscribe-cli.exe")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (!string.IsNullOrEmpty(candidates[i]) && File.Exists(candidates[i]))
                    return candidates[i];
            }
            return candidates[0];
        }

        public async Task<CliResult> RunAsync(string arguments, int timeoutMs, CancellationToken ct)
        {
            return await Task.Run(() => RunSync(arguments, timeoutMs, ct), ct);
        }

        private CliResult RunSync(string arguments, int timeoutMs, CancellationToken ct)
        {
            CliResult res = new CliResult();
            res.CommandLine = "windscribe-cli " + arguments;

            if (!File.Exists(CliPath))
            {
                res.ExitCode = -2;
                res.StdErr = "CLI executable not found at: " + CliPath;
                return res;
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = CliPath;
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;

            StringBuilder outSb = new StringBuilder();
            StringBuilder errSb = new StringBuilder();

            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.OutputDataReceived += (s, e) =>
                {
                    if (e.Data != null)
                    {
                        lock (outSb) { outSb.AppendLine(e.Data); }
                    }
                };
                p.ErrorDataReceived += (s, e) =>
                {
                    if (e.Data != null)
                    {
                        lock (errSb) { errSb.AppendLine(e.Data); }
                    }
                };

                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();

                Stopwatch sw = Stopwatch.StartNew();
                while (!p.WaitForExit(100))
                {
                    if (ct.IsCancellationRequested || sw.ElapsedMilliseconds >= timeoutMs)
                    {
                        res.TimedOut = !ct.IsCancellationRequested;
                        try { if (!p.HasExited) p.Kill(); } catch { }
                        break;
                    }
                }

                if (!res.TimedOut && !ct.IsCancellationRequested)
                {
                    p.WaitForExit();
                    res.ExitCode = p.ExitCode;
                }
                else
                {
                    res.ExitCode = -1;
                }
            }

            lock (outSb) { res.StdOut = AnsiRegex.Replace(outSb.ToString(), string.Empty).Trim(); }
            lock (errSb) { res.StdErr = AnsiRegex.Replace(errSb.ToString(), string.Empty).Trim(); }
            return res;
        }

        public List<ServerLocation> ParseLocations(string rawOutput)
        {
            List<ServerLocation> result = new List<ServerLocation>();
            if (string.IsNullOrWhiteSpace(rawOutput)) return result;

            string[] lines = rawOutput.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (line.StartsWith("Best Location", StringComparison.OrdinalIgnoreCase)) continue;
                if (line.IndexOf(" - ", StringComparison.Ordinal) < 0) continue;

                bool is10g = GbpsRegex.IsMatch(line);
                string clean = GbpsRegex.Replace(line, string.Empty).Trim();

                string[] parts = clean.Split(new string[] { " - " }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;

                ServerLocation loc = new ServerLocation();
                loc.RawLine = line;
                loc.CleanLine = clean;
                loc.Is10Gbps = is10g;
                loc.Region = parts[0].Trim();
                loc.City = parts[1].Trim();
                loc.Nickname = (parts.Length >= 3)
                    ? string.Join(" - ", parts.Skip(2).ToArray()).Trim()
                    : loc.City;

                loc.IsUS = loc.Region.StartsWith("US ", StringComparison.OrdinalIgnoreCase)
                    || loc.Region.Equals("US", StringComparison.OrdinalIgnoreCase)
                    || loc.Region.IndexOf("United States", StringComparison.OrdinalIgnoreCase) >= 0;

                result.Add(loc);
            }
            return result;
        }

        public StatusInfo ParseStatus(string rawOutput)
        {
            StatusInfo info = new StatusInfo();
            info.Raw = rawOutput ?? string.Empty;
            if (string.IsNullOrWhiteSpace(rawOutput)) return info;

            string[] lines = rawOutput.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int idx = line.IndexOf(':');
                if (idx <= 0) continue;

                string key = line.Substring(0, idx).Trim().ToLowerInvariant();
                string val = line.Substring(idx + 1).Trim();

                if (key == "login")
                {
                    info.IsLoggedIn = val.IndexOf("logged in", StringComparison.OrdinalIgnoreCase) >= 0
                        && val.IndexOf("not logged", StringComparison.OrdinalIgnoreCase) < 0;
                }
                else if (key == "connection")
                {
                    if (val.StartsWith("Connected to ", StringComparison.OrdinalIgnoreCase))
                    {
                        info.IsConnected = true;
                        info.ConnectedLocation = val.Substring("Connected to ".Length).Trim();
                    }
                    else if (val.StartsWith("Connected", StringComparison.OrdinalIgnoreCase))
                    {
                        info.IsConnected = true;
                        info.ConnectedLocation = val;
                    }
                    else
                    {
                        info.IsConnected = false;
                    }
                }
                else if (key == "protocol")
                {
                    info.Protocol = val;
                }
                else if (key == "ip")
                {
                    info.IpAddress = val;
                }
                else if (key == "internet")
                {
                    info.HasInternet = val.IndexOf("available", StringComparison.OrdinalIgnoreCase) >= 0
                        && val.IndexOf("unavailable", StringComparison.OrdinalIgnoreCase) < 0
                        && val.IndexOf("not available", StringComparison.OrdinalIgnoreCase) < 0;
                }
            }
            return info;
        }

        public async Task<StatusInfo> GetStatusAsync(CancellationToken ct)
        {
            CliResult r = await RunAsync("status", 5000, ct);
            return ParseStatus(r.StdOut);
        }

        public async Task<CliResult> DisconnectAsync(CancellationToken ct)
        {
            return await RunAsync("disconnect", 8000, ct);
        }

        public async Task<Tuple<bool, StatusInfo, string>> ConnectSmartAsync(
            ServerLocation loc,
            string protocol,
            int timeoutSeconds,
            Action<string> log,
            CancellationToken ct)
        {
            string safeProto = ProtocolPolicy.NormalizeOrThrow(protocol);
            string[] targets = loc.GetConnectCandidates();
            string lastError = "Connection failed";

            for (int tIdx = 0; tIdx < targets.Length; tIdx++)
            {
                ct.ThrowIfCancellationRequested();
                string target = targets[tIdx];
                string args = string.Format("connect \"{0}\" {1}", target, safeProto);

                log(string.Format("Exec: windscribe-cli {0}", args));
                CliResult r = await RunAsync(args, Math.Max(timeoutSeconds, 6) * 1000, ct);
                string combined = r.CombinedOutput;

                if (r.TimedOut)
                {
                    lastError = "Timeout (" + timeoutSeconds + "s)";
                    log("  -> " + lastError);
                    return Tuple.Create(false, (StatusInfo)null, lastError);
                }

                if (r.ExitCode != 0 &&
                    (combined.IndexOf("does not exist", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     combined.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    lastError = OneLine(combined);
                    continue;
                }

                string[] outLines = (r.StdOut ?? string.Empty).Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                string lastLine = outLines.Length > 0 ? outLines[outLines.Length - 1].Trim() : string.Empty;
                if (r.ExitCode != 0 ||
                    lastLine.Equals("Disconnected", StringComparison.OrdinalIgnoreCase) ||
                    lastLine.IndexOf("Failed", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    lastError = OneLine(combined);
                    log("  -> Failed: " + lastError);
                    return Tuple.Create(false, (StatusInfo)null, lastError);
                }

                StatusInfo st = await GetStatusAsync(ct);
                if (st.IsConnected)
                {
                    return Tuple.Create(true, st, "Connected");
                }
                else
                {
                    lastError = "CLI returned 0 but tunnel is not connected (" + OneLine(combined) + ")";
                    log("  -> " + lastError);
                }
            }

            return Tuple.Create(false, (StatusInfo)null, lastError);
        }

        private static string OneLine(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "(empty)";
            string s = text.Replace("\r", " ").Replace("\n", " | ").Trim();
            return s.Length > 180 ? s.Substring(0, 180) + "..." : s;
        }
    }

    static class NetworkBenchmark
    {
        private static readonly string[] LatencyUrls = new string[]
        {
            "https://www.gstatic.com/generate_204",
            "https://1.1.1.1/cdn-cgi/trace"
        };

        private static readonly string[] ParallelDownloadUrls = new string[]
        {
            "https://speed.cloudflare.com/__down?bytes=2500000",
            "https://speed.cloudflare.com/__down?bytes=2500000",
            "https://ash-speed.hetzner.com/10MB.bin",
            "https://proof.ovh.net/files/10Mb.dat"
        };

        private static readonly string[] ParallelUploadUrls = new string[]
        {
            "https://speed.cloudflare.com/__up",
            "https://speed.cloudflare.com/__up",
            "https://speed.cloudflare.com/__up"
        };

        public static async Task<Tuple<int, double, double, string>> MeasureAllAsync(CancellationToken ct)
        {
            int pingMs = await Task.Run(() => MeasureHttpRttMs(ct), ct);
            if (pingMs < 0)
                return Tuple.Create(-1, 0.0, 0.0, "No HTTP traffic through tunnel");

            double downMbps = await MeasureParallelDownloadMbpsAsync(ct);
            if (downMbps <= 0.0)
                return Tuple.Create(pingMs, 0.0, 0.0, "Ping OK, download failed");

            double upMbps = await MeasureParallelUploadMbpsAsync(ct);
            return Tuple.Create(pingMs, downMbps, upMbps, "OK");
        }

        private static int MeasureHttpRttMs(CancellationToken ct)
        {
            for (int u = 0; u < LatencyUrls.Length; u++)
            {
                string url = LatencyUrls[u];
                List<long> samples = new List<long>();
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        Stopwatch sw = Stopwatch.StartNew();
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                        req.Method = "GET";
                        req.Timeout = 3200;
                        req.ReadWriteTimeout = 3200;
                        req.KeepAlive = true;
                        req.Proxy = null;
                        req.UserAgent = "WindscribePulse/1.0";

                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (Stream respStream = resp.GetResponseStream())
                        {
                            byte[] buf = new byte[256];
                            if (respStream != null) respStream.Read(buf, 0, buf.Length);
                        }
                        sw.Stop();
                        samples.Add(sw.ElapsedMilliseconds);
                    }
                    catch
                    {
                        break;
                    }
                }
                if (samples.Count > 0) return (int)samples.Min();
            }
            return -1;
        }

        private static async Task<double> MeasureParallelDownloadMbpsAsync(CancellationToken ct)
        {
            long totalBytes = 0;
            Stopwatch sw = Stopwatch.StartNew();
            const int maxDurationMs = 2500;

            List<Task> workers = new List<Task>(4);
            for (int w = 0; w < 4; w++)
            {
                string url = ParallelDownloadUrls[w % ParallelDownloadUrls.Length];
                workers.Add(Task.Run(() =>
                {
                    try
                    {
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                        req.Method = "GET";
                        req.Timeout = 3000;
                        req.ReadWriteTimeout = 3000;
                        req.KeepAlive = true;
                        req.Proxy = null;
                        req.UserAgent = "WindscribePulse/1.0";

                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (Stream respStream = resp.GetResponseStream())
                        {
                            if (respStream == null) return;
                            byte[] buffer = new byte[65536];
                            long workerBytes = 0;
                            const long workerCap = 2500000;
                            int read;
                            while ((read = respStream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                Interlocked.Add(ref totalBytes, read);
                                workerBytes += read;
                                if (ct.IsCancellationRequested || sw.ElapsedMilliseconds >= maxDurationMs || workerBytes >= workerCap)
                                    break;
                            }
                        }
                    }
                    catch { }
                }, ct));
            }

            await Task.WhenAll(workers.ToArray());
            sw.Stop();

            long finalBytes = Interlocked.Read(ref totalBytes);
            if (finalBytes >= 65536 && sw.ElapsedMilliseconds > 50)
            {
                double seconds = sw.ElapsedMilliseconds / 1000.0;
                double mbps = (finalBytes * 8.0) / (seconds * 1000000.0);
                return Math.Round(mbps, 2);
            }
            return 0.0;
        }

        private static async Task<double> MeasureParallelUploadMbpsAsync(CancellationToken ct)
        {
            byte[] chunk = new byte[65536];
            new Random(42).NextBytes(chunk);

            long totalSentBytes = 0;
            Stopwatch sw = Stopwatch.StartNew();
            const int maxDurationMs = 2600;

            List<Task> workers = new List<Task>(3);
            for (int w = 0; w < 3; w++)
            {
                string url = ParallelUploadUrls[w % ParallelUploadUrls.Length];
                workers.Add(Task.Run(() =>
                {
                    try
                    {
                        while (!ct.IsCancellationRequested && sw.ElapsedMilliseconds < maxDurationMs)
                        {
                            int payloadSize = 512 * 1024;
                            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                            req.Method = "POST";
                            req.ContentType = "application/octet-stream";
                            req.ContentLength = payloadSize;
                            req.Timeout = 3200;
                            req.ReadWriteTimeout = 3200;
                            req.KeepAlive = true;
                            req.Proxy = null;
                            req.ServicePoint.Expect100Continue = false;
                            req.UserAgent = "WindscribePulse/1.0";

                            using (Stream reqStream = req.GetRequestStream())
                            {
                                int sent = 0;
                                while (sent < payloadSize)
                                {
                                    if (ct.IsCancellationRequested || sw.ElapsedMilliseconds >= maxDurationMs)
                                        break;
                                    int toWrite = Math.Min(chunk.Length, payloadSize - sent);
                                    reqStream.Write(chunk, 0, toWrite);
                                    sent += toWrite;
                                    Interlocked.Add(ref totalSentBytes, toWrite);
                                }
                            }

                            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse()) { }
                        }
                    }
                    catch { }
                }, ct));
            }

            await Task.WhenAll(workers.ToArray());
            sw.Stop();

            long finalSent = Interlocked.Read(ref totalSentBytes);
            if (finalSent >= 32768 && sw.ElapsedMilliseconds > 50)
            {
                double seconds = sw.ElapsedMilliseconds / 1000.0;
                double mbps = (finalSent * 8.0) / (seconds * 1000000.0);
                return Math.Round(mbps, 2);
            }
            return 0.0;
        }
    }

    class ScanRowData
    {
        public ServerLocation Location { get; set; }
        public string Protocol { get; set; }
        public int ProbeRttMs { get; set; }
        public int TunnelPingMs { get; set; }
        public double DownloadMbps { get; set; }
        public double UploadMbps { get; set; }
        public bool IsPinned { get; set; }
        public bool IsActiveConnected { get; set; }
        public bool IsFailed { get; set; }
        public string Status { get; set; }

        public string PairKey
        {
            get { return Location.Key + "|" + Protocol.ToLowerInvariant(); }
        }

        public double ComputeRankScore(double minUploadTarget)
        {
            double uploadPenalty = (UploadMbps > 0 && UploadMbps < minUploadTarget) ? 600.0 : 0.0;
            double pinBoost = IsPinned ? 85.0 : 0.0;
            return DownloadMbps + (UploadMbps * 4.5) - (TunnelPingMs * 0.15) + pinBoost - uploadPenalty;
        }
    }

    class HudSegmentedSelector : Control
    {
        private readonly string[] _items;
        private int _selectedIndex = 0;
        private float _animIndex = 0f;
        private int _hoverIndex = -1;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value >= 0 && value < _items.Length && _selectedIndex != value)
                {
                    _selectedIndex = value;
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                    this.Invalidate();
                }
            }
        }

        public HudSegmentedSelector(string[] items)
        {
            _items = items;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.Cursor = Cursors.Hand;
            this.Height = 36;
        }

        public void StepAnimation()
        {
            if (Math.Abs(_animIndex - _selectedIndex) > 0.005f)
            {
                _animIndex += (_selectedIndex - _animIndex) * 0.24f;
                this.Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            float segW = (float)this.Width / _items.Length;
            int idx = (int)(e.X / segW);
            if (idx < 0 || idx >= _items.Length) idx = -1;
            if (_hoverIndex != idx)
            {
                _hoverIndex = idx;
                this.Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            this.Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (!this.Enabled) return;
            float segW = (float)this.Width / _items.Length;
            int idx = (int)(e.X / segW);
            if (idx >= 0 && idx < _items.Length)
                SelectedIndex = idx;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF outer = new RectangleF(1.5f, 1.5f, this.Width - 3f, this.Height - 3f);
            using (GraphicsPath pOuter = HudTheme.RoundedRect(outer, outer.Height / 2f))
            using (SolidBrush bg = new SolidBrush(HudTheme.BgInput))
            using (Pen border = new Pen(HudTheme.BorderSubtle, 1.2f))
            {
                g.FillPath(bg, pOuter);
                g.DrawPath(border, pOuter);
            }

            float innerPad = 4f;
            float segW = (this.Width - (innerPad * 2f)) / _items.Length;
            float pillX = innerPad + (_animIndex * segW);
            RectangleF activePill = new RectangleF(pillX, innerPad, segW, this.Height - (innerPad * 2f));

            using (GraphicsPath pPill = HudTheme.RoundedRect(activePill, activePill.Height / 2f))
            using (LinearGradientBrush grad = new LinearGradientBrush(
                new PointF(activePill.Left, activePill.Top), new PointF(activePill.Right, activePill.Bottom),
                HudTheme.Azure, HudTheme.Cyan))
            {
                g.FillPath(grad, pPill);
            }

            using (Font f = new Font("Consolas", 8.0f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;

                for (int i = 0; i < _items.Length; i++)
                {
                    RectangleF cell = new RectangleF(innerPad + i * segW, 0f, segW, this.Height);
                    bool isSel = (i == _selectedIndex);
                    Color txtColor = isSel
                        ? Color.FromArgb(6, 14, 28)
                        : (_hoverIndex == i ? HudTheme.InkPrimary : HudTheme.InkMuted);

                    using (SolidBrush tb = new SolidBrush(txtColor))
                        g.DrawString(_items[i], f, tb, cell, sf);
                }
            }
        }
    }

    class HudProtocolChip : Control
    {
        private bool _checked;
        private float _animGlow;
        private bool _hovered;

        public Color AccentColor { get; set; }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    this.Invalidate();
                }
            }
        }

        public HudProtocolChip(string label, bool initialChecked, Color accent)
        {
            this.Text = label;
            _checked = initialChecked;
            _animGlow = initialChecked ? 1.0f : 0.0f;
            this.AccentColor = accent;

            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.Cursor = Cursors.Hand;
            this.Height = 36;
            this.Width = Math.Max(62, (label.Length * 7) + 32);
        }

        public void StepAnimation()
        {
            float target = _checked ? 1.0f : 0.0f;
            if (Math.Abs(_animGlow - target) > 0.01f)
            {
                _animGlow += (target - _animGlow) * 0.25f;
                this.Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            this.Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            this.Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (this.Enabled) Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF r = new RectangleF(1.5f, 1.5f, this.Width - 3f, this.Height - 3f);
            Color fill = Color.FromArgb(
                HudTheme.BgInput.R + (int)((AccentColor.R - HudTheme.BgInput.R) * _animGlow * 0.24f),
                HudTheme.BgInput.G + (int)((AccentColor.G - HudTheme.BgInput.G) * _animGlow * 0.24f),
                HudTheme.BgInput.B + (int)((AccentColor.B - HudTheme.BgInput.B) * _animGlow * 0.24f));

            Color borderCol = _checked
                ? AccentColor
                : (_hovered ? HudTheme.InkMuted : HudTheme.BorderSubtle);

            using (GraphicsPath p = HudTheme.RoundedRect(r, r.Height / 2f))
            using (SolidBrush sb = new SolidBrush(fill))
            using (Pen pen = new Pen(borderCol, _checked ? 1.4f : 1.1f))
            {
                g.FillPath(sb, p);
                g.DrawPath(pen, p);
            }

            float dotY = (this.Height - 6f) / 2.0f;
            Color dotCol = _checked ? AccentColor : HudTheme.InkDim;
            using (SolidBrush dotBrush = new SolidBrush(dotCol))
                g.FillEllipse(dotBrush, 10f, dotY, 6f, 6f);

            using (Font f = new Font("Consolas", 7.8f, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(_checked ? HudTheme.InkPrimary : HudTheme.InkMuted))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(this.Text, f, tb, new RectangleF(16f, 0f, this.Width - 20f, this.Height), sf);
            }
        }
    }

    class HudToggleSwitch : Control
    {
        private bool _checked;
        private float _knobPos;

        public Color ActiveColor { get; set; }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    this.Invalidate();
                }
            }
        }

        public HudToggleSwitch(string label, bool initialChecked, Color activeColor)
        {
            this.Text = label;
            _checked = initialChecked;
            _knobPos = initialChecked ? 1.0f : 0.0f;
            this.ActiveColor = activeColor;

            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.Cursor = Cursors.Hand;
            this.Height = 36;
            this.Width = 118;
        }

        public void StepAnimation()
        {
            float target = _checked ? 1.0f : 0.0f;
            if (Math.Abs(_knobPos - target) > 0.01f)
            {
                _knobPos += (target - _knobPos) * 0.26f;
                this.Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (this.Enabled) Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF outer = new RectangleF(1.5f, 1.5f, this.Width - 3f, this.Height - 3f);
            using (GraphicsPath op = HudTheme.RoundedRect(outer, outer.Height / 2f))
            using (SolidBrush ob = new SolidBrush(HudTheme.BgInput))
            using (Pen open = new Pen(_checked ? Color.FromArgb(110, ActiveColor.R, ActiveColor.G, ActiveColor.B) : HudTheme.BorderSubtle, 1.1f))
            {
                g.FillPath(ob, op);
                g.DrawPath(open, op);
            }

            float trackW = 32f;
            float trackH = 18f;
            float trackX = 8f;
            float trackY = (this.Height - trackH) / 2.0f;
            RectangleF track = new RectangleF(trackX, trackY, trackW, trackH);

            Color trackCol = Color.FromArgb(
                HudTheme.BgCard.R + (int)((ActiveColor.R - HudTheme.BgCard.R) * _knobPos * 0.55f),
                HudTheme.BgCard.G + (int)((ActiveColor.G - HudTheme.BgCard.G) * _knobPos * 0.55f),
                HudTheme.BgCard.B + (int)((ActiveColor.B - HudTheme.BgCard.B) * _knobPos * 0.55f));

            using (GraphicsPath tp = HudTheme.RoundedRect(track, 9f))
            using (SolidBrush tb = new SolidBrush(trackCol))
            using (Pen pen = new Pen(_checked ? ActiveColor : HudTheme.BorderSubtle, 1.1f))
            {
                g.FillPath(tb, tp);
                g.DrawPath(pen, tp);
            }

            float knobSize = 12f;
            float knobX = trackX + 3f + (_knobPos * (trackW - knobSize - 6f));
            float knobY = trackY + 3f;
            using (SolidBrush kb = new SolidBrush(_checked ? Color.White : HudTheme.InkMuted))
                g.FillEllipse(kb, knobX, knobY, knobSize, knobSize);

            using (Font f = new Font("Consolas", 8.0f, FontStyle.Bold))
            using (SolidBrush lblBrush = new SolidBrush(_checked ? HudTheme.InkPrimary : HudTheme.InkMuted))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(this.Text, f, lblBrush, new RectangleF(trackX + trackW + 6f, 0f, this.Width - (trackX + trackW + 10f), this.Height), sf);
            }
        }
    }

    class HudGlowButton : Control
    {
        public Color PrimaryColor { get; set; }
        public Color SecondaryColor { get; set; }
        public bool IsPrimaryGlow { get; set; }
        public LucideIconType IconType { get; set; }
        private float _hoverProgress = 0f;
        private bool _isHovered = false;

        public HudGlowButton()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.PrimaryColor = HudTheme.Azure;
            this.SecondaryColor = HudTheme.Cyan;
            this.ForeColor = Color.White;
            this.Font = new Font("Consolas", 8.5f, FontStyle.Bold);
            this.Cursor = Cursors.Hand;
            this.IconType = LucideIconType.None;
        }

        public void StepAnimation()
        {
            float target = (_isHovered && this.Enabled) ? 1.0f : 0.0f;
            if (Math.Abs(_hoverProgress - target) > 0.01f)
            {
                _hoverProgress += (target - _hoverProgress) * 0.25f;
                this.Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            this.Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF bounds = new RectangleF(1.5f, 1.5f, this.Width - 3f, this.Height - 3f);
            float radius = bounds.Height / 2.0f;

            using (GraphicsPath path = HudTheme.RoundedRect(bounds, radius))
            {
                if (!this.Enabled)
                {
                    using (SolidBrush disabledBg = new SolidBrush(Color.FromArgb(24, 34, 52)))
                    using (Pen disabledPen = new Pen(HudTheme.BorderSubtle, 1.1f))
                    {
                        g.FillPath(disabledBg, path);
                        g.DrawPath(disabledPen, path);
                    }
                }
                else if (IsPrimaryGlow)
                {
                    using (LinearGradientBrush grad = new LinearGradientBrush(
                        new PointF(bounds.Left, bounds.Top), new PointF(bounds.Right, bounds.Bottom),
                        PrimaryColor, SecondaryColor))
                    {
                        g.FillPath(grad, path);
                    }
                    if (_hoverProgress > 0.02f)
                    {
                        using (SolidBrush sheen = new SolidBrush(Color.FromArgb((int)(45 * _hoverProgress), 255, 255, 255)))
                            g.FillPath(sheen, path);
                    }
                }
                else
                {
                    Color fill = Color.FromArgb(
                        PrimaryColor.R + (int)((SecondaryColor.R - PrimaryColor.R) * _hoverProgress * 0.35f),
                        PrimaryColor.G + (int)((SecondaryColor.G - PrimaryColor.G) * _hoverProgress * 0.35f),
                        PrimaryColor.B + (int)((SecondaryColor.B - PrimaryColor.B) * _hoverProgress * 0.35f));

                    using (SolidBrush sb = new SolidBrush(fill))
                    using (Pen border = new Pen(_isHovered ? SecondaryColor : HudTheme.BorderSubtle, 1.2f))
                    {
                        g.FillPath(sb, path);
                        g.DrawPath(border, path);
                    }
                }
            }

            Color contentColor = !this.Enabled ? HudTheme.InkDim : (IsPrimaryGlow ? Color.FromArgb(6, 14, 28) : this.ForeColor);

            if (string.IsNullOrEmpty(this.Text) && IconType != LucideIconType.None)
            {
                float iconSz = Math.Min(15f, this.Height - 12f);
                LucideVector.Draw(g, IconType,
                    new RectangleF((this.Width - iconSz) / 2f, (this.Height - iconSz) / 2f, iconSz, iconSz),
                    contentColor, false);
                return;
            }

            RectangleF textRect = bounds;
            if (IconType != LucideIconType.None)
            {
                float iconSz = 14f;
                float iconX = 14f;
                float iconY = (this.Height - iconSz) / 2f;
                LucideVector.Draw(g, IconType, new RectangleF(iconX, iconY, iconSz, iconSz), contentColor, false);
                textRect = new RectangleF(iconX + iconSz + 4f, bounds.Y, bounds.Width - (iconX + iconSz + 10f), bounds.Height);
            }

            using (SolidBrush tb = new SolidBrush(contentColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(this.Text, this.Font, tb, textRect, sf);
            }
        }
    }

    class BrandLogoBox : Control
    {
        public BrandLogoBox()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;
            this.Size = new Size(36, 36);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            int boxSize = Math.Min(this.ClientSize.Width, this.ClientSize.Height);
            if (boxSize < 20) boxSize = 20;
            float offsetX = (this.ClientSize.Width - boxSize) / 2.0f;
            float offsetY = (this.ClientSize.Height - boxSize) / 2.0f;

            GraphicsState gState = g.Save();
            g.TranslateTransform(offsetX, offsetY);
            g.ScaleTransform(boxSize / 256.0f, boxSize / 256.0f);

            using (GraphicsPath badge = HudTheme.RoundedRect(new RectangleF(4f, 4f, 248f, 248f), 56f))
            {
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new PointF(4f, 4f), new PointF(252f, 252f),
                    Color.FromArgb(9, 25, 47), Color.FromArgb(20, 59, 112)))
                {
                    g.FillPath(bgBrush, badge);
                }

                g.SetClip(badge);
                PointF[] facet = new PointF[]
                {
                    new PointF(146f, 4f), new PointF(252f, 4f),
                    new PointF(252f, 252f), new PointF(86f, 252f)
                };
                using (LinearGradientBrush facetBrush = new LinearGradientBrush(
                    new PointF(146f, 4f), new PointF(252f, 252f),
                    Color.FromArgb(85, 37, 99, 235), Color.FromArgb(15, 14, 165, 233)))
                {
                    g.FillPolygon(facetBrush, facet);
                }
                g.ResetClip();

                using (GraphicsPath innerRim = HudTheme.RoundedRect(new RectangleF(6f, 6f, 244f, 244f), 54f))
                using (Pen borderPen = new Pen(Color.FromArgb(145, 56, 189, 248), 5f))
                {
                    g.DrawPath(borderPen, innerRim);
                }
            }

            PointF[] s1 = new PointF[] { new PointF(38f, 66f), new PointF(74f, 66f), new PointF(100f, 190f), new PointF(64f, 190f) };
            using (SolidBrush b1 = new SolidBrush(Color.White))
                g.FillPolygon(b1, s1);

            PointF[] s2 = new PointF[] { new PointF(78f, 190f), new PointF(108f, 96f), new PointF(140f, 96f), new PointF(110f, 190f) };
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(186, 230, 253)))
                g.FillPolygon(b2, s2);

            PointF[] s3 = new PointF[] { new PointF(114f, 96f), new PointF(146f, 96f), new PointF(172f, 190f), new PointF(140f, 190f) };
            using (SolidBrush b3 = new SolidBrush(Color.White))
                g.FillPolygon(b3, s3);

            PointF[] s4 = new PointF[] { new PointF(150f, 190f), new PointF(184f, 66f), new PointF(222f, 66f), new PointF(186f, 190f) };
            using (LinearGradientBrush b4 = new LinearGradientBrush(
                new PointF(150f, 190f), new PointF(222f, 66f),
                Color.FromArgb(16, 185, 129), Color.FromArgb(0, 229, 255)))
            {
                g.FillPolygon(b4, s4);
            }

            g.Restore(gState);
        }
    }

    class HudTitleBar : Control
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public HudTitleBar()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.BackColor = HudTheme.BgTitle;
            this.Height = 52;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Clicks == 1)
            {
                Form f = this.FindForm();
                if (f != null)
                {
                    ReleaseCapture();
                    SendMessage(f.Handle, 0xA1, 0x2, 0);
                }
            }
            else if (e.Button == MouseButtons.Left && e.Clicks == 2)
            {
                Form f = this.FindForm();
                if (f != null)
                {
                    f.WindowState = (f.WindowState == FormWindowState.Maximized)
                        ? FormWindowState.Normal : FormWindowState.Maximized;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush bg = new SolidBrush(HudTheme.BgTitle))
            using (Pen bottomLine = new Pen(HudTheme.BorderSubtle, 1f))
            {
                g.FillRectangle(bg, this.ClientRectangle);
                g.DrawLine(bottomLine, 0, this.Height - 1, this.Width, this.Height - 1);
            }

            using (Font fBrand = new Font("Segoe UI", 12.0f, FontStyle.Bold))
            using (SolidBrush bWhite = new SolidBrush(HudTheme.InkPrimary))
            using (StringFormat sfLeft = new StringFormat())
            {
                sfLeft.Alignment = StringAlignment.Near;
                sfLeft.LineAlignment = StringAlignment.Center;
                g.DrawString("WINDSCRIBE PULSE", fBrand, bWhite, new RectangleF(58f, 0f, 320f, this.Height), sfLeft);
            }
        }
    }

    class ConnectionCoreControl : Control
    {
        public float OuterAngle { get; set; }
        public float InnerAngle { get; set; }
        public float PulsePhase { get; set; }
        public int CoreState { get; set; }
        public string StateBadgeText { get; set; }
        public string NodeSubtitle { get; set; }
        public string ActiveRegion { get; set; }
        public float DisplayHealthPct { get; set; }

        public ConnectionCoreControl()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.BackColor = HudTheme.BgCard;
            StateBadgeText = "STANDBY // READY";
            NodeSubtitle = "AWAITING SCAN";
            ActiveRegion = "";
            DisplayHealthPct = 0f;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF card = new RectangleF(1.0f, 1.0f, this.Width - 2f, this.Height - 2f);
            using (GraphicsPath cardPath = HudTheme.RoundedRect(card, 12f))
            using (SolidBrush bg = new SolidBrush(HudTheme.BgCard))
            using (Pen border = new Pen(HudTheme.BorderSubtle, 1.1f))
            {
                g.FillPath(bg, cardPath);
                g.DrawPath(border, cardPath);
            }

            HudTheme.DrawHudBrackets(g, new RectangleF(9f, 9f, this.Width - 18f, this.Height - 18f), Color.FromArgb(90, 0, 229, 255), 10f);

            using (Font fHeader = new Font("Consolas", 8.5f, FontStyle.Bold))
            using (SolidBrush bMuted = new SolidBrush(HudTheme.InkMuted))
            {
                g.DrawString("SYSTEM CONTROL // CORE", fHeader, bMuted, 16f, 12f);
            }

            Color primaryAccent = HudTheme.Cyan;
            Color secondaryAccent = HudTheme.Violet;
            if (CoreState == 1) { primaryAccent = HudTheme.Amber; secondaryAccent = HudTheme.Cyan; }
            else if (CoreState == 2) { primaryAccent = HudTheme.Emerald; secondaryAccent = HudTheme.Cyan; }
            else if (CoreState == 3) { primaryAccent = HudTheme.Crimson; secondaryAccent = HudTheme.Violet; }

            float footerTop = this.Height - 66f;
            float ringZoneTop = 32f;
            float ringZoneHeight = Math.Max(100f, footerTop - ringZoneTop);

            float cx = this.Width / 2.0f;
            float cy = ringZoneTop + (ringZoneHeight / 2.0f);
            float maxR = Math.Min((this.Width - 48f) / 2.0f, (ringZoneHeight - 28f) / 2.0f);
            if (maxR < 40f) maxR = 40f;

            float pulseScale = 1.0f + (float)Math.Sin(PulsePhase) * 0.04f;
            float glowR = maxR * 1.16f * pulseScale;
            using (GraphicsPath glowCircle = new GraphicsPath())
            {
                glowCircle.AddEllipse(cx - glowR, cy - glowR, glowR * 2f, glowR * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(glowCircle))
                {
                    pgb.CenterColor = Color.FromArgb(42, primaryAccent.R, primaryAccent.G, primaryAccent.B);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, HudTheme.BgCard.R, HudTheme.BgCard.G, HudTheme.BgCard.B) };
                    g.FillEllipse(pgb, cx - glowR, cy - glowR, glowR * 2f, glowR * 2f);
                }
            }

            using (Pen tickPen = new Pen(Color.FromArgb(75, HudTheme.InkMuted.R, HudTheme.InkMuted.G, HudTheme.InkMuted.B), 1.2f))
            {
                for (int i = 0; i < 24; i++)
                {
                    double rad = (i * 15.0 + OuterAngle * 0.25) * Math.PI / 180.0;
                    float r1 = maxR + 5f;
                    float r2 = (i % 6 == 0) ? maxR + 11f : maxR + 8f;
                    g.DrawLine(tickPen,
                        cx + (float)Math.Cos(rad) * r1, cy + (float)Math.Sin(rad) * r1,
                        cx + (float)Math.Cos(rad) * r2, cy + (float)Math.Sin(rad) * r2);
                }
            }

            RectangleF rOuter = new RectangleF(cx - maxR, cy - maxR, maxR * 2f, maxR * 2f);
            using (Pen pOuter = new Pen(primaryAccent, 2.8f))
            {
                pOuter.StartCap = LineCap.Round;
                pOuter.EndCap = LineCap.Round;
                g.DrawArc(pOuter, rOuter, OuterAngle, 105f);
                g.DrawArc(pOuter, rOuter, OuterAngle + 150f, 75f);
                g.DrawArc(pOuter, rOuter, OuterAngle + 260f, 65f);
            }

            float midR = maxR * 0.78f;
            RectangleF rMid = new RectangleF(cx - midR, cy - midR, midR * 2f, midR * 2f);
            using (Pen pMid = new Pen(secondaryAccent, 2.2f))
            {
                pMid.DashStyle = DashStyle.Dash;
                g.DrawArc(pMid, rMid, InnerAngle, 140f);
                g.DrawArc(pMid, rMid, InnerAngle + 185f, 125f);
            }

            float inR = maxR * 0.56f;
            RectangleF rIn = new RectangleF(cx - inR, cy - inR, inR * 2f, inR * 2f);
            using (SolidBrush coreFill = new SolidBrush(Color.FromArgb(220, 9, 15, 28)))
            using (Pen pIn = new Pen(Color.FromArgb(140, primaryAccent.R, primaryAccent.G, primaryAccent.B), 1.5f))
            {
                g.FillEllipse(coreFill, rIn);
                g.DrawEllipse(pIn, rIn);
            }

            LucideVector.Draw(g, LucideIconType.ShieldCheck, new RectangleF(cx - 12f, cy - 18f, 24f, 24f), primaryAccent, CoreState == 2);

            using (Font fPct = new Font("Consolas", 7.8f, FontStyle.Bold))
            using (SolidBrush bText = new SolidBrush(HudTheme.InkPrimary))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                string pctStr = DisplayHealthPct > 0.5f
                    ? string.Format("{0:F0}% OPTIMAL", DisplayHealthPct)
                    : (CoreState == 1 ? "ACTIVE" : "READY");
                g.DrawString(pctStr, fPct, bText, new RectangleF(cx - inR, cy + 8f, inR * 2f, 16f), sf);
            }

            using (Pen sepPen = new Pen(Color.FromArgb(45, HudTheme.BorderSubtle.R, HudTheme.BorderSubtle.G, HudTheme.BorderSubtle.B), 1f))
            {
                g.DrawLine(sepPen, 22f, footerTop + 2f, this.Width - 22f, footerTop + 2f);
            }

            using (Font fState = new Font("Segoe UI", 9.0f, FontStyle.Bold))
            using (Font fSub = new Font("Consolas", 8.2f, FontStyle.Bold))
            using (SolidBrush bAccent = new SolidBrush(primaryAccent))
            using (SolidBrush bSub = new SolidBrush(HudTheme.InkPrimary))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;

                g.DrawString(StateBadgeText, fState, bAccent, new RectangleF(14f, footerTop + 9f, this.Width - 28f, 20f), sf);

                if (!string.IsNullOrEmpty(ActiveRegion))
                {
                    SizeF textSz = g.MeasureString(NodeSubtitle, fSub);
                    float flagW = 24f;
                    float flagH = 16f;
                    float totalW = Math.Min(this.Width - 28f, flagW + 7f + textSz.Width);
                    float startX = cx - totalW / 2f;
                    float subY = footerTop + 32f;
                    CountryFlagRenderer.DrawFlag(g, ActiveRegion, new RectangleF(startX, subY, flagW, flagH));
                    g.DrawString(NodeSubtitle, fSub, bSub, new RectangleF(startX + flagW + 7f, subY, totalW - flagW - 7f, 18f));
                }
                else
                {
                    g.DrawString(NodeSubtitle, fSub, bSub, new RectangleF(14f, footerTop + 32f, this.Width - 28f, 18f), sf);
                }
            }
        }
    }

    class LiveTelemetryGraph : Control
    {
        private readonly List<float> _downPoints = new List<float>();
        private readonly List<float> _upPoints = new List<float>();
        public float WavePhase { get; set; }
        public bool IsScanning { get; set; }
        public bool IsConnected { get; set; }
        public string ActiveIpText { get; set; }
        public string ActiveProtocolText { get; set; }
        public string ActiveMtuText { get; set; }
        public string PolicyText { get; set; }

        public LiveTelemetryGraph()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.BackColor = HudTheme.BgCard;

            for (int i = 0; i < 28; i++)
            {
                _downPoints.Add(0.14f);
                _upPoints.Add(0.08f);
            }

            ActiveIpText = "IP: --.--.--.--";
            ActiveProtocolText = "PROTO: IKEV2";
            ActiveMtuText = "AUTO-MTU: 1300";
            PolicyText = "6 PROTOS: ACTIVE";
        }

        public void PushSample(double downMbps, double upMbps)
        {
            float normDown = (float)Math.Max(0.06, Math.Min(0.95, downMbps / 100.0));
            if (downMbps > 100.0) normDown = (float)Math.Max(0.75, Math.Min(0.98, 0.75 + (downMbps - 100.0) / 3500.0));

            float normUp = (float)Math.Max(0.05, Math.Min(0.88, upMbps / 80.0));

            _downPoints.Add(normDown);
            if (_downPoints.Count > 28) _downPoints.RemoveAt(0);

            _upPoints.Add(normUp);
            if (_upPoints.Count > 28) _upPoints.RemoveAt(0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF card = new RectangleF(1.0f, 1.0f, this.Width - 2f, this.Height - 2f);
            using (GraphicsPath cardPath = HudTheme.RoundedRect(card, 12f))
            using (SolidBrush bg = new SolidBrush(HudTheme.BgCard))
            using (Pen border = new Pen(HudTheme.BorderSubtle, 1.1f))
            {
                g.FillPath(bg, cardPath);
                g.DrawPath(border, cardPath);
            }

            using (Font fTitle = new Font("Consolas", 8.5f, FontStyle.Bold))
            using (Font fLegend = new Font("Consolas", 8f, FontStyle.Bold))
            using (SolidBrush bMuted = new SolidBrush(HudTheme.InkMuted))
            using (SolidBrush bCyan = new SolidBrush(HudTheme.Cyan))
            using (SolidBrush bEmerald = new SolidBrush(HudTheme.Emerald))
            {
                g.DrawString("LIVE SYNC // TELEMETRY STREAM", fTitle, bMuted, 16f, 12f);

                Color dotColor = IsScanning ? HudTheme.Amber : (IsConnected ? HudTheme.Emerald : HudTheme.Cyan);
                using (SolidBrush bDot = new SolidBrush(dotColor))
                    g.FillEllipse(bDot, this.Width - 74f, 14f, 8f, 8f);
                g.DrawString("LIVE", fTitle, bCyan, this.Width - 62f, 11f);

                g.FillEllipse(bCyan, this.Width - 196f, 15f, 6f, 6f);
                g.DrawString("DOWN", fLegend, bCyan, this.Width - 186f, 11f);

                g.FillEllipse(bEmerald, this.Width - 134f, 15f, 6f, 6f);
                g.DrawString("UP", fLegend, bEmerald, this.Width - 124f, 11f);
            }

            RectangleF plot = new RectangleF(16f, 36f, this.Width - 32f, this.Height - 86f);
            if (plot.Width > 40f && plot.Height > 30f)
            {
                using (Pen gridPen = new Pen(Color.FromArgb(26, 56, 189, 248), 1f))
                {
                    for (int r = 1; r <= 3; r++)
                    {
                        float y = plot.Top + (plot.Height * r / 4.0f);
                        g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    }
                    for (int c = 1; c <= 5; c++)
                    {
                        float x = plot.Left + (plot.Width * c / 6.0f);
                        g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
                    }
                }

                DrawSmoothWave(g, plot, _downPoints, WavePhase, 1.0f, HudTheme.Cyan, 55);
                DrawSmoothWave(g, plot, _upPoints, WavePhase * 1.35f + 1.1f, 0.7f, HudTheme.Emerald, 40);
            }

            RectangleF strip = new RectangleF(14f, this.Height - 40f, this.Width - 28f, 28f);
            using (GraphicsPath stripPath = HudTheme.RoundedRect(strip, 7f))
            using (SolidBrush stripBg = new SolidBrush(HudTheme.BgCardAlt))
            using (Pen stripBorder = new Pen(HudTheme.BorderSubtle, 1f))
            {
                g.FillPath(stripBg, stripPath);
                g.DrawPath(stripBorder, stripPath);
            }

            using (Font fChip = new Font("Consolas", 8.0f, FontStyle.Bold))
            using (SolidBrush bCyan = new SolidBrush(HudTheme.Cyan))
            using (SolidBrush bEmerald = new SolidBrush(HudTheme.Emerald))
            using (SolidBrush bViolet = new SolidBrush(HudTheme.Violet))
            using (SolidBrush bInk = new SolidBrush(HudTheme.InkPrimary))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;

                float w4 = strip.Width / 4.0f;
                g.DrawString(ActiveProtocolText, fChip, bCyan, new RectangleF(strip.X, strip.Y, w4, strip.Height), sf);
                g.DrawString(ActiveMtuText, fChip, bEmerald, new RectangleF(strip.X + w4, strip.Y, w4, strip.Height), sf);
                g.DrawString(ActiveIpText, fChip, bInk, new RectangleF(strip.X + w4 * 2f, strip.Y, w4, strip.Height), sf);
                g.DrawString(PolicyText, fChip, bViolet, new RectangleF(strip.X + w4 * 3f, strip.Y, w4, strip.Height), sf);
            }
        }

        private static void DrawSmoothWave(Graphics g, RectangleF plot, List<float> samples, float phase, float rippleAmp, Color color, int fillAlpha)
        {
            int count = samples.Count;
            if (count < 2) return;

            PointF[] pts = new PointF[count];
            float stepX = plot.Width / (count - 1);

            for (int i = 0; i < count; i++)
            {
                float x = plot.Left + i * stepX;
                float ambient = (float)Math.Sin(phase + i * 0.48f) * 0.03f * rippleAmp;
                float val = Math.Max(0.04f, Math.Min(0.96f, samples[i] + ambient));
                float y = plot.Bottom - (val * plot.Height);
                pts[i] = new PointF(x, y);
            }

            using (GraphicsPath areaPath = new GraphicsPath())
            {
                areaPath.AddLine(pts[0].X, plot.Bottom, pts[0].X, pts[0].Y);
                areaPath.AddCurve(pts, 0.45f);
                areaPath.AddLine(pts[count - 1].X, pts[count - 1].Y, pts[count - 1].X, plot.Bottom);
                areaPath.CloseFigure();

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(plot.Left, plot.Top), new PointF(plot.Left, plot.Bottom),
                    Color.FromArgb(fillAlpha, color.R, color.G, color.B),
                    Color.FromArgb(0, color.R, color.G, color.B)))
                {
                    g.FillPath(fill, areaPath);
                }
            }

            using (Pen linePen = new Pen(color, 2.2f))
                g.DrawCurve(linePen, pts, 0.45f);

            PointF last = pts[count - 1];
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(70, color.R, color.G, color.B)))
            using (SolidBrush core = new SolidBrush(Color.White))
            {
                g.FillEllipse(halo, last.X - 6f, last.Y - 6f, 12f, 12f);
                g.FillEllipse(core, last.X - 2.5f, last.Y - 2.5f, 5f, 5f);
            }
        }
    }

    class PerformanceMetricsCard : Control
    {
        public float DisplayDownMbps { get; set; }
        public float DisplayUpMbps { get; set; }
        public float DisplayPingMs { get; set; }
        public int ReachablePairsCount { get; set; }
        public int SavedVaultCount { get; set; }

        public PerformanceMetricsCard()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.BackColor = HudTheme.BgCard;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF card = new RectangleF(1.0f, 1.0f, this.Width - 2f, this.Height - 2f);
            using (GraphicsPath cardPath = HudTheme.RoundedRect(card, 12f))
            using (SolidBrush bg = new SolidBrush(HudTheme.BgCard))
            using (Pen border = new Pen(HudTheme.BorderSubtle, 1.1f))
            {
                g.FillPath(bg, cardPath);
                g.DrawPath(border, cardPath);
            }

            using (Font fHeader = new Font("Consolas", 8.5f, FontStyle.Bold))
            using (SolidBrush bMuted = new SolidBrush(HudTheme.InkMuted))
            {
                g.DrawString("TELEMETRY DATA // THROUGHPUT", fHeader, bMuted, 16f, 12f);
            }

            float barWidth = this.Width - 32f;

            float downRatio = Math.Min(1.0f, DisplayDownMbps / 150.0f);
            if (DisplayDownMbps > 150f) downRatio = Math.Min(1.0f, 0.80f + (DisplayDownMbps - 150f) / 4000f);
            DrawMetricBar(g, 16f, 38f, barWidth,
                "DOWNLOAD THROUGHPUT",
                DisplayDownMbps > 0.1f ? string.Format("{0:F1} Mbps", DisplayDownMbps) : "-- Mbps",
                downRatio, HudTheme.Cyan);

            float upRatio = Math.Min(1.0f, DisplayUpMbps / 90.0f);
            DrawMetricBar(g, 16f, 84f, barWidth,
                "UPLOAD THROUGHPUT",
                DisplayUpMbps > 0.1f ? string.Format("{0:F1} Mbps", DisplayUpMbps) : "-- Mbps",
                upRatio, HudTheme.Emerald);

            float pingRatio = DisplayPingMs > 1f ? Math.Max(0.12f, Math.Min(1.0f, 1.0f - (DisplayPingMs - 120f) / 450f)) : 0f;
            Color pingColor = DisplayPingMs <= 0 ? HudTheme.Violet : (DisplayPingMs < 250f ? HudTheme.Emerald : HudTheme.Amber);
            DrawMetricBar(g, 16f, 130f, barWidth,
                "TUNNEL LATENCY (RTT)",
                DisplayPingMs > 1f ? string.Format("{0:F0} ms", DisplayPingMs) : "-- ms",
                pingRatio, pingColor);

            float halfW = (barWidth - 10f) / 2.0f;
            float miniH = 40f;
            float miniY = Math.Max(178f, this.Height - miniH - 14f);

            DrawMiniStatBox(g, 16f, miniY, halfW, miniH,
                "OPEN ROUTES", ReachablePairsCount.ToString(), HudTheme.Cyan);

            DrawMiniStatBox(g, 16f + halfW + 10f, miniY, halfW, miniH,
                "DPAPI VAULT", SavedVaultCount.ToString(), HudTheme.Violet);
        }

        private static void DrawMetricBar(Graphics g, float x, float y, float w, string label, string valText, float ratio, Color accent)
        {
            using (Font fLbl = new Font("Consolas", 8.0f, FontStyle.Bold))
            using (Font fVal = new Font("Consolas", 9.2f, FontStyle.Bold))
            using (SolidBrush bMuted = new SolidBrush(HudTheme.InkMuted))
            using (SolidBrush bAccent = new SolidBrush(accent))
            using (StringFormat sfRight = new StringFormat())
            {
                sfRight.Alignment = StringAlignment.Far;
                g.DrawString(label, fLbl, bMuted, x, y);
                g.DrawString(valText, fVal, bAccent, new RectangleF(x, y - 1f, w, 16f), sfRight);
            }

            RectangleF track = new RectangleF(x, y + 18f, w, 7f);
            using (GraphicsPath trackPath = HudTheme.RoundedRect(track, 3.5f))
            using (SolidBrush trackBg = new SolidBrush(HudTheme.BgInput))
                g.FillPath(trackBg, trackPath);

            float fillW = Math.Max(0f, w * Math.Max(0f, Math.Min(1f, ratio)));
            if (fillW > 2f)
            {
                RectangleF fillRect = new RectangleF(x, y + 18f, fillW, 7f);
                using (GraphicsPath fillPath = HudTheme.RoundedRect(fillRect, 3.5f))
                using (LinearGradientBrush grad = new LinearGradientBrush(
                    new PointF(x, y), new PointF(x + w, y),
                    Color.FromArgb(190, accent.R, accent.G, accent.B), accent))
                {
                    g.FillPath(grad, fillPath);
                }
            }
        }

        private static void DrawMiniStatBox(Graphics g, float x, float y, float w, float h, string label, string value, Color accent)
        {
            RectangleF box = new RectangleF(x, y, w, h);
            using (GraphicsPath p = HudTheme.RoundedRect(box, 8f))
            using (SolidBrush bg = new SolidBrush(HudTheme.BgCardAlt))
            using (Pen border = new Pen(HudTheme.BorderSubtle, 1f))
            {
                g.FillPath(bg, p);
                g.DrawPath(border, p);
            }

            using (Font fLbl = new Font("Consolas", 7.8f, FontStyle.Bold))
            using (Font fVal = new Font("Consolas", 10.0f, FontStyle.Bold))
            using (SolidBrush bMuted = new SolidBrush(HudTheme.InkMuted))
            using (SolidBrush bAccent = new SolidBrush(accent))
            using (StringFormat sfLeft = new StringFormat())
            using (StringFormat sfRight = new StringFormat())
            {
                sfLeft.LineAlignment = StringAlignment.Center;
                sfRight.Alignment = StringAlignment.Far;
                sfRight.LineAlignment = StringAlignment.Center;
                g.DrawString(label, fLbl, bMuted, new RectangleF(x + 10f, y, w - 36f, h), sfLeft);
                g.DrawString(value, fVal, bAccent, new RectangleF(x, y, w - 10f, h), sfRight);
            }
        }
    }

    class HudNodeMatrix : Control
    {
        private readonly List<ScanRowData> _rows = new List<ScanRowData>();
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private int _scrollOffset = 0;
        private bool _pinnedOnlyFilter = false;

        private const int HeaderHeight = 36;
        private const int RowHeight = 40;
        private const int RowGap = 6;

        public event Action<ScanRowData> ConnectRequested;
        public event Action<ScanRowData> PinToggled;

        public HudNodeMatrix()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.BackColor = HudTheme.BgCard;
            this.Cursor = Cursors.Hand;
        }

        public void ClearRows()
        {
            _rows.Clear();
            _selectedIndex = -1;
            _scrollOffset = 0;
            this.Invalidate();
        }

        public void UpsertRow(ScanRowData item)
        {
            int idx = _rows.FindIndex(x => string.Equals(x.PairKey, item.PairKey, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
                _rows[idx] = item;
            else
                _rows.Add(item);
            this.Invalidate();
        }

        public void MarkActiveConnected(string pairKey)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].IsActiveConnected = string.Equals(_rows[i].PairKey, pairKey, StringComparison.OrdinalIgnoreCase);
            }
            this.Invalidate();
        }

        private List<ScanRowData> GetVisibleRows()
        {
            if (!_pinnedOnlyFilter) return _rows;
            return _rows.Where(x => x.IsPinned || x.Location.IsWindscribeFavorite).ToList();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            List<ScanRowData> visible = GetVisibleRows();
            int totalHeight = visible.Count * (RowHeight + RowGap);
            int viewHeight = Math.Max(1, this.Height - HeaderHeight - 12);
            int maxScroll = Math.Max(0, totalHeight - viewHeight);

            _scrollOffset -= (e.Delta / 120) * (RowHeight + RowGap) * 2;
            if (_scrollOffset < 0) _scrollOffset = 0;
            if (_scrollOffset > maxScroll) _scrollOffset = maxScroll;
            this.Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTestRowIndex(e.Y);
            if (_hoverIndex != idx)
            {
                _hoverIndex = idx;
                this.Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            this.Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Y <= HeaderHeight && e.X >= this.Width - 135)
            {
                _pinnedOnlyFilter = !_pinnedOnlyFilter;
                _scrollOffset = 0;
                this.Invalidate();
                return;
            }

            List<ScanRowData> visible = GetVisibleRows();
            int idx = HitTestRowIndex(e.Y);
            if (idx >= 0 && idx < visible.Count)
            {
                _selectedIndex = idx;
                ScanRowData item = visible[idx];

                float pinBtnLeft = this.Width - 196f;
                float connBtnLeft = this.Width - 154f;
                if (e.X >= pinBtnLeft && e.X < connBtnLeft)
                {
                    if (PinToggled != null) PinToggled(item);
                }
                else if (e.X >= connBtnLeft && e.X <= this.Width - 16f)
                {
                    if (ConnectRequested != null) ConnectRequested(item);
                }
                this.Invalidate();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            List<ScanRowData> visible = GetVisibleRows();
            int idx = HitTestRowIndex(e.Y);
            if (idx >= 0 && idx < visible.Count)
            {
                if (ConnectRequested != null) ConnectRequested(visible[idx]);
            }
        }

        private int HitTestRowIndex(int mouseY)
        {
            if (mouseY <= HeaderHeight + 6) return -1;
            int relY = (mouseY - HeaderHeight - 6) + _scrollOffset;
            int stride = RowHeight + RowGap;
            int idx = relY / stride;
            int offsetInRow = relY % stride;
            if (offsetInRow > RowHeight) return -1;
            return idx;
        }

        private static Color GetProtocolColor(string proto)
        {
            string p = (proto ?? "").ToLowerInvariant();
            if (p == "wireguard") return HudTheme.Emerald;
            if (p == "wstunnel" || p == "stealth") return HudTheme.Violet;
            if (p == "tcp" || p == "udp") return HudTheme.Azure;
            return HudTheme.Cyan;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF outer = new RectangleF(1.0f, 1.0f, this.Width - 2f, this.Height - 2f);
            using (GraphicsPath pOuter = HudTheme.RoundedRect(outer, 12f))
            using (SolidBrush bg = new SolidBrush(HudTheme.BgCard))
            using (Pen border = new Pen(HudTheme.BorderSubtle, 1.1f))
            {
                g.FillPath(bg, pOuter);
                g.DrawPath(border, pOuter);
            }

            using (SolidBrush hdrBg = new SolidBrush(HudTheme.BgCardAlt))
            using (Pen hdrLine = new Pen(HudTheme.BorderSubtle, 1f))
            {
                g.FillRectangle(hdrBg, 2f, 2f, this.Width - 4f, HeaderHeight - 1f);
                g.DrawLine(hdrLine, 2f, HeaderHeight, this.Width - 2f, HeaderHeight);
            }

            float usableW = this.Width - 216f;
            float colNode = 22f;
            float colProto = Math.Max(315f, usableW * 0.34f);
            float colProbe = colProto + Math.Max(104f, usableW * 0.12f);
            float colPing = colProbe + Math.Max(84f, usableW * 0.10f);
            float colDown = colPing + Math.Max(88f, usableW * 0.11f);
            float colUp = colDown + Math.Max(114f, usableW * 0.14f);

            using (Font fHdr = new Font("Consolas", 8.2f, FontStyle.Bold))
            using (SolidBrush bCyan = new SolidBrush(HudTheme.Cyan))
            using (SolidBrush bMuted = new SolidBrush(HudTheme.InkMuted))
            {
                g.DrawString("NODE LOCATION", fHdr, bCyan, colNode, 11f);
                g.DrawString("PROTOCOL", fHdr, bMuted, colProto, 11f);
                g.DrawString("PROBE", fHdr, bMuted, colProbe, 11f);
                g.DrawString("PING", fHdr, bMuted, colPing, 11f);
                g.DrawString("DOWNLOAD", fHdr, bMuted, colDown, 11f);
                g.DrawString("UPLOAD", fHdr, bMuted, colUp, 11f);
            }

            RectangleF filterPill = new RectangleF(this.Width - 134f, 6f, 120f, 24f);
            using (GraphicsPath fp = HudTheme.RoundedRect(filterPill, 12f))
            using (SolidBrush fBg = new SolidBrush(_pinnedOnlyFilter ? Color.FromArgb(40, 245, 158, 11) : HudTheme.BgInput))
            using (Pen fPen = new Pen(_pinnedOnlyFilter ? HudTheme.Amber : HudTheme.BorderSubtle, 1f))
            {
                g.FillPath(fBg, fp);
                g.DrawPath(fPen, fp);
            }
            using (Font fFlt = new Font("Consolas", 7.8f, FontStyle.Bold))
            using (SolidBrush fTxt = new SolidBrush(_pinnedOnlyFilter ? HudTheme.Amber : HudTheme.InkMuted))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(_pinnedOnlyFilter ? "PINNED ONLY" : "ALL NODES", fFlt, fTxt, filterPill, sf);
            }

            List<ScanRowData> visible = GetVisibleRows();
            if (visible.Count == 0)
            {
                using (Font fEmpty = new Font("Consolas", 9.5f, FontStyle.Bold))
                using (Font fSub = new Font("Segoe UI", 8.8f))
                using (SolidBrush bDim = new SolidBrush(HudTheme.InkMuted))
                using (SolidBrush bSub = new SolidBrush(HudTheme.InkDim))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    float midY = HeaderHeight + (this.Height - HeaderHeight) / 2.0f - 18f;
                    g.DrawString("NO ACTIVE NODES IN MATRIX", fEmpty, bDim, new RectangleF(0, midY, this.Width, 22f), sf);
                    g.DrawString("Click SCAN & CONNECT above to probe all servers simultaneously.", fSub, bSub, new RectangleF(0, midY + 24f, this.Width, 20f), sf);
                }
                return;
            }

            g.SetClip(new RectangleF(4f, HeaderHeight + 2f, this.Width - 8f, this.Height - HeaderHeight - 6f));

            int stride = RowHeight + RowGap;
            int firstIdx = Math.Max(0, _scrollOffset / stride);
            int lastIdx = Math.Min(visible.Count - 1, (_scrollOffset + this.Height) / stride + 1);

            for (int i = firstIdx; i <= lastIdx; i++)
            {
                ScanRowData item = visible[i];
                float y = HeaderHeight + 6f + (i * stride) - _scrollOffset;
                RectangleF rowRect = new RectangleF(10f, y, this.Width - 24f, RowHeight);

                bool isSel = (i == _selectedIndex);
                bool isHov = (i == _hoverIndex);

                Color rowBg = item.IsActiveConnected
                    ? Color.FromArgb(12, 42, 38)
                    : (isSel ? Color.FromArgb(20, 42, 76) : (isHov ? Color.FromArgb(18, 30, 52) : HudTheme.BgCardAlt));

                Color rowBorder = item.IsActiveConnected
                    ? HudTheme.Emerald
                    : (isSel ? HudTheme.Cyan : HudTheme.BorderSubtle);

                using (GraphicsPath rp = HudTheme.RoundedRect(rowRect, 8f))
                using (SolidBrush rBrush = new SolidBrush(rowBg))
                using (Pen rPen = new Pen(rowBorder, item.IsActiveConnected ? 1.4f : 1.0f))
                {
                    g.FillPath(rBrush, rp);
                    g.DrawPath(rPen, rp);
                }

                float flagX = rowRect.X + 10f;
                float flagY = y + (RowHeight - 16f) / 2f;
                CountryFlagRenderer.DrawFlag(g, item.Location.Region, new RectangleF(flagX, flagY, 24f, 16f));

                using (Font fNode = new Font("Segoe UI", 9.0f, FontStyle.Bold))
                using (SolidBrush bName = new SolidBrush(HudTheme.InkPrimary))
                using (StringFormat sfLeft = new StringFormat())
                {
                    sfLeft.LineAlignment = StringAlignment.Center;
                    sfLeft.Trimming = StringTrimming.EllipsisCharacter;
                    sfLeft.FormatFlags = StringFormatFlags.NoWrap;

                    float textStartX = flagX + 32f;
                    float maxNameW = colProto - textStartX - (item.Location.Is10Gbps ? 48f : 10f);
                    g.DrawString(item.Location.DisplayName, fNode, bName, new RectangleF(textStartX, y, Math.Max(60f, maxNameW), RowHeight), sfLeft);

                    if (item.Location.Is10Gbps)
                    {
                        float measuredW = g.MeasureString(item.Location.DisplayName, fNode).Width;
                        float badgeX = Math.Min(colProto - 44f, textStartX + measuredW + 8f);
                        RectangleF tag10g = new RectangleF(badgeX, y + 11f, 34f, 18f);
                        using (GraphicsPath tp = HudTheme.RoundedRect(tag10g, 5f))
                        using (SolidBrush tBg = new SolidBrush(Color.FromArgb(30, 0, 229, 255)))
                        using (Font fTag = new Font("Consolas", 7.2f, FontStyle.Bold))
                        using (SolidBrush tCol = new SolidBrush(HudTheme.Cyan))
                        using (StringFormat sfC = new StringFormat())
                        {
                            sfC.Alignment = StringAlignment.Center;
                            sfC.LineAlignment = StringAlignment.Center;
                            g.FillPath(tBg, tp);
                            g.DrawString("10G", fTag, tCol, tag10g, sfC);
                        }
                    }
                }

                RectangleF protoPill = new RectangleF(colProto, y + 9f, 88f, 22f);
                Color protoCol = GetProtocolColor(item.Protocol);
                using (GraphicsPath pp = HudTheme.RoundedRect(protoPill, 11f))
                using (SolidBrush pBg = new SolidBrush(Color.FromArgb(26, protoCol.R, protoCol.G, protoCol.B)))
                using (Pen pPen = new Pen(Color.FromArgb(110, protoCol.R, protoCol.G, protoCol.B), 1f))
                using (Font fProto = new Font("Consolas", 7.6f, FontStyle.Bold))
                using (SolidBrush bProto = new SolidBrush(protoCol))
                using (StringFormat sfC = new StringFormat())
                {
                    sfC.Alignment = StringAlignment.Center;
                    sfC.LineAlignment = StringAlignment.Center;
                    g.FillPath(pBg, pp);
                    g.DrawPath(pPen, pp);
                    g.DrawString(item.Protocol.ToUpperInvariant(), fProto, bProto, protoPill, sfC);
                }

                using (Font fData = new Font("Consolas", 8.8f, FontStyle.Bold))
                using (SolidBrush bMuted = new SolidBrush(HudTheme.InkMuted))
                using (SolidBrush bPing = new SolidBrush(item.TunnelPingMs > 0 && item.TunnelPingMs < 245 ? HudTheme.Emerald : HudTheme.InkPrimary))
                using (StringFormat sfL = new StringFormat())
                {
                    sfL.LineAlignment = StringAlignment.Center;
                    string probeTxt = item.ProbeRttMs > 0 ? (item.ProbeRttMs + " ms") : "--";
                    string tunTxt = item.TunnelPingMs > 0 ? (item.TunnelPingMs + " ms") : "--";
                    g.DrawString(probeTxt, fData, bMuted, new RectangleF(colProbe, y, 78f, RowHeight), sfL);
                    g.DrawString(tunTxt, fData, bPing, new RectangleF(colPing, y, 78f, RowHeight), sfL);

                    string downTxt = item.DownloadMbps > 0 ? string.Format("{0:F1} Mbps", item.DownloadMbps) : "--";
                    string upTxt = item.UploadMbps > 0 ? string.Format("{0:F1} Mbps", item.UploadMbps) : "--";
                    using (SolidBrush bDown = new SolidBrush(item.DownloadMbps >= 15.0 ? HudTheme.Cyan : HudTheme.InkPrimary))
                    using (SolidBrush bUp = new SolidBrush(item.UploadMbps >= 8.0 ? HudTheme.Emerald : HudTheme.InkMuted))
                    {
                        g.DrawString(downTxt, fData, bDown, new RectangleF(colDown, y, 105f, RowHeight), sfL);
                        g.DrawString(upTxt, fData, bUp, new RectangleF(colUp, y, 100f, RowHeight), sfL);
                    }
                }

                RectangleF pinBtn = new RectangleF(this.Width - 196f, y + 8f, 34f, 24f);
                bool pinned = item.IsPinned || item.Location.IsWindscribeFavorite;
                using (GraphicsPath pinPath = HudTheme.RoundedRect(pinBtn, 7f))
                using (SolidBrush pinBg = new SolidBrush(pinned ? Color.FromArgb(45, 245, 158, 11) : HudTheme.BgInput))
                using (Pen pinPen = new Pen(pinned ? HudTheme.Amber : HudTheme.BorderSubtle, 1f))
                {
                    g.FillPath(pinBg, pinPath);
                    g.DrawPath(pinPen, pinPath);
                }
                LucideVector.Draw(g, LucideIconType.Star, new RectangleF(pinBtn.X + 9f, pinBtn.Y + 4f, 16f, 16f),
                    pinned ? HudTheme.Amber : HudTheme.InkDim, pinned);

                RectangleF connBtn = new RectangleF(this.Width - 154f, y + 8f, 134f, 24f);
                string btnLabel = item.IsActiveConnected ? "ACTIVE TUNNEL" : (string.IsNullOrEmpty(item.Status) ? "CONNECT" : item.Status);
                Color btnCol = item.IsActiveConnected ? HudTheme.Emerald : (item.IsFailed ? HudTheme.Crimson : HudTheme.Cyan);

                using (GraphicsPath cbPath = HudTheme.RoundedRect(connBtn, 7f))
                using (SolidBrush cbBg = new SolidBrush(Color.FromArgb(28, btnCol.R, btnCol.G, btnCol.B)))
                using (Pen cbPen = new Pen(Color.FromArgb(120, btnCol.R, btnCol.G, btnCol.B), 1f))
                using (Font fBtn = new Font("Consolas", 7.6f, FontStyle.Bold))
                using (SolidBrush bBtn = new SolidBrush(btnCol))
                using (StringFormat sfC = new StringFormat())
                {
                    sfC.Alignment = StringAlignment.Center;
                    sfC.LineAlignment = StringAlignment.Center;
                    sfC.Trimming = StringTrimming.EllipsisCharacter;
                    sfC.FormatFlags = StringFormatFlags.NoWrap;
                    g.FillPath(cbBg, cbPath);
                    g.DrawPath(cbPen, cbPath);
                    g.DrawString(btnLabel, fBtn, bBtn, connBtn, sfC);
                }
            }

            g.ResetClip();
        }
    }

    class HudLogConsole : Control
    {
        private readonly List<string> _lines = new List<string>();
        private int _scrollIndex = 0;
        private bool _autoScroll = true;
        private const int LineHeight = 17;

        public HudLogConsole()
        {
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.BackColor = Color.FromArgb(8, 13, 24);
        }

        public void AppendLine(string line)
        {
            _lines.Add(line);
            if (_lines.Count > 500)
                _lines.RemoveAt(0);

            if (_autoScroll)
            {
                int visibleLines = Math.Max(1, (this.Height - 10) / LineHeight);
                _scrollIndex = Math.Max(0, _lines.Count - visibleLines);
            }
            this.Invalidate();
        }

        public string GetAllText()
        {
            return string.Join(Environment.NewLine, _lines.ToArray());
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int visibleLines = Math.Max(1, (this.Height - 10) / LineHeight);
            int maxScroll = Math.Max(0, _lines.Count - visibleLines);
            _scrollIndex -= (e.Delta / 120) * 3;
            if (_scrollIndex < 0) _scrollIndex = 0;
            if (_scrollIndex > maxScroll) _scrollIndex = maxScroll;
            _autoScroll = (_scrollIndex >= maxScroll);
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF box = new RectangleF(1.0f, 1.0f, this.Width - 2f, this.Height - 2f);
            using (GraphicsPath p = HudTheme.RoundedRect(box, 8f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(8, 13, 24)))
            using (Pen border = new Pen(HudTheme.BorderSubtle, 1f))
            {
                g.FillPath(bg, p);
                g.DrawPath(border, p);
            }

            int visibleLines = Math.Max(1, (this.Height - 10) / LineHeight);
            int maxScroll = Math.Max(0, _lines.Count - visibleLines);
            if (_scrollIndex > maxScroll) _scrollIndex = maxScroll;

            g.SetClip(new RectangleF(6f, 4f, this.Width - 20f, this.Height - 8f));

            using (Font fLog = new Font("Consolas", 8.4f))
            using (StringFormat sf = new StringFormat())
            {
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;

                int end = Math.Min(_lines.Count, _scrollIndex + visibleLines + 1);
                for (int i = _scrollIndex; i < end; i++)
                {
                    string txt = _lines[i];
                    float y = 5f + (i - _scrollIndex) * LineHeight;

                    Color lineColor = Color.FromArgb(148, 195, 232);
                    if (txt.Contains("Auto-MTU: Calibrated") || txt.Contains("[PASS]") || txt.Contains("Connected"))
                        lineColor = HudTheme.Emerald;
                    else if (txt.Contains("STAGE ") || txt.Contains("CANDIDATE:"))
                        lineColor = HudTheme.Cyan;
                    else if (txt.Contains("Failed") || txt.Contains("error") || txt.Contains("Warning"))
                        lineColor = Color.FromArgb(244, 114, 140);

                    using (SolidBrush lb = new SolidBrush(lineColor))
                        g.DrawString(txt, fLog, lb, new RectangleF(10f, y, this.Width - 26f, LineHeight), sf);
                }
            }

            g.ResetClip();

            if (_lines.Count > visibleLines)
            {
                float trackX = this.Width - 9f;
                float trackY = 6f;
                float trackH = this.Height - 12f;
                float thumbH = Math.Max(18f, trackH * ((float)visibleLines / _lines.Count));
                float ratio = maxScroll > 0 ? ((float)_scrollIndex / maxScroll) : 0f;
                float thumbY = trackY + ratio * (trackH - thumbH);

                using (GraphicsPath thumb = HudTheme.RoundedRect(new RectangleF(trackX, thumbY, 4f, thumbH), 2f))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(120, 0, 229, 255)))
                    g.FillPath(tb, thumb);
            }
        }
    }

    class MainForm : Form
    {
        private readonly WindscribeCliClient _cli = new WindscribeCliClient();
        private readonly SecureVault _vault = new SecureVault();

        private HudTitleBar _titleBar;
        private BrandLogoBox _logoBox;
        private HudGlowButton _btnMin;
        private HudGlowButton _btnMax;
        private HudGlowButton _btnClose;

        private Panel _telemetryDeck;
        private ConnectionCoreControl _coreControl;
        private LiveTelemetryGraph _waveGraph;
        private PerformanceMetricsCard _metricsCard;

        private Panel _controlDeck;
        private Panel _controlCard;
        private HudSegmentedSelector _scopeSelector;
        private HudProtocolChip _chipIkev2;
        private HudProtocolChip _chipWireguard;
        private HudProtocolChip _chipWstunnel;
        private HudProtocolChip _chipStealth;
        private HudProtocolChip _chipTcp;
        private HudProtocolChip _chipUdp;
        private HudToggleSwitch _togAutoMtu;

        private HudGlowButton _btnStart;
        private HudGlowButton _btnStop;
        private HudGlowButton _btnDisconnect;
        private HudGlowButton _btnClearCache;

        private Panel _matrixContainer;
        private HudNodeMatrix _nodeMatrix;

        private Panel _logDrawer;
        private Panel _logHeader;
        private Label _lblLogHeader;
        private HudGlowButton _btnCopyLog;
        private HudGlowButton _btnToggleLog;
        private HudLogConsole _logConsole;
        private bool _logExpanded = true;

        private System.Windows.Forms.Timer _animTimer;
        private System.Windows.Forms.Timer _trafficTimer;
        private bool _reducedMotion = false;

        private float _targetDownMbps = 0f;
        private float _targetUpMbps = 0f;
        private float _targetPingMs = 0f;
        private float _targetHealthPct = 0f;

        private long _lastNicBytesRecv = -1;
        private long _lastNicBytesSent = -1;

        private CancellationTokenSource _cts;
        private List<ServerLocation> _allLocations = new List<ServerLocation>();
        private List<VaultEntry> _vaultEntries = new List<VaultEntry>();

        private int _detectedIspMtu = 1500;
        private bool _isScanning = false;

        public MainForm()
        {
            _reducedMotion = SystemInformation.TerminalServerSession;
            BuildHudUi();

            this.Shown += async (s, e) => await InitializeAsync();
            this.FormClosing += (s, e) =>
            {
                if (_animTimer != null) _animTimer.Stop();
                if (_trafficTimer != null) _trafficTimer.Stop();
                if (_cts != null)
                {
                    try { _cts.Cancel(); } catch { }
                }
            };
        }

        private void BuildHudUi()
        {
            this.Text = "Windscribe Pulse";
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(1220, 825);
            this.MinimumSize = new Size(1060, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = HudTheme.BgBase;
            this.ForeColor = HudTheme.InkPrimary;
            this.Font = new Font("Segoe UI", 9.5f);
            this.DoubleBuffered = true;
            this.Padding = new Padding(1);

            try
            {
                Stream icoStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("WindscribePulse.app.ico");
                if (icoStream != null)
                    this.Icon = new Icon(icoStream);
                else
                    this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            _titleBar = new HudTitleBar();
            _titleBar.Dock = DockStyle.Top;
            _titleBar.Height = 52;

            _logoBox = new BrandLogoBox();
            _logoBox.Size = new Size(36, 36);
            _logoBox.Location = new Point(14, 8);
            _titleBar.Controls.Add(_logoBox);

            _btnMin = MakeCaptionButton(LucideIconType.Minus, HudTheme.BgCardAlt, HudTheme.Cyan, 34);
            _btnMin.Click += (s, e) => this.WindowState = FormWindowState.Minimized;

            _btnMax = MakeCaptionButton(LucideIconType.Square, HudTheme.BgCardAlt, HudTheme.Cyan, 34);
            _btnMax.Click += (s, e) =>
            {
                this.WindowState = (this.WindowState == FormWindowState.Maximized)
                    ? FormWindowState.Normal : FormWindowState.Maximized;
            };

            _btnClose = MakeCaptionButton(LucideIconType.Close, HudTheme.BgCardAlt, HudTheme.Crimson, 34);
            _btnClose.Click += (s, e) => this.Close();

            _titleBar.Controls.Add(_btnMin);
            _titleBar.Controls.Add(_btnMax);
            _titleBar.Controls.Add(_btnClose);
            _titleBar.Resize += (s, e) => PositionTitleElements();
            PositionTitleElements();

            _telemetryDeck = new Panel();
            _telemetryDeck.Dock = DockStyle.Top;
            _telemetryDeck.Height = 264;
            _telemetryDeck.BackColor = HudTheme.BgBase;
            _telemetryDeck.Padding = new Padding(16, 12, 16, 8);

            _coreControl = new ConnectionCoreControl();
            _waveGraph = new LiveTelemetryGraph();
            _metricsCard = new PerformanceMetricsCard();

            _telemetryDeck.Controls.Add(_coreControl);
            _telemetryDeck.Controls.Add(_waveGraph);
            _telemetryDeck.Controls.Add(_metricsCard);
            _telemetryDeck.Resize += (s, e) => LayoutTelemetryCards();

            _controlDeck = new Panel();
            _controlDeck.Dock = DockStyle.Top;
            _controlDeck.Height = 114;
            _controlDeck.BackColor = HudTheme.BgBase;
            _controlDeck.Padding = new Padding(16, 4, 16, 8);

            _controlCard = new Panel();
            _controlCard.Dock = DockStyle.Fill;
            _controlCard.BackColor = HudTheme.BgCard;
            _controlCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(HudTheme.BorderSubtle, 1.1f))
                using (GraphicsPath gp = HudTheme.RoundedRect(new RectangleF(1.0f, 1.0f, _controlCard.Width - 2f, _controlCard.Height - 2f), 12f))
                {
                    e.Graphics.DrawPath(p, gp);
                }
                using (Pen divPen = new Pen(Color.FromArgb(45, HudTheme.BorderSubtle.R, HudTheme.BorderSubtle.G, HudTheme.BorderSubtle.B), 1f))
                {
                    e.Graphics.DrawLine(divPen, 14f, 51f, _controlCard.Width - 14f, 51f);
                }
                using (Pen vDiv = new Pen(Color.FromArgb(65, HudTheme.BorderSubtle.R, HudTheme.BorderSubtle.G, HudTheme.BorderSubtle.B), 1f))
                {
                    e.Graphics.DrawLine(vDiv, 292f, 12f, 292f, 40f);
                }
            };

            _scopeSelector = new HudSegmentedSelector(new string[] { "US PRIORITY", "NEAREST", "WORLDWIDE" });
            _chipIkev2 = new HudProtocolChip("IKEV2", true, HudTheme.Cyan);
            _chipWireguard = new HudProtocolChip("WIREGUARD", false, HudTheme.Emerald);
            _chipWstunnel = new HudProtocolChip("WSTUNNEL", false, HudTheme.Violet);
            _chipStealth = new HudProtocolChip("STEALTH", false, HudTheme.Violet);
            _chipTcp = new HudProtocolChip("TCP", false, HudTheme.Azure);
            _chipUdp = new HudProtocolChip("UDP", false, HudTheme.Azure);
            _togAutoMtu = new HudToggleSwitch("AUTO-MTU", true, HudTheme.Emerald);

            _btnStart = new HudGlowButton();
            _btnStart.Text = "SCAN & CONNECT";
            _btnStart.IconType = LucideIconType.Radar;
            _btnStart.IsPrimaryGlow = true;
            _btnStart.PrimaryColor = HudTheme.Azure;
            _btnStart.SecondaryColor = HudTheme.Cyan;
            _btnStart.Click += async (s, e) => await StartTurboScanAsync();

            _btnStop = new HudGlowButton();
            _btnStop.Text = "ABORT";
            _btnStop.IconType = LucideIconType.OctagonStop;
            _btnStop.PrimaryColor = Color.FromArgb(45, 16, 28);
            _btnStop.SecondaryColor = HudTheme.Crimson;
            _btnStop.ForeColor = HudTheme.Crimson;
            _btnStop.Enabled = false;
            _btnStop.Click += (s, e) => StopScan();

            _btnDisconnect = new HudGlowButton();
            _btnDisconnect.Text = "DISCONNECT";
            _btnDisconnect.IconType = LucideIconType.PowerOff;
            _btnDisconnect.PrimaryColor = HudTheme.BgInput;
            _btnDisconnect.SecondaryColor = HudTheme.Cyan;
            _btnDisconnect.Click += async (s, e) => await DisconnectNowAsync();

            _btnClearCache = new HudGlowButton();
            _btnClearCache.Text = "CLEAR VAULT";
            _btnClearCache.IconType = LucideIconType.Trash;
            _btnClearCache.PrimaryColor = HudTheme.BgInput;
            _btnClearCache.SecondaryColor = HudTheme.Violet;
            _btnClearCache.Click += (s, e) => ClearVault();

            _controlCard.Controls.Add(_scopeSelector);
            _controlCard.Controls.Add(_chipIkev2);
            _controlCard.Controls.Add(_chipWireguard);
            _controlCard.Controls.Add(_chipWstunnel);
            _controlCard.Controls.Add(_chipStealth);
            _controlCard.Controls.Add(_chipTcp);
            _controlCard.Controls.Add(_chipUdp);
            _controlCard.Controls.Add(_togAutoMtu);
            _controlCard.Controls.Add(_btnStart);
            _controlCard.Controls.Add(_btnStop);
            _controlCard.Controls.Add(_btnDisconnect);
            _controlCard.Controls.Add(_btnClearCache);
            _controlCard.Resize += (s, e) => LayoutControlDeck();

            _controlDeck.Controls.Add(_controlCard);

            _matrixContainer = new Panel();
            _matrixContainer.Dock = DockStyle.Fill;
            _matrixContainer.BackColor = HudTheme.BgBase;
            _matrixContainer.Padding = new Padding(16, 0, 16, 8);

            _nodeMatrix = new HudNodeMatrix();
            _nodeMatrix.Dock = DockStyle.Fill;
            _nodeMatrix.ConnectRequested += async (item) =>
            {
                await ConnectSingleServerAsync(item.Location, item.Protocol);
            };
            _nodeMatrix.PinToggled += (item) =>
            {
                item.IsPinned = !item.IsPinned;
                if (!item.IsActiveConnected)
                    item.Status = item.IsPinned ? "PINNED" : "READY";
                _nodeMatrix.UpsertRow(item);
                SaveWinnerToVault(item.Location.Key, item.Protocol,
                    item.TunnelPingMs > 0 ? item.TunnelPingMs : Math.Max(1, item.ProbeRttMs),
                    item.DownloadMbps, item.UploadMbps, item.IsPinned);
            };

            _matrixContainer.Controls.Add(_nodeMatrix);

            _logDrawer = new Panel();
            _logDrawer.Dock = DockStyle.Bottom;
            _logDrawer.Height = 136;
            _logDrawer.BackColor = HudTheme.BgBase;
            _logDrawer.Padding = new Padding(16, 0, 16, 12);

            _logHeader = new Panel();
            _logHeader.Dock = DockStyle.Top;
            _logHeader.Height = 28;
            _logHeader.BackColor = HudTheme.BgCardAlt;

            _lblLogHeader = new Label();
            _lblLogHeader.Dock = DockStyle.Left;
            _lblLogHeader.Width = 380;
            _lblLogHeader.TextAlign = ContentAlignment.MiddleLeft;
            _lblLogHeader.Padding = new Padding(10, 0, 0, 0);
            _lblLogHeader.Font = new Font("Consolas", 8.2f, FontStyle.Bold);
            _lblLogHeader.ForeColor = HudTheme.InkMuted;
            _lblLogHeader.Text = "LIVE SYNC LOG // DIAGNOSTIC TELEMETRY";

            _btnToggleLog = MakeCaptionButton(LucideIconType.ChevronDown, HudTheme.BgCardAlt, HudTheme.Cyan, 32);
            _btnToggleLog.Dock = DockStyle.Right;
            _btnToggleLog.Height = 28;
            _btnToggleLog.Click += (s, e) =>
            {
                _logExpanded = !_logExpanded;
                _logConsole.Visible = _logExpanded;
                _logDrawer.Height = _logExpanded ? 136 : 40;
                _btnToggleLog.IconType = _logExpanded ? LucideIconType.ChevronDown : LucideIconType.ChevronUp;
                _btnToggleLog.Invalidate();
            };

            _btnCopyLog = MakeCaptionButton(LucideIconType.Copy, HudTheme.BgCardAlt, HudTheme.Emerald, 32);
            _btnCopyLog.Dock = DockStyle.Right;
            _btnCopyLog.Height = 28;
            _btnCopyLog.Click += (s, e) =>
            {
                string all = _logConsole.GetAllText();
                if (!string.IsNullOrEmpty(all))
                {
                    try { Clipboard.SetText(all); } catch { }
                    Log("Diagnostic log copied to clipboard.");
                }
            };

            _logHeader.Controls.Add(_lblLogHeader);
            _logHeader.Controls.Add(_btnCopyLog);
            _logHeader.Controls.Add(_btnToggleLog);

            _logConsole = new HudLogConsole();
            _logConsole.Dock = DockStyle.Fill;

            _logDrawer.Controls.Add(_logConsole);
            _logDrawer.Controls.Add(_logHeader);

            this.Controls.Add(_matrixContainer);
            this.Controls.Add(_logDrawer);
            this.Controls.Add(_controlDeck);
            this.Controls.Add(_telemetryDeck);
            this.Controls.Add(_titleBar);

            LayoutTelemetryCards();
            LayoutControlDeck();

            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = 16;
            _animTimer.Tick += (s, e) => OnAnimationTick();
            _animTimer.Start();

            _trafficTimer = new System.Windows.Forms.Timer();
            _trafficTimer.Interval = 1000;
            _trafficTimer.Tick += (s, e) => SampleLiveAdapterTraffic();
            _trafficTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen outerBorder = new Pen(HudTheme.BorderSubtle, 1f))
            {
                e.Graphics.DrawRectangle(outerBorder, 0, 0, this.Width - 1, this.Height - 1);
            }
        }

        private void PositionTitleElements()
        {
            if (_titleBar == null) return;
            int w = _titleBar.Width;
            _btnMin.Location = new Point(w - 122, 9);
            _btnMax.Location = new Point(w - 84, 9);
            _btnClose.Location = new Point(w - 46, 9);
        }

        private void LayoutTelemetryCards()
        {
            if (_telemetryDeck == null) return;
            int padX = 16;
            int padTop = 12;
            int padBot = 8;
            int gap = 12;
            int availW = _telemetryDeck.Width - (padX * 2);
            int h = _telemetryDeck.Height - padTop - padBot;
            if (availW < 600 || h < 120) return;

            int coreW = 288;
            int metricsW = 328;
            int waveW = Math.Max(260, availW - coreW - metricsW - (gap * 2));

            _coreControl.SetBounds(padX, padTop, coreW, h);
            _waveGraph.SetBounds(padX + coreW + gap, padTop, waveW, h);
            _metricsCard.SetBounds(padX + coreW + gap + waveW + gap, padTop, metricsW, h);
        }

        private void LayoutControlDeck()
        {
            if (_controlCard == null) return;
            int cw = _controlCard.Width;
            if (cw < 400) return;

            int r1Y = 8;
            _scopeSelector.SetBounds(12, r1Y, 270, 36);

            int px = 302;
            HudProtocolChip[] chips = new HudProtocolChip[]
            {
                _chipIkev2, _chipWireguard, _chipWstunnel, _chipStealth, _chipTcp, _chipUdp
            };
            for (int i = 0; i < chips.Length; i++)
            {
                chips[i].SetBounds(px, r1Y, chips[i].Width, 36);
                px += chips[i].Width + 6;
            }

            _togAutoMtu.SetBounds(cw - 130, r1Y, 118, 36);

            int r2Y = 58;
            _btnStart.SetBounds(12, r2Y, 196, 36);
            _btnStop.SetBounds(216, r2Y, 98, 36);

            _btnClearCache.SetBounds(cw - 142, r2Y, 130, 36);
            _btnDisconnect.SetBounds(cw - 142 - 8 - 128, r2Y, 128, 36);
        }

        private void OnAnimationTick()
        {
            float speedMult = _reducedMotion ? 0.0f : (_isScanning ? 2.6f : 0.75f);
            _coreControl.OuterAngle = (_coreControl.OuterAngle + 1.1f * speedMult) % 360f;
            _coreControl.InnerAngle = (_coreControl.InnerAngle - 1.5f * speedMult + 360f) % 360f;
            _coreControl.PulsePhase += _reducedMotion ? 0.0f : 0.065f;

            _coreControl.DisplayHealthPct += (_targetHealthPct - _coreControl.DisplayHealthPct) * 0.16f;
            _metricsCard.DisplayDownMbps += (_targetDownMbps - _metricsCard.DisplayDownMbps) * 0.18f;
            _metricsCard.DisplayUpMbps += (_targetUpMbps - _metricsCard.DisplayUpMbps) * 0.18f;
            _metricsCard.DisplayPingMs += (_targetPingMs - _metricsCard.DisplayPingMs) * 0.18f;

            _waveGraph.WavePhase += _reducedMotion ? 0.0f : (_isScanning ? 0.12f : 0.045f);

            _scopeSelector.StepAnimation();
            _chipIkev2.StepAnimation();
            _chipWireguard.StepAnimation();
            _chipWstunnel.StepAnimation();
            _chipStealth.StepAnimation();
            _chipTcp.StepAnimation();
            _chipUdp.StepAnimation();
            _togAutoMtu.StepAnimation();

            _btnStart.StepAnimation();
            _btnStop.StepAnimation();
            _btnDisconnect.StepAnimation();
            _btnClearCache.StepAnimation();
            _btnMin.StepAnimation();
            _btnMax.StepAnimation();
            _btnClose.StepAnimation();

            _coreControl.Invalidate();
            _waveGraph.Invalidate();
            _metricsCard.Invalidate();
        }

        private void SampleLiveAdapterTraffic()
        {
            if (_isScanning || _coreControl.CoreState != 2) return;
            try
            {
                NetworkInterface nic = AutoMtuEngine.FindActiveVpnNic();
                if (nic == null) return;

                IPv4InterfaceStatistics stats = nic.GetIPv4Statistics();
                long recv = stats.BytesReceived;
                long sent = stats.BytesSent;

                if (_lastNicBytesRecv >= 0 && recv >= _lastNicBytesRecv && sent >= _lastNicBytesSent)
                {
                    double liveDownMbps = ((recv - _lastNicBytesRecv) * 8.0) / 1000000.0;
                    double liveUpMbps = ((sent - _lastNicBytesSent) * 8.0) / 1000000.0;
                    if (liveDownMbps > 0.05 || liveUpMbps > 0.05)
                    {
                        _targetDownMbps = (float)Math.Round(liveDownMbps, 1);
                        _targetUpMbps = (float)Math.Round(liveUpMbps, 1);
                        _waveGraph.PushSample(liveDownMbps, liveUpMbps);
                    }
                }
                _lastNicBytesRecv = recv;
                _lastNicBytesSent = sent;
            }
            catch { }
        }

        private HudGlowButton MakeCaptionButton(LucideIconType icon, Color bg, Color hoverAccent, int width)
        {
            HudGlowButton b = new HudGlowButton();
            b.Text = "";
            b.IconType = icon;
            b.Width = width;
            b.Height = 34;
            b.PrimaryColor = bg;
            b.SecondaryColor = hoverAccent;
            b.ForeColor = HudTheme.InkPrimary;
            return b;
        }

        private void Log(string msg)
        {
            SafeUi(() =>
            {
                string line = string.Format("[{0}] {1}", DateTime.Now.ToString("HH:mm:ss"), msg);
                _logConsole.AppendLine(line);
            });
        }

        private void SetCoreStatus(int coreState, string badge, string nodeSub, string region)
        {
            SafeUi(() =>
            {
                _coreControl.CoreState = coreState;
                _coreControl.StateBadgeText = badge;
                _coreControl.NodeSubtitle = nodeSub;
                _coreControl.ActiveRegion = region ?? "";
                _waveGraph.IsScanning = (coreState == 1);
                _waveGraph.IsConnected = (coreState == 2);
            });
        }

        private void SafeUi(Action action)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(action); } catch { }
            }
            else
            {
                action();
            }
        }

        private static string DetectActiveProtocolName(string statusProto)
        {
            if (string.IsNullOrWhiteSpace(statusProto)) return "ikev2";
            string s = statusProto.ToLowerInvariant();
            if (s.Contains("wireguard")) return "wireguard";
            if (s.Contains("ikev2")) return "ikev2";
            if (s.Contains("wstunnel")) return "wstunnel";
            if (s.Contains("stealth")) return "stealth";
            if (s.Contains("tcp")) return "tcp";
            if (s.Contains("udp")) return "udp";
            return "ikev2";
        }

        private async Task InitializeAsync()
        {
            Log("CLI: " + _cli.CliPath);
            Log("Privilege Level: " + (AutoMtuEngine.IsAdministrator() ? "Administrator (Auto-MTU Ready)" : "Standard User"));
            Log("Supported Protocols: IKEv2, WireGuard, WStunnel, Stealth, TCP, UDP.");
            _vaultEntries = _vault.Load();
            _metricsCard.SavedVaultCount = _vaultEntries.Count;
            Log(string.Format("Encrypted Vault (DPAPI + SHA-256): {0} saved entries.", _vaultEntries.Count));

            try
            {
                StatusInfo st = await _cli.GetStatusAsync(CancellationToken.None);
                Log(string.Format("Status: LoggedIn={0}, Connected={1} ({2}), Protocol={3}, Internet={4}",
                    st.IsLoggedIn, st.IsConnected, st.ConnectedLocation ?? "-", st.Protocol ?? "-", st.HasInternet));

                if (st.IsConnected)
                {
                    string activeProto = DetectActiveProtocolName(st.Protocol);
                    int initialMtu = AutoMtuEngine.ComputeOptimalTunnelMtu(_detectedIspMtu, activeProto);
                    if (_togAutoMtu.Checked)
                    {
                        await AutoMtuEngine.ApplyToActiveVpnInterfaceAsync(initialMtu, Log, CancellationToken.None);
                    }

                    VaultEntry cachedMatch = _vaultEntries.FirstOrDefault(v =>
                        !string.IsNullOrEmpty(st.ConnectedLocation) &&
                        v.ServerKey.IndexOf(st.ConnectedLocation, StringComparison.OrdinalIgnoreCase) >= 0);

                    if (cachedMatch != null)
                    {
                        _targetDownMbps = (float)cachedMatch.DownloadMbps;
                        _targetUpMbps = (float)cachedMatch.UploadMbps;
                        _targetPingMs = cachedMatch.PingMs;
                        _waveGraph.PushSample(cachedMatch.DownloadMbps, cachedMatch.UploadMbps);
                    }

                    _waveGraph.ActiveIpText = "IP: " + (st.IpAddress ?? "VPN").Replace(" (VPN)", "");
                    _waveGraph.ActiveProtocolText = "PROTO: " + activeProto.ToUpperInvariant();
                    _waveGraph.ActiveMtuText = "MTU: " + initialMtu;
                    _targetHealthPct = 94f;

                    SetCoreStatus(2, "SECURE // ACTIVE", st.ConnectedLocation ?? "VPN TUNNEL", st.ConnectedLocation ?? "");
                }

                await ReloadLocationsAsync();
            }
            catch (Exception ex)
            {
                Log("Init error: " + ex.Message);
            }
        }

        private async Task ReloadLocationsAsync()
        {
            if (_isScanning) return;
            try
            {
                CliResult r = await _cli.RunAsync("locations", 10000, CancellationToken.None);
                if (r.ExitCode != 0)
                {
                    Log("locations failed: " + r.CombinedOutput);
                    return;
                }

                _allLocations = _cli.ParseLocations(r.StdOut);

                try
                {
                    CliResult favRes = await _cli.RunAsync("locations favorites", 5000, CancellationToken.None);
                    if (favRes.ExitCode == 0 && !string.IsNullOrWhiteSpace(favRes.StdOut))
                    {
                        List<ServerLocation> favs = _cli.ParseLocations(favRes.StdOut);
                        HashSet<string> favKeys = new HashSet<string>(favs.Select(f => f.Key), StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < _allLocations.Count; i++)
                        {
                            if (favKeys.Contains(_allLocations[i].Key))
                                _allLocations[i].IsWindscribeFavorite = true;
                        }
                    }
                }
                catch { }

                await Task.Run(() => WindscribeEndpointHarvester.EnrichLocations(_allLocations, Log));

                int usCount = _allLocations.Count(x => x.IsUS);
                Log(string.Format("Locations ready: {0} total ({1} US).", _allLocations.Count, usCount));

                PopulateSavedRows();

                if (_coreControl.CoreState == 0)
                {
                    SetCoreStatus(0, "STANDBY // READY", usCount + " US / " + _allLocations.Count + " GLOBAL", "US");
                }
            }
            catch (Exception ex)
            {
                Log("ReloadLocations error: " + ex.Message);
            }
        }

        private void PopulateSavedRows()
        {
            if (_vaultEntries.Count == 0 || _allLocations.Count == 0) return;
            List<VaultEntry> ordered = _vaultEntries
                .OrderByDescending(v => v.IsPinned)
                .ThenByDescending(v => v.CompositeScore)
                .ToList();

            for (int i = 0; i < ordered.Count; i++)
            {
                VaultEntry ve = ordered[i];
                ServerLocation loc = _allLocations.FirstOrDefault(x => string.Equals(x.Key, ve.ServerKey, StringComparison.OrdinalIgnoreCase));
                if (loc == null) continue;

                ScanRowData rd = new ScanRowData();
                rd.Location = loc;
                rd.Protocol = ve.Protocol;
                rd.ProbeRttMs = ve.PingMs;
                rd.TunnelPingMs = ve.PingMs;
                rd.DownloadMbps = ve.DownloadMbps;
                rd.UploadMbps = ve.UploadMbps;
                rd.IsPinned = ve.IsPinned;
                rd.Status = ve.IsPinned ? "PINNED" : "VAULT CACHED";
                _nodeMatrix.UpsertRow(rd);
            }
        }

        private List<string> GetEnabledProtocols()
        {
            List<string> list = new List<string>();
            if (_chipIkev2.Checked) list.Add("ikev2");
            if (_chipWireguard.Checked) list.Add("wireguard");
            if (_chipWstunnel.Checked) list.Add("wstunnel");
            if (_chipStealth.Checked) list.Add("stealth");
            if (_chipTcp.Checked) list.Add("tcp");
            if (_chipUdp.Checked) list.Add("udp");
            return list.Where(p => ProtocolPolicy.IsAllowed(p)).ToList();
        }

        private void SetBusy(bool busy)
        {
            _isScanning = busy;
            SafeUi(() =>
            {
                _btnStart.Enabled = !busy;
                _btnStop.Enabled = busy;
                _scopeSelector.Enabled = !busy;
            });
        }

        private async Task CalibrateMtuForActiveTunnelAsync(string protocol, CancellationToken ct)
        {
            if (!_togAutoMtu.Checked) return;
            await Task.Delay(350, ct);
            int targetMtu = AutoMtuEngine.ComputeOptimalTunnelMtu(_detectedIspMtu, protocol);
            await AutoMtuEngine.ApplyToActiveVpnInterfaceAsync(targetMtu, Log, ct);
            SafeUi(() =>
            {
                _waveGraph.ActiveMtuText = "AUTO-MTU: " + targetMtu;
            });
        }

        private async Task StartTurboScanAsync()
        {
            if (_allLocations.Count == 0)
            {
                await ReloadLocationsAsync();
                if (_allLocations.Count == 0) return;
            }

            List<string> protocols = GetEnabledProtocols();
            if (protocols.Count == 0)
            {
                Log("Warning: Enable at least one protocol chip before scanning.");
                return;
            }

            int scopeIdx = _scopeSelector.SelectedIndex;
            bool usOnly = (scopeIdx == 0);
            bool applyUsBonus = (scopeIdx == 0 || scopeIdx == 2);

            const int topWinnersCount = 6;
            const int timeoutSec = 12;
            const double targetDownMbps = 18.0;
            const double targetUpMbps = 8.0;

            List<ServerLocation> targetServers = usOnly
                ? _allLocations.Where(x => x.IsUS).ToList()
                : (applyUsBonus
                    ? _allLocations.OrderByDescending(x => x.IsUS).ThenByDescending(x => x.Is10Gbps).ToList()
                    : _allLocations.OrderByDescending(x => x.Is10Gbps).ToList());

            if (targetServers.Count == 0) return;

            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            SetBusy(true);
            _targetHealthPct = 35f;
            SafeUi(() => _nodeMatrix.ClearRows());

            try
            {
                StatusInfo initialSt = await _cli.GetStatusAsync(ct);
                if (initialSt.IsConnected)
                {
                    Log("Active VPN detected (" + initialSt.ConnectedLocation + "). Disconnecting for direct ISP calibration...");
                    SetCoreStatus(1, "CALIBRATING", "DIRECT ISP MTU PROBE", "");
                    await _cli.DisconnectAsync(ct);
                    await Task.Delay(650, ct);
                }

                if (_togAutoMtu.Checked)
                {
                    _detectedIspMtu = await AutoMtuEngine.DiscoverIspLinkMtuAsync(Log, ct);
                    SafeUi(() => { _waveGraph.ActiveMtuText = "ISP MTU: " + _detectedIspMtu; });
                }

                Stopwatch totalSw = Stopwatch.StartNew();
                int totalCombos = targetServers.Count * protocols.Count;
                Log(string.Format("=== STAGE 1: Parallel Probe across {0} servers x {1} protocols ({2} combinations) ===",
                    targetServers.Count, protocols.Count, totalCombos));

                SetCoreStatus(1, "SCANNING // STAGE 1", totalCombos + " PARALLEL ROUTES", usOnly ? "US" : "");

                int liveReachableCount = 0;
                List<ProbeCandidate> probeResults = await ParallelProtocolProber.ProbeAllAsync(
                    targetServers,
                    protocols,
                    applyUsBonus,
                    (res) =>
                    {
                        if (res.Reachable)
                        {
                            int cnt = Interlocked.Increment(ref liveReachableCount);
                            SafeUi(() => { _metricsCard.ReachablePairsCount = cnt; });

                            bool pinned = IsPairPinned(res.Location.Key, res.Protocol);
                            ScanRowData rd = new ScanRowData();
                            rd.Location = res.Location;
                            rd.Protocol = res.Protocol;
                            rd.ProbeRttMs = res.ProbeRttMs;
                            rd.TunnelPingMs = -1;
                            rd.DownloadMbps = 0;
                            rd.UploadMbps = 0;
                            rd.IsPinned = pinned;
                            rd.Status = pinned ? "PINNED" : "OPEN ROUTE";
                            SafeUi(() => _nodeMatrix.UpsertRow(rd));
                        }
                    },
                    ct);

                List<ProbeCandidate> reachable = probeResults
                    .Where(x => x.Reachable)
                    .OrderBy(x => x.NormalizedScoreMs)
                    .ToList();

                if (reachable.Count == 0 && protocols.Count == 1 && (protocols[0] == "ikev2" || protocols[0] == "wireguard"))
                {
                    Log("Auto-Censorship Fallback: 0 reachable UDP servers. Engaging Stealth & WStunnel automatically...");
                    SetCoreStatus(1, "STEALTH FALLBACK", "TLS / WSTUNNEL PROBE", usOnly ? "US" : "");
                    protocols = new List<string> { "stealth", "wstunnel" };

                    probeResults = await ParallelProtocolProber.ProbeAllAsync(
                        targetServers,
                        protocols,
                        applyUsBonus,
                        (res) =>
                        {
                            if (res.Reachable)
                            {
                                int cnt = Interlocked.Increment(ref liveReachableCount);
                                SafeUi(() => { _metricsCard.ReachablePairsCount = cnt; });

                                ScanRowData rd = new ScanRowData();
                                rd.Location = res.Location;
                                rd.Protocol = res.Protocol;
                                rd.ProbeRttMs = res.ProbeRttMs;
                                rd.TunnelPingMs = -1;
                                rd.DownloadMbps = 0;
                                rd.UploadMbps = 0;
                                rd.Status = "STEALTH OPEN";
                                SafeUi(() => _nodeMatrix.UpsertRow(rd));
                            }
                        },
                        ct);

                    reachable = probeResults
                        .Where(x => x.Reachable)
                        .OrderBy(x => x.NormalizedScoreMs)
                        .ToList();
                }

                Log(string.Format("Stage 1 finished in {0}ms: {1} reachable pairs found.",
                    totalSw.ElapsedMilliseconds, reachable.Count));

                List<ProbeCandidate> finalists = new List<ProbeCandidate>();
                HashSet<string> addedPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> usedCities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                List<VaultEntry> sortedVault = _vaultEntries
                    .OrderByDescending(v => v.IsPinned)
                    .ThenByDescending(v => v.UploadMbps >= targetUpMbps ? 1 : 0)
                    .ThenByDescending(v => v.CompositeScore)
                    .ToList();

                for (int i = 0; i < sortedVault.Count && finalists.Count < topWinnersCount; i++)
                {
                    VaultEntry ve = sortedVault[i];
                    if (!protocols.Contains(ve.Protocol)) continue;
                    if (!ve.IsPinned && ve.UploadMbps > 0 && ve.UploadMbps < 3.0) continue;

                    ServerLocation loc = targetServers.FirstOrDefault(s => string.Equals(s.Key, ve.ServerKey, StringComparison.OrdinalIgnoreCase));
                    if (loc != null)
                    {
                        ProbeCandidate pc = new ProbeCandidate();
                        pc.Location = loc;
                        pc.Protocol = ve.Protocol;
                        pc.ProbeRttMs = ve.PingMs;
                        pc.Reachable = true;
                        pc.IsSavedPriority = true;
                        if (addedPairs.Add(pc.PairKey))
                        {
                            finalists.Add(pc);
                            usedCities.Add(loc.City);
                        }
                    }
                }

                List<ServerLocation> favLocs = targetServers.Where(x => x.IsWindscribeFavorite).ToList();
                for (int i = 0; i < favLocs.Count && finalists.Count < topWinnersCount; i++)
                {
                    ServerLocation loc = favLocs[i];
                    string proto = protocols[0];
                    ProbeCandidate pc = new ProbeCandidate();
                    pc.Location = loc;
                    pc.Protocol = proto;
                    pc.ProbeRttMs = -1;
                    pc.IsSavedPriority = true;
                    if (addedPairs.Add(pc.PairKey))
                    {
                        finalists.Add(pc);
                        usedCities.Add(loc.City);
                    }
                }

                for (int p = 0; p < protocols.Count && finalists.Count < topWinnersCount; p++)
                {
                    string pr = protocols[p];
                    ProbeCandidate bestForProto = reachable
                        .Where(x => x.Protocol.Equals(pr, StringComparison.OrdinalIgnoreCase) && !addedPairs.Contains(x.PairKey))
                        .OrderBy(x => usedCities.Contains(x.Location.City) ? 1 : 0)
                        .ThenBy(x => x.NormalizedScoreMs)
                        .FirstOrDefault();

                    if (bestForProto != null && addedPairs.Add(bestForProto.PairKey))
                    {
                        finalists.Add(bestForProto);
                        usedCities.Add(bestForProto.Location.City);
                    }
                }

                for (int pass = 0; pass < 2 && finalists.Count < topWinnersCount; pass++)
                {
                    for (int i = 0; i < reachable.Count && finalists.Count < topWinnersCount; i++)
                    {
                        ProbeCandidate rc = reachable[i];
                        if (pass == 0 && usedCities.Contains(rc.Location.City)) continue;
                        if (addedPairs.Add(rc.PairKey))
                        {
                            finalists.Add(rc);
                            usedCities.Add(rc.Location.City);
                        }
                    }
                }

                if (finalists.Count == 0 && targetServers.Count > 0)
                {
                    List<ServerLocation> fallbackNodes = targetServers
                        .OrderByDescending(x => x.Is10Gbps)
                        .Take(topWinnersCount)
                        .ToList();

                    for (int i = 0; i < fallbackNodes.Count; i++)
                    {
                        ProbeCandidate fb = new ProbeCandidate();
                        fb.Location = fallbackNodes[i];
                        fb.Protocol = protocols[i % protocols.Count];
                        fb.ProbeRttMs = -1;
                        finalists.Add(fb);
                    }
                }

                Log(string.Format("=== STAGE 2: Benchmarking Down + Up on {0} finalists ===", finalists.Count));
                _targetHealthPct = 65f;

                ScanRowData bestWinner = null;
                bool earlyStopped = false;
                HashSet<string> timedOutProtocols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < finalists.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    ProbeCandidate f = finalists[i];

                    if (timedOutProtocols.Contains(f.Protocol) &&
                        finalists.Skip(i + 1).Any(x => !timedOutProtocols.Contains(x.Protocol)))
                    {
                        continue;
                    }

                    bool pinned = IsPairPinned(f.Location.Key, f.Protocol) || f.Location.IsWindscribeFavorite;

                    SetCoreStatus(1, "BENCHMARKING", f.Location.City + " [" + f.Protocol.ToUpperInvariant() + "]", f.Location.Region);

                    ScanRowData rowData = new ScanRowData();
                    rowData.Location = f.Location;
                    rowData.Protocol = f.Protocol;
                    rowData.ProbeRttMs = f.ProbeRttMs;
                    rowData.TunnelPingMs = -1;
                    rowData.DownloadMbps = 0;
                    rowData.UploadMbps = 0;
                    rowData.IsPinned = pinned;
                    rowData.Status = "CONNECTING...";
                    SafeUi(() => _nodeMatrix.UpsertRow(rowData));

                    Tuple<bool, StatusInfo, string> conn = await _cli.ConnectSmartAsync(f.Location, f.Protocol, timeoutSec, Log, ct);
                    if (!conn.Item1)
                    {
                        if (conn.Item3.StartsWith("Timeout", StringComparison.OrdinalIgnoreCase))
                            timedOutProtocols.Add(f.Protocol);
                        rowData.IsFailed = true;
                        rowData.Status = "FAILED";
                        SafeUi(() => _nodeMatrix.UpsertRow(rowData));
                        continue;
                    }

                    await CalibrateMtuForActiveTunnelAsync(f.Protocol, ct);

                    rowData.Status = "SPEED TEST...";
                    SafeUi(() => _nodeMatrix.UpsertRow(rowData));

                    Tuple<int, double, double, string> bench = await NetworkBenchmark.MeasureAllAsync(ct);
                    rowData.TunnelPingMs = bench.Item1;
                    rowData.DownloadMbps = bench.Item2;
                    rowData.UploadMbps = bench.Item3;

                    if (bench.Item1 > 0 && bench.Item2 > 0)
                    {
                        _targetDownMbps = (float)bench.Item2;
                        _targetUpMbps = (float)bench.Item3;
                        _targetPingMs = bench.Item1;
                        _waveGraph.PushSample(bench.Item2, bench.Item3);
                        _waveGraph.ActiveProtocolText = "PROTO: " + f.Protocol.ToUpperInvariant();
                        if (conn.Item2 != null && !string.IsNullOrEmpty(conn.Item2.IpAddress))
                            _waveGraph.ActiveIpText = "IP: " + conn.Item2.IpAddress.Replace(" (VPN)", "");

                        bool uploadHealthy = (rowData.UploadMbps >= targetUpMbps);
                        rowData.Status = uploadHealthy ? "VERIFIED" : "LOW UPLOAD";

                        Log(string.Format("CANDIDATE: {0} [{1}] -> Ping={2}ms | Down={3:F2} Mbps | Up={4:F2} Mbps {5}",
                            f.Location.DisplayName, f.Protocol.ToUpperInvariant(),
                            bench.Item1, bench.Item2, bench.Item3,
                            uploadHealthy ? "[PASS]" : "[LOW UPLOAD]"));

                        SaveWinnerToVault(f.Location.Key, f.Protocol, bench.Item1, bench.Item2, bench.Item3, pinned);

                        if (bestWinner == null ||
                            rowData.ComputeRankScore(targetUpMbps) > bestWinner.ComputeRankScore(targetUpMbps))
                        {
                            bestWinner = rowData;
                        }

                        SafeUi(() => _nodeMatrix.UpsertRow(rowData));

                        if (rowData.DownloadMbps >= targetDownMbps && rowData.UploadMbps >= targetUpMbps)
                        {
                            earlyStopped = true;
                            int appliedMtu = AutoMtuEngine.ComputeOptimalTunnelMtu(_detectedIspMtu, f.Protocol);
                            rowData.IsActiveConnected = true;
                            rowData.Status = string.Format("ACTIVE // MTU {0}", appliedMtu);
                            SafeUi(() =>
                            {
                                _nodeMatrix.UpsertRow(rowData);
                                _nodeMatrix.MarkActiveConnected(rowData.PairKey);
                            });
                            break;
                        }
                    }
                    else
                    {
                        rowData.IsFailed = true;
                        rowData.Status = "NO TRAFFIC";
                        SafeUi(() => _nodeMatrix.UpsertRow(rowData));
                    }
                }

                if (bestWinner != null)
                {
                    if (!earlyStopped)
                    {
                        Tuple<bool, StatusInfo, string> finalConn = await _cli.ConnectSmartAsync(
                            bestWinner.Location, bestWinner.Protocol, timeoutSec, Log, ct);
                        if (finalConn.Item1)
                        {
                            await CalibrateMtuForActiveTunnelAsync(bestWinner.Protocol, ct);
                            int appliedMtu = AutoMtuEngine.ComputeOptimalTunnelMtu(_detectedIspMtu, bestWinner.Protocol);
                            bestWinner.IsActiveConnected = true;
                            bestWinner.Status = string.Format("ACTIVE // MTU {0}", appliedMtu);
                            SafeUi(() =>
                            {
                                _nodeMatrix.UpsertRow(bestWinner);
                                _nodeMatrix.MarkActiveConnected(bestWinner.PairKey);
                            });
                        }
                    }

                    _targetDownMbps = (float)bestWinner.DownloadMbps;
                    _targetUpMbps = (float)bestWinner.UploadMbps;
                    _targetPingMs = bestWinner.TunnelPingMs;
                    _targetHealthPct = 98f;
                    _lastNicBytesRecv = -1;
                    _lastNicBytesSent = -1;

                    int finalMtu = AutoMtuEngine.ComputeOptimalTunnelMtu(_detectedIspMtu, bestWinner.Protocol);
                    _waveGraph.ActiveProtocolText = "PROTO: " + bestWinner.Protocol.ToUpperInvariant();
                    _waveGraph.ActiveMtuText = "AUTO-MTU: " + finalMtu;

                    string nodeLabel = bestWinner.Location.City + " - " + bestWinner.Location.Nickname;
                    SetCoreStatus(2, "SECURE // CONNECTED",
                        string.Format("{0} ({1})", nodeLabel, bestWinner.Protocol.ToUpperInvariant()),
                        bestWinner.Location.Region);
                }
                else
                {
                    _targetHealthPct = 0f;
                    SetCoreStatus(3, "NO ROUTE", "CHECK DIAGNOSTIC LOG", "");
                }
            }
            catch (OperationCanceledException)
            {
                Log("Scan cancelled by user.");
                _targetHealthPct = 0f;
                SetCoreStatus(0, "STANDBY", "SCAN CANCELLED", "");
            }
            catch (Exception ex)
            {
                Log("Scan error: " + ex.Message);
                _targetHealthPct = 0f;
                SetCoreStatus(3, "ERROR", ex.Message, "");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task ConnectSingleServerAsync(ServerLocation loc, string preferredProto)
        {
            if (_isScanning) return;

            string proto = ProtocolPolicy.IsAllowed(preferredProto) ? preferredProto.ToLowerInvariant() : "ikev2";
            const int timeoutSec = 12;
            _cts = new CancellationTokenSource();
            SetBusy(true);
            SetCoreStatus(1, "CONNECTING", loc.City + " [" + proto.ToUpperInvariant() + "]", loc.Region);

            try
            {
                Tuple<bool, StatusInfo, string> res = await _cli.ConnectSmartAsync(loc, proto, timeoutSec, Log, _cts.Token);
                if (res.Item1)
                {
                    await CalibrateMtuForActiveTunnelAsync(proto, _cts.Token);
                    int appliedMtu = AutoMtuEngine.ComputeOptimalTunnelMtu(_detectedIspMtu, proto);
                    _targetHealthPct = 95f;
                    _lastNicBytesRecv = -1;
                    _lastNicBytesSent = -1;
                    _waveGraph.ActiveProtocolText = "PROTO: " + proto.ToUpperInvariant();
                    _waveGraph.ActiveMtuText = "AUTO-MTU: " + appliedMtu;
                    if (res.Item2 != null && !string.IsNullOrEmpty(res.Item2.IpAddress))
                        _waveGraph.ActiveIpText = "IP: " + res.Item2.IpAddress.Replace(" (VPN)", "");

                    SafeUi(() => _nodeMatrix.MarkActiveConnected(loc.Key + "|" + proto.ToLowerInvariant()));

                    SetCoreStatus(2, "SECURE // CONNECTED",
                        string.Format("{0} - {1} ({2})", loc.City, loc.Nickname, proto.ToUpperInvariant()),
                        loc.Region);
                }
                else
                {
                    SetCoreStatus(3, "FAILED", res.Item3, loc.Region);
                }
            }
            catch (OperationCanceledException)
            {
                SetCoreStatus(0, "STANDBY", "CANCELLED", "");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private bool IsPairPinned(string serverKey, string protocol)
        {
            return _vaultEntries.Any(x =>
                x.IsPinned &&
                string.Equals(x.ServerKey, serverKey, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.Protocol, protocol, StringComparison.OrdinalIgnoreCase));
        }

        private void SaveWinnerToVault(string serverKey, string protocol, int pingMs, double downMbps, double upMbps, bool keepPinned)
        {
            try
            {
                bool wasPinned = IsPairPinned(serverKey, protocol) || keepPinned;
                _vaultEntries.RemoveAll(x =>
                    string.Equals(x.ServerKey, serverKey, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(x.Protocol, protocol, StringComparison.OrdinalIgnoreCase));

                VaultEntry entry = new VaultEntry();
                entry.ServerKey = serverKey;
                entry.Protocol = protocol;
                entry.PingMs = pingMs;
                entry.DownloadMbps = downMbps;
                entry.UploadMbps = upMbps;
                entry.IsPinned = wasPinned;
                entry.LastUpdatedUtc = DateTime.UtcNow;
                _vaultEntries.Add(entry);

                _vaultEntries = _vaultEntries
                    .OrderByDescending(x => x.IsPinned)
                    .ThenByDescending(x => x.CompositeScore)
                    .Take(30)
                    .ToList();
                _vault.Save(_vaultEntries);
                SafeUi(() => { _metricsCard.SavedVaultCount = _vaultEntries.Count; });
            }
            catch (Exception ex)
            {
                Log("Vault save warning: " + ex.Message);
            }
        }

        private void StopScan()
        {
            if (_cts != null)
            {
                try { _cts.Cancel(); } catch { }
            }
        }

        private async Task DisconnectNowAsync()
        {
            StopScan();
            SetCoreStatus(1, "DISCONNECTING", "CLOSING TUNNEL", "");
            CliResult r = await _cli.DisconnectAsync(CancellationToken.None);
            Log("Disconnect exit=" + r.ExitCode + " " + r.StdOut);
            _targetDownMbps = 0f;
            _targetUpMbps = 0f;
            _targetPingMs = 0f;
            _targetHealthPct = 0f;
            _lastNicBytesRecv = -1;
            _lastNicBytesSent = -1;
            _waveGraph.ActiveIpText = "IP: --.--.--.--";
            SafeUi(() => _nodeMatrix.MarkActiveConnected(string.Empty));
            SetCoreStatus(0, "STANDBY", "TUNNEL CLOSED", "");
        }

        private void ClearVault()
        {
            _vault.Clear();
            _vaultEntries.Clear();
            _metricsCard.SavedVaultCount = 0;
            SafeUi(() => _nodeMatrix.ClearRows());
            Log("Encrypted winner vault cleared.");
        }
    }
}

