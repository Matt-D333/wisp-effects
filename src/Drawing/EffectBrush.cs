// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed class EffectBrush : IDisposable
    {
        const double Tau = Math.PI * 2;
        static readonly Color Lilac = Color.FromArgb(189, 129, 255), Purple = Color.FromArgb(117, 53, 224),
                              Honey = Color.FromArgb(255, 192, 91), White = Color.FromArgb(255, 254, 246);

        static Color A(Color c, double k)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, (int)Math.Round(k * 255))), c);
        }

        static PointF Rad(float x, float y, double r, double angle)
        {
            return new PointF(x + (float)(Math.Cos(angle) * r), y + (float)(Math.Sin(angle) * r));
        }

        internal static void Glow(Graphics g, float x, float y, float r, Color c, double alpha)
        {
            using (var q = new GraphicsPath())
            {
                q.AddEllipse(x - r, y - r, r * 2, r * 2);
                using (var b = new PathGradientBrush(q))
                {
                    b.CenterPoint = new PointF(x, y);
                    b.CenterColor = A(c, alpha);
                    b.SurroundColors = new Color[] { A(c, 0) };
                    b.Blend = new Blend { Positions = new float[] { 0, .25f, .55f, .8f, 1 },
                                          Factors = new float[] { 0, .04f, .26f, .65f, 1 } };
                    g.FillPath(b, q);
                }
            }
        }

        internal static void Twinkle(Graphics g, float x, float y, float r, double op, bool warm, bool star,
                                     int angle)
        {
            if (op < .015 || r <= 0)
                return;
            var artist = Themes.Current.Design;
            Color tint = artist.PaintColour(warm ? Honey : Lilac);
            Color bright = artist.PaintColour(White);
            Color dark = artist.PaintColour(warm ? Color.FromArgb(159, 61, 13) : Color.FromArgb(74, 20, 163));
            if (!star)
            {
                Glow(g, x, y, 3.35f * r, artist.PaintColour(warm ? Honey : Purple), op * .79);
                using (var b = new SolidBrush(A(dark, .76 * op)))
                {
                    g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
                    b.Color = A(tint, op);
                    g.FillEllipse(b, x - r * .79f, y - r * .79f, 1.58f * r, 1.58f * r);
                    b.Color = A(bright, .86 * op);
                    g.FillEllipse(b, x - r * .52f, y - r * .52f, r * 1.04f, r * 1.04f);
                }
                return;
            }
            Glow(g, x, y, r * 2.1f, dark, .53 * op);
            Glow(g, x, y, r * 1.31f, tint, .97 * op);
            double turn = angle * Tau / 360;
            var center = new PointF(x, y);
            using (var p = new Pen(A(tint, .7 * op), Math.Max(.77f, r * .21f)))
            {
                p.LineJoin = LineJoin.Round;
                for (int k = 0; k < 4; k++)
                {
                    double phase = turn + k * Tau / 4;
                    double length = (k % 2 == 0 ? 1.38 : 1.06) * r;
                    p.Width = Math.Max(.76f, r * .24f);
                    p.Color = A(tint, .69 * op);
                    g.DrawLine(p, center, Rad(x, y, length, phase));
                    p.Width = Math.Max(.72f, r * .105f);
                    p.Color = A(bright, op);
                    g.DrawLine(p, center, Rad(x, y, length * .81, phase));
                    if (r > 4)
                        g.DrawLine(p, center, Rad(x, y, r * .43, phase + Tau / 8));
                }
            }
            using (var b = new SolidBrush(A(bright, op)))
                g.FillEllipse(b, x - r * .235f, y - r * .235f, r * .47f, r * .47f);
        }

        // Cached fade phases keep moving frames inexpensive.
        const int Phases = 24;
        readonly Dictionary<int, Bitmap> sparks = new Dictionary<int, Bitmap>();

        ColourMap lastTint;

        internal Bitmap Spark(int kind, float s, float progress, ColourMap tint)
        {
            if (lastTint != tint)
            {
                ClearSparks();
                lastTint = tint;
            }
            int bucket = (int)Math.Round(s * 4);
            int phase = Math.Max(0, Math.Min(Phases - 1, (int)(progress * Phases)));
            int key = (bucket * 16 + kind) * Phases + phase;
            Bitmap im;
            if (!sparks.TryGetValue(key, out im))
            {
                float t = (phase + .5f) / Phases;
                float peak = (float)Math.Sin(Math.Min(1, t * 2.1) * Math.PI * .5);
                double op = Math.Min(1, .68 + peak * .53) * Math.Pow(1 - t, 1.35);
                float radius = (kind == 0   ? 1.30f
                                : kind == 1 ? 1.10f
                                : kind == 2 ? 5.52f
                                : kind == 3 ? 4.12f
                                            : 3.1f) *
                               bucket / 4f;
                bool star = kind > 1;
                float r = radius * (star ? .68f + .55f * (float)Math.Sin(t * Math.PI * 1.32) : 1 - .5f * t);
                int half = (int)Math.Ceiling(radius * 2.8f) + 2;
                im = new Bitmap(half * 2, half * 2, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(im))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Twinkle(g, half, half, r, op, kind == 1 || kind == 3, star,
                            (int)((kind == 3 ? -27 : 24) * t - 8));
                }
                sparks[key] = im;
            }
            return im;
        }

        // Choose one of six allied strokes per press. Keep timing identical to the clip.
        internal const int SpellCount = 6;
        internal const double ClickLife = .32;

        internal static void DrawClick(Graphics g, float x, float y, float s, float t, bool subtle, int spell,
                                  float opacity = 1, ThemeDesign design = null)
        {
            if (t < 0 || t >= 1)
                return;
            GestureClips.Paint(g, (GestureKind)((int)GestureKind.Click1 + spell), t, x, y, s * (subtle ? .76f : 1),
                        opacity * (subtle ? .62f : 1), design: design);
        }

        public void Dispose() { ClearSparks(); }

        void ClearSparks()
        {
            foreach (Bitmap a in sparks.Values)
                a.Dispose();
            sparks.Clear();
        }
    }

}
