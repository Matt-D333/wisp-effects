// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    // The order is the binary clip format. Each renderer draws its own
    // interpretation of these actions. Switching apps uses a display strip.
    internal enum GestureKind
    {
        Copy, Paste, Undo, Save, Scroll, CrossDisplays, CopyHold,
        Click1, Click2, Click3, Click4, Click5, Click6, SwitchApps
    }

    // The 150% masters are a private managed resource, never a loose download.
    // A Wisp instance keeps an index, palettes and one scratch surface. Frames
    // are read on demand. There is no worker racing the tray's UI thread.
    internal sealed partial class GestureClips : IDisposable
    {
        internal const int Side = 288;

        internal sealed class Frame
        {
            internal int x, y, w, h, size;
            internal long offset;
        }

        internal sealed class Clip
        {
            internal int width, height;
            internal Frame[] sequence;
            internal int[] ink;
            ColourMap lastTint;
            int[] mixed;

            // Keep one transformed copy per clip, never accumulate edits.
            internal int[] Palette(ColourMap tint)
            {
                if (tint == null)
                    return ink;
                if (tint != lastTint)
                {
                    if (mixed == null)
                        mixed = new int[ink.Length];
                    Array.Copy(ink, mixed, ink.Length);
                    tint.Paint(mixed, mixed.Length);
                    lastTint = tint;
                }
                return mixed;
            }
        }

        internal readonly Clip[] library = new Clip[(int)GestureKind.Click6 + 1];
        // The resource decoder and its pinned scratch buffer are local to the UI thread.

        [ThreadStatic]
        static GestureClips shared;
        internal static GestureClips Shared
        {
            get {
                return shared ?? (shared = new GestureClips());
            }
        }

        internal static void Release()
        {
            if (shared != null)
            {
                shared.Dispose();
                shared = null;
            }
        }

        readonly BinaryReader reader;
        readonly byte[] input = new byte[(Side + 2) * Side * 2];
        readonly ushort[] spans = new ushort[(Side + 2) * Side];
        readonly int[] pixels = new int[Side * Side];
        GCHandle pin;
        Bitmap tile;

        internal GestureClips()
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Wisp.Everyday");
            if (stream == null)
                throw new InvalidDataException("Missing spell art.");
            reader = new BinaryReader(stream);
            try
            {
                if (reader.ReadInt32() != 0x32584657 || reader.ReadInt32() != library.Length)
                    throw new InvalidDataException();
                for (int i = 0; i < library.Length; i++)
                {
                    Clip clip = library[i] = new Clip();
                    clip.width = ReadBound(Side);
                    clip.height = ReadBound(Side);
                    clip.sequence = new Frame[ReadBound(256)];
                    clip.ink = new int[ReadBound(65536)];
                    if (clip.width < 1 || clip.height < 1 || clip.sequence.Length < 2 || clip.ink.Length == 0)
                        throw new InvalidDataException();
                    for (int j = 0; j < clip.ink.Length; j++)
                        clip.ink[j] = reader.ReadInt32();
                    if (clip.ink[0] != 0)
                        throw new InvalidDataException();
                    for (int j = 0; j < clip.sequence.Length; j++)
                    {
                        Frame f = clip.sequence[j] = new Frame();
                        f.x = ReadBound(clip.width);
                        f.y = ReadBound(clip.height);
                        f.w = ReadBound(clip.width - f.x);
                        f.h = ReadBound(clip.height - f.y);
                        f.size = ReadBound((f.w + 2) * f.h * 2);
                        if (f.size % 2 != 0 || (f.size == 0) != (f.w == 0 || f.h == 0))
                            throw new InvalidDataException();
                        f.offset = stream.Position;
                        if (stream.Seek(f.size, SeekOrigin.Current) > stream.Length)
                            throw new EndOfStreamException();
                    }
                }
                if (stream.Position != stream.Length)
                    throw new InvalidDataException();
                pin = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                tile =
                    new Bitmap(Side, Side, Side * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject());
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        int ReadBound(int high)
        {
            int n = reader.ReadInt32();
            if (n < 0 || n > high)
                throw new InvalidDataException();
            return n;
        }

        internal static double Duration(GestureKind kind)
        {
            switch (kind)
            {
            case GestureKind.Copy:
                return .66;
            case GestureKind.Paste:
                return .70;
            case GestureKind.Undo:
                return .75;
            case GestureKind.Save:
                return .80;
            case GestureKind.SwitchApps:
                return .87;
            case GestureKind.Scroll:
                return .55;
            case GestureKind.CrossDisplays:
                return .76;
            case GestureKind.CopyHold:
                return 2.02;
            default:
                return EffectBrush.ClickLife;
            }
        }

        internal static int Angle(GestureKind kind, int dir)
        {
            return kind == GestureKind.CrossDisplays ? dir & 3 : kind == GestureKind.Scroll && dir < 0 ? 2 : 0;
        }

        // Spans outside the cropped region are transparent. The transparent
        // gutter around the crop also protects filtering at 100% and 125% DPI.
        internal void Unpack(Clip clip, Frame f, bool flipX = false, bool flipY = false, ThemeDesign design = null)
        {
            Stream stream = reader.BaseStream;
            stream.Position = f.offset;
            int read = 0;
            while (read < f.size)
            {
                int n = stream.Read(input, read, f.size - read);
                if (n == 0)
                    throw new EndOfStreamException();
                read += n;
            }
            Buffer.BlockCopy(input, 0, spans, 0, read);
            Array.Clear(pixels, 0, (f.h + 1 < Side ? f.h + 1 : Side) * Side);
            int[] palette = clip.Palette((design ?? Themes.Current.Design).Tint);
            int pos = 0, length = read / 2;
            for (int y = 0; y < f.h; y++)
            {
                if (pos + 2 > length)
                    throw new InvalidDataException();
                int start = spans[pos++], count = spans[pos++];
                if (start + count > f.w || pos + count > length)
                    throw new InvalidDataException();
                int row = (flipY ? f.h - 1 - y : y) * Side;
                int end = pos + count, index = row + start;
                if (flipX)
                {
                    index = row + f.w - 1 - start;
                    while (pos < end)
                        pixels[index--] = palette[spans[pos++]];
                }
                else
                {
                    while (pos < end)
                        pixels[index++] = palette[spans[pos++]];
                }
            }
            if (pos != length)
                throw new InvalidDataException();
        }

        // Destination placement uses the original canvas centre, never the
        // varying bounds of the haze. Rotations happen about the screen seam.
        internal static Rectangle Rotate(Clip clip, Frame f, int angle, bool reflect)
        {
            int x = f.x - clip.width / 2, y = f.y - clip.height / 2;
            if (reflect)
                x = -x - f.w;
            switch (angle)
            {
            case 1:
                return new Rectangle(-y - f.h, x, f.h, f.w);
            case 2:
                return new Rectangle(-x - f.w, -y - f.h, f.w, f.h);
            case 3:
                return new Rectangle(y, -x - f.w, f.h, f.w);
            default:
                return new Rectangle(x, y, f.w, f.h);
            }
        }

        internal static Rectangle Place(Rectangle r, Point pt, float s)
        {
            return new Rectangle(pt.X + (int)Math.Round(r.Left * s), pt.Y + (int)Math.Round(r.Top * s),
                                 Math.Max(1, (int)Math.Round(r.Width * s)),
                                 Math.Max(1, (int)Math.Round(r.Height * s)));
        }

        internal int Nearest(GestureKind kind, double u)
        {
            int count = library[(int)kind].sequence.Length;
            return Math.Min(count - 1, Math.Max(0, (int)Math.Round(u * (count - 1))));
        }

        internal void DrawTile(Graphics g, Rectangle box, Frame f, int angle, bool reflect)
        {
            var save = g.Save();
            g.TranslateTransform(box.X + box.Width * .5f, box.Y + box.Height * .5f);
            if (angle != 0)
                g.RotateTransform(90 * angle);
            if (reflect)
                g.ScaleTransform(-1, 1);
            int w = (angle & 1) == 0 ? box.Width : box.Height, h = (angle & 1) == 0 ? box.Height : box.Width;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode =
                w == f.w && h == f.h ? InterpolationMode.NearestNeighbor : InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(tile, new RectangleF(-w * .5f, -h * .5f, w, h), new RectangleF(0, 0, f.w, f.h),
                        GraphicsUnit.Pixel);
            g.Restore(save);
            g.Flush(FlushIntention.Sync);
        }

        internal bool Display(Layer panel, GestureKind kind, int frame, int dir, bool reflect, Point center,
                              float dpi, bool subtle)
        {
            var c = library[(int)kind];
            var design = Themes.Current.Design;
            if (design.Vectors != null)
            {
                float scale = dpi * (subtle ? .78f : 1);
                var area = Marks.Bounds(kind, center, scale, dir);
                double t = frame / (double)Math.Max(1, c.sequence.Length - 1);
                Marks.Gesture(panel.Begin(area), kind, t, center.X, center.Y, scale, 1, dir, reflect, design: design);
                panel.Present(area, subtle ? (byte)145 : (byte)255);
                return panel.Displayed;
            }
            var f = c.sequence[frame];
            if (f.size == 0)
            {
                panel.Hide();
                return false;
            }
            int angle = Angle(kind, dir);
            var r = Place(Rotate(c, f, angle, reflect), center, dpi * (subtle ? .78f : 1) / 1.5f);
            if ((angle & 1) == 0 && r.Width == f.w && r.Height == f.h)
            {
                Unpack(c, f, reflect ^ (angle == 2), angle == 2, design);
                panel.Upload(r, pixels, Side);
            }
            else
            {
                Unpack(c, f, design: design);
                DrawTile(panel.Begin(r), r, f, angle, reflect);
            }
            panel.Present(r, subtle ? (byte)145 : (byte)255);
            return panel.Displayed;
        }

        // Composite a frame into an existing effect. Keep the complete design's
        // origin constant as its transparent gutters grow and shrink each frame.
        internal static void Paint(Graphics g, GestureKind kind, double u, float x, float y, float scale,
                                   float opacity = 1, float stretch = 1, ThemeDesign design = null)
        {
            if (u < 0 || u > 1 || opacity < .004f || scale <= 0)
                return;
            // A frame keeps the design that selected its renderer, even if the theme changes.
            design = design ?? Themes.Current.Design;
            if (design.Vectors != null)
            {
                Marks.Gesture(g, kind, u, x, y, scale, opacity, 0, false, stretch, design);
                return;
            }
            var art = Shared;
            var clip = art.library[(int)kind];
            var frame = clip.sequence[art.Nearest(kind, u)];
            if (frame.size == 0)
                return;
            art.Unpack(clip, frame, design: design);
            float factor = scale / 1.5f;
            var dest = new RectangleF(x + (frame.x - clip.width / 2) * factor * stretch,
                                      y + (frame.y - clip.height / 2) * factor, frame.w * factor * stretch,
                                      frame.h * factor);
            var state = g.Save();
            try
            {
                g.CompositingMode = CompositingMode.SourceOver;
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                if (opacity >= .998f)
                    g.DrawImage(art.tile, dest, new RectangleF(0, 0, frame.w, frame.h), GraphicsUnit.Pixel);
                else
                    using (var attrs = new ImageAttributes())
                    {
                        var tint = new ColorMatrix();
                        tint.Matrix33 = opacity;
                        attrs.SetColorMatrix(tint);
                        g.DrawImage(art.tile,
                                    new[] { new PointF(dest.Left, dest.Top), new PointF(dest.Right, dest.Top),
                                            new PointF(dest.Left, dest.Bottom) },
                                    new RectangleF(0, 0, frame.w, frame.h), GraphicsUnit.Pixel, attrs);
                    }
                g.Flush(FlushIntention.Sync);
            }
            finally
            {
                g.Restore(state);
            }
        }

        public void Dispose()
        {
            if (tile != null)
            {
                tile.Dispose();
                tile = null;
            }
            if (pin.IsAllocated)
                pin.Free();
            reader.Dispose();
        }
    }
}
