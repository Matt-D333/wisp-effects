// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static partial class Starlight
    {
        const double Tau = 2 * Math.PI;
        static readonly Color Plum = Color.FromArgb(98, 29, 212), Iris = Color.FromArgb(175, 105, 255),
                              Ice = Color.FromArgb(98, 245, 255), Honey = Color.FromArgb(255, 204, 102),
                              Pink = Color.FromArgb(255, 121, 213), Pearl = Color.FromArgb(255, 249, 222),
                              Deep = Color.FromArgb(55, 16, 124);

        static Color A(Color c, double a)
        {
            return Color.FromArgb((int)(255 * Clamp(a)), c);
        }

        static double Clamp(double u)
        {
            return Math.Max(0, Math.Min(1, u));
        }

        static double Ease(double u)
        {
            u = Clamp(u);
            return u * u * (3 - 2 * u);
        }

        static double Frac(double x)
        {
            return x - Math.Floor(x);
        }

        static PointF Pt(double x, double y)
        {
            return new PointF((float)x, (float)y);
        }

        static void Star(Graphics g, double x, double y, double size, double a, Color tint, double angle)
        {
            if (a < .025 || size < .45)
                return;
            float r = (float)size;
            // A bright speck and four tapered diffraction spikes. No square line caps.
            if (size >= 4.75)
                Magic.Glow(g, (float)x, (float)y, r * 1.67f, tint, a * .66);
            double dx = Math.Cos(angle), dy = Math.Sin(angle);
            double w = Math.Max(.50, r * .09);
            var p0 = Pt(x + dx * size * 1.32, y + dy * size * 1.32);
            var p1 = Pt(x + dy * size * .78, y - dx * size * .78);
            var p2 = Pt(x - dx * size * 1.32, y - dy * size * 1.32);
            var p3 = Pt(x - dy * size * .78, y + dx * size * .78);
            var body = new[] { p0, Pt(x + w * (dx + dy), y + w * (dy - dx)),
                               p1, Pt(x + w * (dy - dx), y - w * (dy + dx)),
                               p2, Pt(x - w * (dx + dy), y - w * (dy - dx)),
                               p3, Pt(x + w * (dx - dy), y + w * (dy + dx)) };
            using (var p = new Pen(A(Deep, a * .42), .85f))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawPolygon(p, body);
            }
            using (var b = new SolidBrush(A(tint, a)))
            {
                g.FillPolygon(b, body);
                b.Color = A(Pearl, a);
                float d = Math.Max(.67f, r * .142f);
                g.FillEllipse(b, (float)x - d, (float)y - d, 2 * d, 2 * d);
            }
            if (r >= 6)
                using (var p = new Pen(A(Pearl, a * .84), Math.Min(1.26f, .51f + r * .038f)))
                {
                    g.DrawLine(p, Pt(x - size * .71 * dx, y - size * .71 * dy),
                               Pt(x + size * .71 * dx, y + size * .71 * dy));
                    g.DrawLine(p, Pt(x - size * .46 * dy, y + size * .46 * dx),
                               Pt(x + size * .46 * dy, y - size * .46 * dx));
                }
        }

        static double Wave(double u, double t, int n)
        {
            return Math.Sin(u * .018 - 2.2 * t + 2 * n) * .52 + Math.Sin(u * .036 + 1.85 * t + n) * .27 +
                   Math.Sin(u * .007 + 1.7 * t + n) * .21;
        }

        // Perimeter light is drawn into one reusable narrow strip. Directly
        // sample the curve along its long axis. This keeps fine subpixel threads
        // even on UHD and avoids hundreds of intersecting GDI+ paths per frame.
        [ThreadStatic]
        static SilkBand wide, tall;

        internal static void Release()
        {
            if (wide != null)
            {
                wide.Dispose();
                wide = null;
            }
            if (tall != null)
            {
                tall.Dispose();
                tall = null;
            }
        }

        sealed class SilkBand : IDisposable
        {
            const int V = 0, B = 1, G = 2, I = 3, M = 4, W = 5, D = 6;
            readonly int[][] dyes = new int [7][];
            readonly int[] wash = new int[256];
            readonly double[] left = new double[15], right = new double[15];
            readonly double[] speeds = new double[15];
            int[] px;
            int stride, rows, limit, depth, step, basePixel, jump;
            Bitmap clothImage;
            GCHandle pinned;

            internal SilkBand()
            {
                Color[] colors = { Color.FromArgb(122, 46, 246),  Color.FromArgb(102, 125, 255), Honey,
                                   Color.FromArgb(101, 213, 255), Color.FromArgb(192, 137, 255), Pearl,
                                   Color.FromArgb(45, 19, 106) };
                for (int d = 0; d < colors.Length; d++)
                {
                    Color c = colors[d];
                    var ramp = dyes[d] = new int[256];
                    for (int n = 0; n <= 255; n++)
                    {
                        ramp[n] =
                            (n << 24) | ((c.R * n / 255) << 16) | ((c.G * n / 255) << 8) | c.B * n / 255;
                    }
                }
            }

            internal void Show(Layer dest, Rectangle area)
            {
                dest.Upload(area, px, stride);
            }

            internal void Prepare(int w, int h, int edge, bool needsBitmap)
            {
                if (w != stride || h != rows)
                {
                    Dispose();
                    stride = w;
                    rows = h;
                }
                int length = checked(w * h);
                if (px == null || px.Length < length || px.Length > Math.Max(length * 5, 1048576))
                    px = new int[length];
                else
                    Array.Clear(px, 0, length);
                if (needsBitmap && clothImage == null)
                {
                    pinned = GCHandle.Alloc(px, GCHandleType.Pinned);
                    clothImage =
                        new Bitmap(w, h, 4 * w, PixelFormat.Format32bppPArgb, pinned.AddrOfPinnedObject());
                }
                depth = edge % 2 == 0 ? h : w;
                limit = edge % 2 == 0 ? w : h;
                switch (edge)
                {
                case 0:
                    basePixel = 0;
                    step = 1;
                    jump = stride;
                    break;
                case 1:
                    basePixel = w - 1;
                    step = stride;
                    jump = -1;
                    break;
                case 2:
                    basePixel = (h - 1) * stride + w - 1;
                    step = -1;
                    jump = -stride;
                    break;
                default:
                    basePixel = (h - 1) * stride;
                    step = -stride;
                    jump = 1;
                    break;
                }
            }

            // Blend two premultiplied pairs in parallel. An exact byte alpha is
            // preserved at both endpoints, without relying on unsafe pointer code.
            [System.Runtime.CompilerServices.MethodImpl(
                System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            static int ScreenInk(int dest, int src)
            {
                if (dest == 0 || src == 0)
                    return dest | src;
                unchecked
                {
                    uint x = (uint)dest, y = (uint)src, inv = 256 - (y >> 24);
                    const uint mask = 0x00ff00ff;
                    return src +
                           (int)((((x & mask) * inv) >> 8 & mask) | ((((x >> 8) & mask) * inv) & 0xff00ff00));
                }
            }

            [System.Runtime.CompilerServices.MethodImpl(
                System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            void Hair(int start, double y, int dye, double heat)
            {
                if (heat < .9 || y < 0 || y >= depth - 1)
                    return;
                int i = (int)y, c = start + i * jump;
                var a = dyes[dye];
                px[c] = ScreenInk(px[c], a[(int)(heat * (1 + i - y))]);
                c += jump;
                px[c] = ScreenInk(px[c], a[(int)(heat * (y - i))]);
            }

            [System.Runtime.CompilerServices.MethodImpl(
                System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            void Soft(int start, double y, int r, int dye, double heat)
            {
                if (heat <= .8)
                    return;
                var a = dyes[dye];
                int lo = Math.Max(0, (int)y - r), hi = Math.Min(depth - 1, (int)y + r + 1);
                double s = 1.0 / (r + .65), v = (lo - y) * s;
                for (int i = lo, c = start + lo * jump; i <= hi; i++, v += s, c += jump)
                {
                    double f = 1 - v * v;
                    if (f > 0)
                        px[c] = ScreenInk(px[c], a[(int)(heat * f * f)]);
                }
            }

            void Glint(double u, double v, double size, int tint, double opacity)
            {
                if (opacity < .01 || size <= 0)
                    return;
                int r = (int)Math.Ceiling(size * 1.45), mid = (int)Math.Round(u);
                for (int x = Math.Max(0, mid - r); x <= Math.Min(limit - 1, mid + r); x++)
                {
                    double f = Math.Max(0, 1 - Math.Abs(x - u) / (r + .1));
                    int start = basePixel + x * step;
                    Soft(start, v, r, tint, 57 * opacity * f * f);
                    Hair(start, v, tint, 221 * opacity * f);
                    if (f > .72)
                        Soft(start, v, Math.Max(1, (int)(r * (f - .7) * 2)), tint, 179 * opacity * f);
                    if (f > .87)
                        Hair(start, v, W, 236 * opacity);
                }
            }

            // Fine lines for the last few percent of a charge. Lay short sections
            // of gold leaf on the same pixel surface as the light. A passing sheen
            // follows each curve. The brass itself stays still, even at the corners.
            struct Quill
            {
                internal readonly double[] x, y, taper;
                internal readonly double tint;
                internal readonly int colour;
                internal readonly int count;

                internal Quill(int dye, double gain, double x0, double y0, double x1, double y1, double x2,
                               double y2, double x3, double y3)
                {
                    colour = dye;
                    tint = gain;
                    // Precompute the centreline once. Distance sampling keeps density even
                    // where a vein curls back at its tip.
                    double arc = 0, ox = x0, oy = y0;
                    const int segments = 96;
                    var length = new double[segments + 1];
                    for (int i = 1; i <= segments; i++)
                    {
                        double s = i / (double)segments;
                        double tx = At(x0, x1, x2, x3, s), ty = At(y0, y1, y2, y3, s);
                        arc += Math.Sqrt((ox - tx) * (ox - tx) + (oy - ty) * (oy - ty));
                        length[i] = arc;
                        ox = tx;
                        oy = ty;
                    }
                    count = Math.Max(2, (int)Math.Ceiling(2.65 * arc));
                    x = new double[count];
                    y = new double[count];
                    taper = new double[count];
                    int seg = 1;
                    for (int i = 0; i < count; i++)
                    {
                        double f = (i + .5) / count, d = f * arc;
                        while (seg < segments && length[seg] < d)
                            seg++;
                        double s = (seg - 1 +
                                    (d - length[seg - 1]) / Math.Max(1e-6, length[seg] - length[seg - 1])) /
                                   segments;
                        x[i] = At(x0, x1, x2, x3, s);
                        y[i] = At(y0, y1, y2, y3, s);
                        taper[i] = Math.Sqrt(Math.Sin(Math.PI * f)) * (1 - .34 * f);
                    }
                }

                static double At(double p, double q, double r, double s, double a)
                {
                    double b = 1 - a;
                    return b * b * b * p + 3 * b * a * (b * q + a * r) + a * a * a * s;
                }
            }

            // One side of each motif. In the inverted edge frame the pendant points
            // towards the page. A deliberately open outline keeps moving text legible.
            static readonly Quill[] plume = { new Quill(G, .90, 4, 51, 12, 37, 6, 16, 60, 8),
                                              new Quill(W, .68, 9, 36, 26, 8, 34, 31, 92, 6),
                                              new Quill(M, .85, 8, 48, 18, 15, 43, 41, 77, 11),
                                              new Quill(I, .55, 4, 25, 4, 9, 23, 5, 51, 4),
                                              new Quill(G, .75, 14, 30, 26, 45, 42, 15, 32, 17),
                                              new Quill(W, .53, 24, 36, 37, 32, 27, 22, 31, 17),
                                              new Quill(G, .71, 32, 28, 55, 7, 64, 29, 112, 4),
                                              new Quill(M, .68, 13, 50, 10, 27, 51, 41, 66, 17),
                                              new Quill(G, .67, 2, 19, 11, 2, 26, 12, 34, 3) };
            static readonly Quill[] crescent = { new Quill(G, .91, .1, 24, 13, 24, 26, 8, 54, 9),
                                                 new Quill(M, .86, 2, 25, 31, 31, 38, 3, 92, 6),
                                                 new Quill(W, .73, 8, 21, 27, 28, 55, 7, 78, 10),
                                                 new Quill(G, .76, 22, 24, 36, 19, 20, 11, 41, 8),
                                                 new Quill(I, .54, 12, 23, 32, 37, 49, 6, 106, 7),
                                                 new Quill(G, .59, 26, 25, 60, 8, 62, 22, 120, 3),
                                                 new Quill(W, .59, 36, 16, 51, 25, 61, 16, 68, 14) };

            // Subpixel stamps composed directly into premultiplied BGRA. No paths,
            // brushes, extra windows or scratch framebuffers on the hot path.
            void Stamp(double x, double y, double radius, int dye, double heat)
            {
                if (heat < 1)
                    return;
                int x0 = Math.Max(0, (int)(x - radius + 1)), x1 = Math.Min(limit - 1, (int)(x + radius));
                int y0 = Math.Max(0, (int)(y - radius + 1)), y1 = Math.Min(depth - 1, (int)(y + radius));
                double k = 1 / (radius * radius);
                int[] ink = dyes[dye];
                for (int i = x0; i <= x1; i++)
                {
                    double a = 1 - (x - i) * (x - i) * k;
                    for (int j = y0, c = basePixel + i * step + y0 * jump; j <= y1; j++, c += jump)
                    {
                        double w = a - (y - j) * (y - j) * k;
                        if (w > 0)
                            px[c] = ScreenInk(px[c], ink[(int)(heat * w * w)]);
                    }
                }
            }

            void Scrollwork(Quill[] pattern, double origin, double dir, double dpi, double tm, double amount,
                            double peak)
            {
                if (amount < .006)
                    return;
                double r = .64 + .61 * dpi;
                for (int j = 0; j < pattern.Length; j++)
                {
                    var q = pattern[j];
                    double bright = j < 3 ? amount : peak * amount;
                    if (bright < .008)
                        continue;
                    double sweep =
                        Frac(tm * (j % 2 == 0 ? .13 : .19) + j * .382) * (q.count * 1.5) - .25 * q.count;
                    double gain = bright * q.tint * (.81 + .13 * Math.Sin(1.8 * tm + j * 2.31));
                    double width = 1 / (13 * dpi);
                    for (int i = 0; i < q.count; i++)
                    {
                        double f = gain * q.taper[i];
                        double d = (i - sweep) * width, w = Math.Max(0, 1 - d * d);
                        double k = w * w;
                        double x = origin + dir * q.x[i], y = q.y[i] * dpi;
                        if (j < 2 && (i & 1) == 0)
                            Stamp(x, y, 3.7 * dpi, D, 26 * f);
                        Stamp(x, y, r, q.colour, Math.Min(231, f * (92 + 89 * k) * dpi));
                        if (k > 0)
                            Stamp(x, y, r, W, Math.Min(230, f * k * 189 * dpi));
                    }
                    if (j == 0 || j == 2)
                    {
                        int i = (int)Math.Floor(sweep);
                        if (i >= 0 && i + 1 < q.count)
                        {
                            double b = sweep - i, x = q.x[i] + b * (q.x[i + 1] - q.x[i]),
                                   y = q.y[i] + b * (q.y[i + 1] - q.y[i]);
                            Glint(origin + dir * x, dpi * y, 3.2 * dpi, j == 0 ? G : I, gain * q.taper[i]);
                        }
                    }
                }
            }

            // A thin moon cut from two offset discs. Both horns fade into the sky.
            void Horn(double origin, double dpi, double tm, double brightness, double peak)
            {
                double cy = (12.3 + 1.2 * peak + .38 * Math.Sin(tm * 1.5)) * dpi;
                double radius = (6.15 + 2.5 * peak) * dpi;
                Stamp(origin, cy, 16 * dpi, D, 130 * brightness);
                Stamp(origin, cy, 12 * dpi, V, 75 * brightness);
                int a = (int)Math.Ceiling(radius + 2);
                int x0 = (int)Math.Round(origin), y0 = (int)Math.Round(cy);
                for (int i = -a; i <= a; i++)
                    for (int j = -a; j <= a; j++)
                    {
                        double x2 = x0 + i - origin, y2 = y0 + j - cy;
                        double dx = x2 - .23 * radius, dy = y2 + .34 * radius;
                        double outer = radius + .49 - Math.Sqrt(x2 * x2 + y2 * y2);
                        double inner = Math.Sqrt(dx * dx + dy * dy) - radius * .935 + .52;
                        double edge = Clamp(outer) * Clamp(inner);
                        if (edge < .001)
                            continue;
                        int x = x0 + i, y = y0 + j;
                        if (x < 0 || x >= limit || y < 0 || y >= depth)
                            continue;
                        int c = basePixel + x * step + y * jump;
                        double gild = Clamp((outer - .38) / dpi);
                        px[c] = ScreenInk(px[c], dyes[G][(int)(edge * brightness * 219)]);
                        px[c] = ScreenInk(px[c], dyes[W][(int)(edge * brightness * 232 * (1 - gild))]);
                    }
                double star = .66 + .24 * Math.Sin(2.7 * tm);
                Glint(origin + .42 * radius, cy - .4 * radius, 3.35 * dpi, I, brightness * star);
                Glint(origin - .58 * radius, cy + .78 * radius, 4.1 * dpi, G, brightness * (1 - star * .56));
                if (peak <= .003)
                    return;
                for (int i = 0; i < 5; i++)
                {
                    double f = peak * brightness * (.64 + .26 * Math.Cos(2 * tm - i * .9));
                    Glint(origin, (25.5 + 2.55 * i) * dpi, (i == 3 ? 3.6 : 1.18) * dpi, i == 3 ? G : W, f);
                }
            }

            void Lace(double dpi, double clock, double show, double level, double power, double summit,
                      double lift, double peak, double beat)
            {
                double center = .5 * (limit - 1), fit = Ease((center / dpi - 106) / 120);
                double open = Ease((level - .37) / .5) * show;
                for (int side = 0; side < 2; side++)
                {
                    double origin = side == 0 ? 0 : limit - 1, dir = side == 0 ? dpi : -dpi,
                           tm = clock + side * .93;
                    double r = 9 + 5 * power + 3.5 * lift;
                    double lumen = show * (.85 + .10 * Math.Sin(tm * 1.6) + .05 * beat);
                    Stamp(origin + dir * r, dpi * r, (8 + 6 * lift) * dpi, D, 100 * lumen);
                    Scrollwork(plume, origin, dir, dpi, tm, open, peak);
                    Glint(origin + dir * r, dpi * r, dpi * (4.5 + .63 * beat + 1.3 * power), G, lumen);
                    if (open > .01)
                    {
                        Glint(origin + dir * (r + 5), dpi * (r - 5), dpi * 2.2, I, .75 * open);
                        Glint(origin + dir * 27.8, dpi * 33.7, dpi * 2.6, G, .7 * open * peak);
                        for (int j = 0; j < 9; j++)
                        {
                            double f = j / 9.0, tint = (.6 + .36 * Math.Cos(tm * 2 - j * .87)) * peak * open;
                            Glint(origin + dir * (28 + 45 * f),
                                  dpi * (33 - 16 * f + 2.5 * Math.Sin(Math.PI * f)),
                                  (j == 4 ? 2.55 : 1.12) * dpi, j % 2 == 0 ? G : W, tint);
                        }
                    }
                    Scrollwork(crescent, center, dir, dpi, tm, fit * show * summit, peak);
                }
                double moon = fit * show * summit;
                if (moon > .01)
                    Horn(center, dpi, clock, moon, peak);
            }

            // Thread locations, the light moving over them and the loose sparks
            // all share this clock. The two waves meet at the centre of the seam.
            static double Front(double x, double half, double power, int edge)
            {
                double f = Clamp(x / half);
                double ripple = .5 - .5 * Math.Cos(13 * f + edge * 1.81);
                return (.027 + .037 * power) * f + .015 * f * (1 - f) * ripple;
            }

            // Bring the charged threads together for a beat, then carry the same
            // knots inwards. Displace both endpoints, including the leading knot
            // of each half. This also keeps the little travelling lights attached.
            void Unwind(double[] y, double x, double half, double phase, double power, double lift,
                        double elapsed, int edge, double room)
            {
                double age = elapsed - Front(x, half, power, edge);
                if (age <= 0)
                    return;
                double seam = Ease((half - x) / 65);
                double wave = x * .024 + edge * 1.67 - age * 9;
                double wind = Math.Sin(wave) * .57 + Math.Cos(wave * .49 - age * 5.5) * .43;
                double fold = Math.Sin(phase + x * .043 + age * 8) * seam;
                double speed = 1 + .19 * wind + .10 * fold;
                double go = Clamp((age - .047) * speed / .515);
                // A brief acceleration makes the transition from converging to
                // separating continuous. The tail slows as the sparks burn away.
                double sail = go * (2 - go) * Ease(go / .15);
                double pull = .55 * Ease(age / .061) * (1 - Ease((age - .052) / .109));
                double spine = lift > .001 ? y[4] : y[1];
                double target = 2 + spine * .6;
                double kindling = .53 + .23 * wind + .09 * fold;
                double angle = x * .021 - age * 7.5 + edge * .8;
                double co = Math.Cos(angle), si = Math.Sin(angle);
                double flutter = Math.Sin(x * .064 + age * 13 + phase) * seam;
                double takeoff = Math.Min(1, .36 + .64 * Ease(x / 78));
                double away = sail * takeoff * (.35 + .65 * power);
                double braid = .24 * Math.Sin(phase + x * .038 + age * 10) * seam;
                int n = lift > .001 ? 15 : 4;
                for (int j = 1; j < n; j++)
                {
                    double height = y[j] + (target - y[j]) * pull;
                    double eddy = co * bendCos[j] - si * bendSin[j];
                    double distance;
                    if (j == 1)
                        distance = kindling;
                    else if (j == 2)
                        distance = .28 + .13 * eddy + .045 * flutter;
                    else if (j == 3)
                        distance = .19 + .11 * wind + .04 * flutter;
                    else if (j < 7)
                        distance = kindling * .88 + (j == 4 ? .035 : (j == 5 ? braid : -braid));
                    else
                        distance = .38 + .23 * eddy + .14 * wind + .03 * flutter;
                    y[j] = height + Math.Max(0, room - height) * away * Math.Max(.02, distance);
                }
            }

            // Small pieces lift off the actual strand positions at their own
            // launch times. Their wakes lean along the field, never radially.
            void Shed(int edge, int side, double u, double dpi, double phase, double half, double extent,
                      double power, double lift, double peak, double brightness, bool horizontal, bool subtle)
            {
                if (u < .052 || u >= 1 || brightness < .008)
                    return;
                double sign = side == 0 ? 1 : -1, origin = side == 0 ? 0 : limit - 1;
                int count = (int)Math.Min(260, extent * (.068 + .194 * power) * (subtle ? .42 : 1)) + 3;
                double room = depth / dpi - 3;
                for (int i = 0; i < count; i++)
                {
                    double s = i + .439 * edge + .339 * side;
                    double p = Frac(s * .61803399 + .284), v = Frac(s * .754877667 + .6),
                           w = Frac(s * .56984029 + .37);
                    double d = (i + p) * extent / count;
                    double begin = Front(d, half, power, edge) + .055 + .125 * v * v;
                    double life = .34 + .42 * p;
                    double t = (u - begin) / life;
                    if (t <= 0 || t >= 1)
                        continue;
                    double alpha = brightness * Ease(t / .065) * (1 - Ease((t - .08) / .9)) * (.4 + .6 * w) *
                                   (1 - Ease((u - .64) / .30));
                    alpha *= Ease((extent - d) / 24) * (horizontal ? 1 : Ease(d / 42));
                    if (alpha < .01)
                        continue;
                    double tm = phase + begin * (.98 + power * .68) * (1 - .54 * begin);
                    Knots(right, d, half, tm, power, lift, peak, horizontal);
                    Unwind(right, d, half, tm, power, lift, begin, edge, room);
                    int strand = lift > .55 && i % 4 == 1 ? 5 : power > .32 && i % 3 == 0 ? 2 : 1;
                    double y = right[strand];
                    double draft = Math.Sin(d * .023 + 1.5 * edge);
                    double travel =
                        (.16 + .69 * v + .12 * draft) * (.38 + .62 * power) * Math.Max(0, room - y);
                    double slide = (p - .44 + .27 * draft) * (13 + 53 * power);
                    double curve = (w - .5 + .5 * draft) * (6 + 21 * power);
                    double progress = t * (2 - t), wind = progress * (1 - progress) * 4;
                    double head = origin + sign * dpi * (d + slide * progress + curve * wind);
                    double height = dpi * (y + travel * progress);
                    double size = (i % 11 == 0 ? 2.5 + 1.5 * w : .81 + 1.04 * p) * dpi * (1 - .39 * t);
                    int tint = i % 7 == 0 ? W : i % 4 == 0 ? G : strand == 2 ? I : i % 3 == 1 ? M : B;
                    if (i % 3 == 0 && t < .65)
                    {
                        for (int j = 1; j <= 8; j++)
                        {
                            double z = Math.Max(0, t - j * .009 * (.59 + p)), q = z * (2 - z);
                            double x = origin + sign * dpi * (d + slide * q + curve * q * (1 - q) * 4);
                            Stamp(x, dpi * (y + travel * q), 1.24 * dpi, tint, (9 - j) * 11 * alpha);
                        }
                    }
                    Glint(head, height, size, tint, alpha);
                }
            }

            // Phase offsets recur across every column of every edge. Split them
            // from the travelling waves so each knot uses six trig calls for the fan.
            static readonly double[] strandSin = new double[10], strandCos = new double[10],
                                     offsetSin = new double[10], offsetCos = new double[10];
            static readonly double[] bendCos = new double[15], bendSin = new double[15];

            static SilkBand()
            {
                for (int i = 0; i < bendCos.Length; i++)
                {
                    bendCos[i] = Math.Cos(2.39996 * i);
                    bendSin[i] = Math.Sin(2.39996 * i);
                }
                for (int i = 0; i < 10; i++)
                {
                    double a = i * 2.39996;
                    strandSin[i] = Math.Sin(a);
                    strandCos[i] = Math.Cos(a);
                    offsetSin[i] = Math.Sin(a * .341);
                    offsetCos[i] = Math.Cos(a * .341);
                }
            }

            static void Knots(double[] result, double x, double half, double phase, double power, double lift,
                              double peak, bool horizontal)
            {
                double f = x / half, meet = Ease((half - x) / 67);
                double corner = horizontal ? Math.Max(0, 1 - x / 53) * (3 + 5 * power) : 0;
                double lastWave = Wave(x, phase, 2) * meet;
                result[0] = .74 + .26 * lastWave;
                for (int i = 0; i < 3; i++)
                {
                    double span = 2 + power * (4 + i * 2.25) + lift * 1.8 + peak * 2.65;
                    result[i + 1] =
                        2.35 + (1 + (i == 2 ? lastWave : Wave(x, phase, i) * meet)) * span + corner;
                }
                if (lift < .001)
                    return;
                double envelope = Ease(f * 5) * Ease((1 - f) * 5);
                // Paired filaments share a spine. Their depth winds slowly through the
                // brighter thread, with a finer fast ripple travelling in the other direction.
                double tide = f * 8.5 - phase * 1.65 + .36 * Math.Cos(f * 17 + phase);
                double y =
                    7.5 + envelope *
                              (7.3 + peak * (9 + 7 * Math.Sin(tide) + 3.5 * Math.Sin(f * 17 + phase * 1.88)));
                result[4] = y;
                double twist = (1.55 + peak * 2.4) * envelope * Math.Sin(5.2 * tide + phase * 5.8);
                result[5] = y + twist;
                result[6] = y - twist;
                double a = f * 11 - phase * 1.54, b = f * 17 + phase, c = 27 * f - 1.9 * phase;
                double flowSin = (4 + peak * 6.5) * Math.Sin(a), flowCos = (4 + peak * 6.5) * Math.Cos(a);
                double fanCos = (y - 7) * .36 * Math.Sin(b) + 2.6 * Math.Cos(c);
                double fanSin = (y - 7) * .36 * Math.Cos(b) - 2.6 * Math.Sin(c);
                for (int i = 2; i < 10; i++)
                {
                    double side = flowSin * offsetCos[i] + flowCos * offsetSin[i] + fanCos * strandCos[i] +
                                  fanSin * strandSin[i];
                    result[5 + i] = Math.Max(.85, 7 + envelope * ((y - 7) * .64 + side));
                }
            }

            internal void Flow(Graphics g, Rectangle rect, int edge, float dpi, double level, double clock,
                               double show, double bright, double half, double extent, double power,
                               double summit, double lift, double peak, double beat, bool subtle,
                               double release)
            {
                Prepare(rect.Width, rect.Height, edge, g != null);
                bool horizontal = edge % 2 == 0;
                double born = clock;
                if (release > 0)
                {
                    // The old motion coasts for part of a beat. Keep the original density
                    // and reach instead of replaying the charge animation in reverse.
                    clock += release * (.98 + power * .68) * (1 - .54 * release);
                }
                double room = depth / dpi - 3;
                int glow = Math.Max(4, (int)((4.5 + 9.75 * power) * dpi));
                double ash = release > 0 ? 1 - Ease((release - .063) / .23) : 1;
                double lastLight = release > 0 ? 1 - Ease((release - .141) / .621) : 1;
                // Floor samples at the seam belong to exactly one half.
                int halfCount = (limit + 1) / 2;
                int m = Math.Min(halfCount, (int)Math.Ceiling(extent * dpi));
                int spread = (int)Math.Ceiling((2.72 + lift * 1.36) * dpi), n = lift > .001 ? 15 : 4;
                int quant = Math.Max(3, (int)(dpi * (peak > .001 ? 4.4 : 6.5)));
                int washDepth = (int)Math.Min(depth, dpi * (7 + power * 16 + lift * 12 + peak * 14));
                var haze = dyes[D];
                double rise = Ease((level - .12) / .39), meeting = Ease((level - .675) / .07);
                for (int side = 0; side < 2; side++)
                {
                    int ncol = side == 0 ? m : Math.Min(m, limit - halfCount);
                    double tm = clock + .93 * side;
                    if (lastLight < .001)
                    {
                        Shed(edge, side, release, dpi, born + .93 * side, half, extent, power, lift, peak,
                             bright, horizontal, subtle);
                        continue;
                    }
                    Knots(right, 0, half, tm, power, lift, peak, horizontal);
                    if (release > 0)
                        Unwind(right, 0, half, tm, power, lift, release, edge, room);
                    for (int p = 0; p < ncol; p += quant)
                    {
                        Array.Copy(right, left, n);
                        double d = (p + .5 * quant) / dpi;
                        Knots(right, (p + quant) / dpi, half, tm, power, lift, peak, horizontal);
                        if (release > 0)
                            Unwind(right, (p + quant) / dpi, half, tm, power, lift, release, edge, room);
                        for (int j = 0; j < n; j++)
                        {
                            speeds[j] = (right[j] - left[j]) / quant;
                        }
                        double taper = Math.Max(meeting, Ease((extent - d) / 55));
                        double entrance = horizontal ? .57 + .43 * Ease(d / 68) : Ease(d / 46);
                        double strength =
                            bright * taper * entrance * (.91 + .09 * Math.Cos(tm * 2 + d * .027));
                        double shine = 0, echo = 0, age = 0, crest = 0;
                        if (release > 0)
                        {
                            age = release - Front(d, half, power, edge);
                            double flare = Ease(age / .058) * (1 - Ease((age - .115) / .128));
                            double silk = .5 + .5 * Math.Cos(tm * 1.8 - d * .032 + age * 7.7);
                            double punch = (.19 + .81 * power) * (subtle ? .47 : 1);
                            shine = strength * flare * punch;
                            crest = shine * (.25 + .75 * silk * silk) * power * Ease(age / .10);
                            echo = strength * punch * (.64 + .36 * silk) * Ease((age - .069) / .1) *
                                   (1 - Ease((age - .19) / .39));
                            strength *= (1 - Ease((age - .139 - .066 * silk) / .486)) * lastLight;
                        }
                        double water = rise * Math.Max(Ease((extent * (.64 + .36 * power) - d) / 61),
                                                       Ease((level - .96) / .04));
                        double heather = summit * Ease((extent * .94 - d) / 62);
                        double deep = lift * Ease(d / 53) * Ease((extent - d) / 53) * strength;
                        double ridge = peak > .001 ? .5 + .5 * Math.Sin(.039 * d - 2.9 * tm) : 0;
                        double gleam = peak * deep * ridge * ridge * ridge * ridge * ridge;
                        double edgeHeat = bright * taper * entrance *
                                          (.93 + .07 * Math.Cos(tm * 2 + d * .027)) * (145 + 28 * lift);
                        if (release > 0)
                            edgeHeat *= 1 - Ease((age - .044) / .29);
                        int sky = (int)Math.Max(1, Math.Min(depth, washDepth * (.77 + .14 * left[0])));
                        double delta = 1.0 / sky;
                        // The short gradient normally repeats for all samples in a knot.
                        bool same = taper >= .99 && (horizontal || p >= dpi * 44) && sky <= wash.Length;
                        if (same)
                        {
                            double f = 1;
                            for (int y = 0; y < sky; y++, f -= delta)
                                wash[y] = haze[(int)(edgeHeat * f * f)];
                        }
                        for (int x = p; x < Math.Min(ncol, p + quant); x++)
                        {
                            int start = basePixel + (side == 0 ? x : limit - 1 - x) * step;
                            double fade = 1;
                            double lip = horizontal ? 1 : Ease(x / (dpi * 44));
                            // The falloff and gap are constant for almost the entire edge.
                            if (same)
                            {
                                if (jump == 1)
                                    Array.Copy(wash, 0, px, start, sky);
                                else
                                    for (int y = 0, at = start; y < sky; y++, at += jump)
                                        px[at] = wash[y];
                            }
                            else
                            {
                                double powerAtX =
                                    edgeHeat * lip * (taper < .99 ? Ease((extent - x / dpi) / 45) : 1);
                                for (int y = 0, at = start; y < sky; y++, at += jump, fade -= delta)
                                    px[at] = haze[(int)(powerAtX * fade * fade)];
                            }
                            double rib = left[1] * dpi;
                            Soft(start, rib, spread + 2, V, 76 * strength);
                            Hair(start, rib, V, 208 * strength);
                            Hair(start, rib + .81, B, 130 * strength);
                            if (shine + echo > .001)
                            {
                                // Pulse inside the moving strands. A cooler wake and
                                // fine gilt seam split off as the strands unfold.
                                Soft(start, rib, glow * 2, V, 121 * shine + 26 * echo);
                                Soft(start, rib, glow, M, 161 * shine + 35 * echo);
                                Soft(start, rib, spread + 1, I, 166 * shine + 46 * echo);
                                double leading = left[3] * dpi;
                                Soft(start, leading, glow, V, 81 * shine);
                                // A white-hot crest follows the accelerating edge of
                                // the braid. Warm flashes only catch its high folds.
                                Soft(start, rib + glow * .58, glow * 2, B, 123 * shine);
                                Soft(start, rib + glow * .74, glow, G, 89 * crest);
                                Hair(start, rib, G, 225 * shine + 26 * echo);
                                Hair(start, rib + .61 * dpi, W, 206 * shine + 48 * echo);
                                double inner = left[2] * dpi;
                                Soft(start, inner, glow, B, 127 * shine + 34 * echo);
                                Hair(start, inner, W, 165 * shine + 51 * echo);
                                if (deep > .001)
                                {
                                    double gold = left[6] * dpi;
                                    Soft(start, gold, glow, G, (69 * shine + 11 * echo) * ridge);
                                    Hair(start, gold, W, (187 * shine + 65 * echo) * ridge);
                                    Soft(start, left[4] * dpi, spread + 2, V, 118 * shine + 25 * echo);
                                }
                            }
                            if (water > .001)
                            {
                                double temp = water * strength;
                                Soft(start, left[2] * dpi, spread, I, 50 * temp);
                                Hair(start, left[2] * dpi, I, 229 * temp);
                            }
                            if (heather > .001)
                            {
                                double temp = heather * strength;
                                Soft(start, left[3] * dpi, spread, M, 46 * temp);
                                Hair(start, left[3] * dpi, M, 182 * temp);
                            }
                            if (deep > .001)
                            {
                                double centre = left[4] * dpi;
                                Soft(start, centre, spread + 3, V, 54 * deep);
                                Hair(start, centre, B, 181 * deep);
                                Hair(start, centre + .73, W, 77 * deep + 67 * gleam);
                                Hair(start, left[5] * dpi, M, 106 * deep + 33 * gleam);
                                Hair(start, left[6] * dpi, G, 54 * deep + 113 * gleam);
                                for (int j = 7; j < n; j++)
                                    Hair(start, left[j] * dpi,
                                         j % 3 == 0   ? M
                                         : j % 3 == 1 ? B
                                                      : I,
                                         (j % 2 == 0 ? 55 : 37) * deep);
                            }
                            if (shine > .001)
                            {
                                Soft(start, rib, spread + 1, W, 127 * shine);
                                Hair(start, rib, W, 239 * shine);
                                Hair(start, rib + 1.21 * dpi, G, 208 * crest);
                                Hair(start, left[2] * dpi, I, 216 * shine);
                                if (deep > .001)
                                {
                                    Soft(start, left[5] * dpi, glow, M, 118 * shine);
                                    Hair(start, left[6] * dpi, W, 153 * crest);
                                }
                            }
                            for (int j = 0; j < n; j++)
                                left[j] += speeds[j];
                        }
                    }
                    for (int k = 0; k < 3 && ash > .001; k++)
                    {
                        double f = Frac(tm * .31 + k * .34), x = f * extent;
                        double gain = ash * bright *
                                      (k == 0   ? 1
                                       : k == 1 ? rise
                                                : summit) *
                                      Math.Sin(f * Math.PI);
                        Knots(right, x, half, tm, power, lift, peak, horizontal);
                        if (release > 0)
                            Unwind(right, x, half, tm, power, lift, release, edge, room);
                        Glint(side == 0 ? dpi * x : limit - 1 - dpi * x, right[k + 1] * dpi,
                              (4.1 + 2.2 * power) * dpi,
                              k == 0   ? G
                              : k == 1 ? I
                                       : M,
                              gain);
                    }
                    // Tiny beads of light travel with the braid. Edge fading makes the
                    // handoff at the middle of the screen continuous in either direction.
                    if (peak > .001 && ash > .001)
                    {
                        for (int bead = 0; bead < 6; bead++)
                        {
                            double f = Frac(tm * .093 + bead / 6.0), x = f * extent;
                            Knots(right, x, half, tm, power, lift, peak, horizontal);
                            if (release > 0)
                                Unwind(right, x, half, tm, power, lift, release, edge, room);
                            double a = ash * peak * bright * Ease(x / 62) * Ease((extent - x) / 62) *
                                       (.58 + .31 * Math.Sin(tm * 2.3 + bead));
                            Glint(side == 0 ? dpi * x : limit - 1 - dpi * x, right[5 + bead % 2] * dpi,
                                  (1.9 + 1.35 * Math.Sin(f * Math.PI)) * dpi, bead % 2 == 0 ? W : G, a);
                        }
                    }
                    int count = subtle ? 11 : 47;
                    for (int j = 0; j < count; j++)
                    {
                        double amount = Clamp(2 + power * (Math.Min(27, count) - 1) + 19 * lift - j);
                        if (amount <= 0)
                            break;
                        double seed = j * .61803399 + .131 * side + .185 * edge;
                        double at = Frac(seed + .041 * Math.Sin(j * 2.7 + tm * .61));
                        double age = Frac(tm * (.33 + .29 * Frac(j * .44)) + .24 + seed * 3.6);
                        double x = extent * at,
                               y = 3 + (3 + level * (11 + 12 * Frac(seed * 4.73) +
                                                     24 * lift * (.48 + .52 * Math.Sin(3 * seed)))) *
                                           age;
                        double alpha = lastLight * amount * show * (.72 + .24 * Math.Sin(tm + seed)) *
                                       Math.Sin(Math.PI * age) * Ease((extent - x) / 17);
                        double size = j % 5 == 0 ? 2.1 + (1.6 + peak * 1.85) * Math.Sin(age * 3)
                                                 : .64 + 1.34 * Frac(seed * 1.41);
                        Glint(side == 0 ? dpi * x : limit - 1 - dpi * x, y * dpi, dpi * size,
                              j % 4 == 0   ? G
                              : j % 3 == 0 ? I
                              : j % 2 == 1 ? B
                                           : M,
                              alpha);
                    }
                    if (release > 0)
                        Shed(edge, side, release, dpi, born + .93 * side, half, extent, power, lift, peak,
                             bright, horizontal, subtle);
                }
                if (horizontal && ash > .001)
                    Lace(dpi, clock, show * ash, level, power, summit, lift, peak, beat);
                if (g != null)
                {
                    g.DrawImageUnscaled(clothImage, rect.Left, rect.Top);
                    g.Flush(FlushIntention.Sync);
                }
            }

            public void Dispose()
            {
                if (clothImage != null)
                {
                    clothImage.Dispose();
                    clothImage = null;
                }
                if (pinned.IsAllocated)
                    pinned.Free();
            }
        }

        // Four bounded edge buffers. Their workers only paint managed pixels.
        // Window handles, GDI and present calls stay on the tray's UI thread.
        internal sealed class Perimeter : IDisposable
        {
            readonly SilkBand[] canvas = { new SilkBand(), new SilkBand(), new SilkBand(), new SilkBand() };
            readonly Rectangle[] strips = new Rectangle[4];
            readonly Action<int> worker;
            double clock, charge, beat, release;
            float scale;
            bool subtle;

            internal Perimeter()
            {
                worker = Draw;
            }

            void Draw(int i)
            {
                var target = canvas[i];
                var box = strips[i];
                if (box.IsEmpty)
                    return;
                DrawBand(null, target, box, i, scale, clock, charge, beat, subtle, Math.Max(0, release));
            }

            internal void Frame(Layer[] edges, Rectangle screen, float dpi, double phase, double level,
                                double accent, bool quiet, double u, double newLevel, double newPhase,
                                double newBeat)
            {
                clock = phase;
                charge = level;
                beat = accent;
                subtle = quiet;
                scale = dpi;
                release = u;
                bool casting = u >= 0;
                for (int i = 0; i < 4; i++)
                {
                    if ((i & 1) != 0 && level < .17)
                    {
                        strips[i] = Rectangle.Empty;
                        if (edges[i] != null)
                            edges[i].Hide();
                        continue;
                    }
                    if (edges[i] == null)
                        edges[i] = new Layer("Wisp Aurora " + i);
                    strips[i] = casting ? Aurora.ReleaseBand(screen, i, dpi, level, quiet)
                                        : Aurora.Band(screen, i, dpi);
                }
                if (level > .52 && Environment.ProcessorCount >= 4 && screen.Width + screen.Height >= 2550)
                    System.Threading.Tasks.Parallel.For(0, 4, worker);
                else
                    for (int i = 0; i < 4; i++)
                        Draw(i);
                for (int i = 0; i < 4; i++)
                {
                    Rectangle area = strips[i];
                    if (area.IsEmpty)
                        continue;
                    Layer dest = edges[i];
                    canvas[i].Show(dest, area);
                    if (newLevel >= .012)
                    {
                        // A new paragraph can begin before the last embers go out.
                        Graphics g = dest.Composite(area);
                        Rectangle next = Aurora.Band(screen, i, dpi);
                        Paint(g, next, i, scale, newPhase, newLevel, newBeat, quiet);
                    }
                    dest.Present(area);
                }
            }

            public void Dispose()
            {
                foreach (var band in canvas)
                    band.Dispose();
            }
        }

        // Local coordinates run clockwise along the edge. Only narrow strips are composited.
        internal static void Paint(Graphics g, Rectangle band, int edge, float scale, double t, double level,
                                   double beat, bool subtle, double release = 0)
        {
            bool horizontal = (edge & 1) == 0;
            var flow = horizontal ? (wide ?? (wide = new SilkBand())) : (tall ?? (tall = new SilkBand()));
            DrawBand(g, flow, band, edge, scale, t, level, beat, subtle, release);
        }

        static void DrawBand(Graphics g, SilkBand flow, Rectangle band, int edge, float scale, double t,
                             double level, double beat, bool subtle, double release)
        {
            if (level < .012)
                return;
            bool horizontal = (edge & 1) == 0;
            double start = Ease(level / .082);
            double show = (subtle ? .58 : 1) * start;
            if (!horizontal)
                show *= Ease((level - .16) / .36);
            if (show < .01)
            {
                if (g == null)
                    flow.Prepare(band.Width, band.Height, edge, false);
                return;
            }
            float width = (horizontal ? band.Width : band.Height) / scale;
            double half = width * .5, power = Ease((level - .04) / .94);
            double reach = Ease((level - .045) / .63);
            double extent = Math.Min(half, 96) + (half - Math.Min(half, 96)) * reach;
            double bright = show * (.49 + .51 * level) * (.95 + .05 * beat);
            double summit = Ease((level - .51) / .31);
            double lift = subtle ? 0 : Ease((level - .62) / .29);
            double peak = subtle ? 0 : Ease((level - .825) / .175);
            double clock = t + edge * 1.62;
            flow.Flow(g, band, edge, scale, level, clock, show, bright, half, extent, power, summit, lift,
                      peak, beat, subtle, release);
        }
    }

    // Release is a phase of the existing perimeter. No new windows are needed.
    internal static partial class Starlight
    {
        internal static double Span(double power)
        {
            return .57 + .45 * Ease((power - .12) / .88);
        }

        internal static void ReleaseEdge(Graphics g, Rectangle band, int edge, float scale, double u,
                                         double force, bool subtle, double phase, double beat)
        {
            if (u < 0 || u >= 1 || force < .012)
                return;
            Paint(g, band, edge, scale, phase, force, beat, subtle, u);
        }
    }

}
