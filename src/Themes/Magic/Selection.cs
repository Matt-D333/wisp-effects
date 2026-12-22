// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    internal sealed partial class MagicDesign
    {
        static int Shade(int colour, double amount)
        {
            return ((int)Math.Min(255, Math.Max(0, amount)) << 24) | colour;
        }

        static void Stroke(Graphics g, Pen pen, float a, float b, float y, float radius, int rgb,
                           double alpha)
        {
            if (alpha < 1 || Math.Abs(b - a) < .2)
                return;
            pen.Width = radius;
            pen.Color = Color.FromArgb(Shade(rgb, alpha));
            g.DrawLine(pen, a, y, b, y);
        }

        static void Edge(Graphics g, Pen pen, Rectangle r, float side, float s, double age,
                         double opacity, bool corner)
        {
            float x = side < 0 ? r.Left : r.Right;
            float bow = x + side * .84f * s;
            pen.Width = 1.82f * s;
            pen.Color = Color.FromArgb(Shade(0x5622cd, 69 * opacity));
            g.DrawLine(pen, x, r.Top, x, r.Bottom);
            pen.Width = .65f * s;
            pen.Color = Color.FromArgb(Shade(0xc0caff, 194 * opacity));
            g.DrawBezier(pen, x, r.Top, bow, r.Top + r.Height * .27f, bow, r.Bottom - r.Height * .27f,
                         x, r.Bottom);
            if (!corner)
                return;

            float arm = Math.Min(r.Width * .43f, 13 * s);
            float lift = (1.84f + .41f * (float)Math.Sin(age * 2.91)) * s;
            float y = r.Top;
            pen.Width = .73f * s;
            pen.Color = Color.FromArgb(Shade(0x6545cf, opacity * 176));
            g.DrawBezier(pen, x - side * arm, y, x - side * arm * .18f, y, x + side * 5 * s, y - 2 * lift,
                         x, y + .67f * s);
            pen.Color = Color.FromArgb(Shade(0xffdd97, opacity * 226));
            g.DrawBezier(pen, x - side * arm, y, x - side * 2 * s, y - 2 * lift, x, y - lift, x, y + 2 * s);
            float tip = x + side * 1.7f * s;
            float h = y - lift;
            Stroke(g, pen, tip - 1.82f * s, tip + 1.82f * s, h, .59f * s, 0xfff6da, 234 * opacity);
            g.DrawLine(pen, tip, h - 1.27f * s, tip, h + 1.27f * s);
        }

        internal override void DrawSelection(Graphics g, Rectangle[] boxes, double age, double amount,
                                      float scale, bool reverse)
        {
            using (var pen = new Pen(Color.White)) using (var spark = new SolidBrush(Color.White))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                for (int i = 0; i < boxes.Length; i++)
                {
                    var r = boxes[i];
                    bool first = i == 0;
                    double opacity = amount * (first ? 1 : .86 - .018 * i);
                    float sign = reverse ? -1 : 1;
                    float lead = reverse ? r.Left : r.Right;
                    float end = reverse ? r.Right : r.Left;
                    float y = r.Bottom - .17f * scale;
                    float s = SelectionLight.AccentScale(r.Height, scale);
                    Edge(g, pen, r, sign, s, age, opacity, false);
                    Edge(g, pen, r, -sign, s, age, opacity, i == boxes.Length - 1);
                    Stroke(g, pen, end, lead, r.Top, 3.5f * s, 0x704fee, opacity * 49);
                    Stroke(g, pen, end, lead, y, 3.75f * s, 0x5622cc, opacity * 44);
                    Stroke(g, pen, end, lead, y, 1.08f * s, 0xa575ff, opacity * 181);
                    Stroke(g, pen, end, lead, r.Top, .76f * s, 0x84cfff, opacity * 138);
                    double shimmer = .5 - .5 * Math.Cos(age * 2.04 + .31 * i);
                    float spot = end + sign * (float)shimmer * r.Width;
                    float reach = Math.Min(25 * s, r.Width * .18f);
                    for (int part = 1; part <= 5; part++)
                    {
                        float blur = reach * part / 5;
                        Stroke(g, pen, Math.Max(r.Left, spot - blur), Math.Min(r.Right, spot + blur), r.Top,
                               s * (1 + .15f * part), 0xe1eeff, opacity * 31);
                    }
                    float glow = Math.Min(31 * s, r.Width);
                    for (int part = 0; part < 9; part++)
                    {
                        float from = lead - sign * part * glow / 9;
                        float to = lead - sign * (part + 1) * glow / 9;
                        double heat = opacity * (9 - part) / 9.0;
                        Stroke(g, pen, from, to, y, 4.4f * s, 0x884eff, 73 * heat);
                        Stroke(g, pen, from, to, y, 1.17f * s, 0xffe3a3, 232 * heat);
                    }
                    Stroke(g, pen, lead, lead - sign * 1.1f * s, r.Top + .5f * s, s, 0xffdc91, 205 * opacity);
                    int points = Math.Max(1, Math.Min(11, (int)(r.Width / (32 * s))));
                    for (int j = 0; j <= points; j++)
                    {
                        double cycle = age * .82 + j * .618 + i * .376;
                        double k = cycle - Math.Floor(cycle);
                        double f = j == 0 ? 0 : (j - .73 + .51 * k) / points;
                        float x = lead - sign * (float)(r.Width * f);
                        float h = y + (j == 0 ? 0 : (float)(2.1 * k) * s);
                        double a = opacity * (j == 0 ? .9 : .85 * Math.Sin(Math.PI * k));
                        float q = s * (j == 0 ? 2.87f : .81f);
                        spark.Color = Color.FromArgb(Shade(0x835dff, a * 78));
                        g.FillEllipse(spark, x - q * 1.4f, h - q * 1.4f, q * 2.8f, q * 2.8f);
                        spark.Color = Color.FromArgb(Shade(j % 2 == 0 ? 0xffedbc : 0xbcf3ff, a * 252));
                        g.FillEllipse(spark, x - q * .61f, h - q * .61f, q * 1.22f, q * 1.22f);
                        if (j == 0)
                        {
                            Stroke(g, pen, x - q * 1.7f, x + q * 1.7f, h, .72f * s, 0xfff0ce, a * 221);
                            g.DrawLine(pen, x, h - q, x, h + q);
                        }
                    }
                }
            }
        }
    }
}
