using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

class IconForge
{
    static void Main(string[] args)
    {
        string outDir = args[0];
        int[] sizes = new int[] { 256, 64, 48, 32, 16 };
        List<byte[]> pngBlobs = new List<byte[]>();

        for (int i = 0; i < sizes.Length; i++)
        {
            int sz = sizes[i];
            using (Bitmap bmp = RenderLogo(sz))
            {
                bmp.Save(Path.Combine(outDir, string.Format("icon-{0}.png", sz)), ImageFormat.Png);
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    pngBlobs.Add(ms.ToArray());
                }
            }
        }
        WriteMultiResIco(Path.Combine(outDir, "app.ico"), sizes, pngBlobs);
    }

    static Bitmap RenderLogo(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            g.ScaleTransform(size / 256.0f, size / 256.0f);

            using (GraphicsPath badge = CreateRoundedRect(4f, 4f, 248f, 248f, 56f))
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

                using (GraphicsPath innerRim = CreateRoundedRect(6f, 6f, 244f, 244f, 54f))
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
        }
        return bmp;
    }

    static GraphicsPath CreateRoundedRect(float x, float y, float w, float h, float r)
    {
        float d = r * 2f;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180f, 90f);
        path.AddArc(x + w - d, y, d, d, 270f, 90f);
        path.AddArc(x + w - d, y + h - d, d, d, 0f, 90f);
        path.AddArc(x, y + h - d, d, d, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    static void WriteMultiResIco(string path, int[] sizes, List<byte[]> pngBlobs)
    {
        using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);
            int offset = 6 + (16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                byte dim = (sz >= 256) ? (byte)0 : (byte)sz;
                bw.Write(dim); bw.Write(dim);
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((short)1); bw.Write((short)32);
                bw.Write(pngBlobs[i].Length);
                bw.Write(offset);
                offset += pngBlobs[i].Length;
            }
            for (int i = 0; i < pngBlobs.Count; i++) bw.Write(pngBlobs[i]);
        }
    }
}
