using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace MouseGuard
{
    internal enum State { On, Paused, Waiting }

    internal static class Badge
    {
        internal static Bitmap Paint(int size, State state)
        {
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            Color color = state == State.On ? Color.FromArgb(0, 170, 83) :
                state == State.Paused ? Color.FromArgb(98, 111, 130) : Color.FromArgb(220, 121, 3);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (SolidBrush fill = new SolidBrush(color))
            using (Pen pen = new Pen(color, 3.0f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(size / 20f, size / 20f);
                g.FillEllipse(fill, 0.1f, 0.1f, 19.8f, 19.8f);
                g.FillEllipse(Brushes.White, 1.4f, 1.4f, 17.2f, 17.2f);
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (state == State.On)
                    g.DrawLines(pen, new PointF[] {new PointF(4.5f,10.1f),new PointF(8.35f,14.05f),new PointF(15.6f,6.1f)});
                else if (state == State.Paused)
                {
                    g.FillRectangle(fill,6,5.5f,3,9);
                    g.FillRectangle(fill,11,5.5f,3,9);
                }
                else
                {
                    g.DrawLine(pen,10,5.6f,10,10.1f);
                    g.FillEllipse(fill,8.35f,12.6f,3.3f,3.3f);
                }
            }
            return bitmap;
        }
#if ICON_BUILD
        public static void Main(string[] args)
        {
            int[] sizes = { 16,20,24,32,40,48,64,96,128,256 };
            using (BinaryWriter w = new BinaryWriter(File.Create(args[0])))
            using (MemoryStream data = new MemoryStream())
            {
                w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length);
                foreach (int side in sizes)
                {
                    int start = (int)data.Position;
                    using (Bitmap b = Paint(side, State.On)) b.Save(data, ImageFormat.Png);
                    w.Write((byte)side); w.Write((byte)side); w.Write((ushort)0);
                    w.Write((ushort)1); w.Write((ushort)32);
                    w.Write((int)data.Position - start); w.Write(6+16*sizes.Length+start);
                }
                w.Write(data.ToArray());
            }
        }
#else
        internal static Icon Create(State state)
        {
            int n = Math.Max(16, System.Windows.Forms.SystemInformation.SmallIconSize.Width);
            using (Bitmap bitmap = Paint(n, state))
            {
                IntPtr h = bitmap.GetHicon();
                try { using (Icon icon = Icon.FromHandle(h)) return (Icon)icon.Clone(); }
                finally { Native.DestroyIcon(h); }
            }
        }
#endif
    }
}
