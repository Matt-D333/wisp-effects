// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WispDesktop
{
    // A real sample of the theme's edge is cached on resize. Static tiles
    // don't run animation timers or change the shared desktop selection.
    internal sealed class ThemeTile : Button
    {
        readonly Theme theme;
        readonly Font heading = new Font("Segoe UI Semibold", 11);
        readonly Font caption = new Font("Segoe UI", 9);
        bool hover;
        Bitmap strip;
        readonly Bitmap landscape;
        ThemeDesign drawnWith;

        internal ThemeTile(Theme profile)
        {
            theme = profile;
            using (var data = typeof(ThemeTile).Assembly.GetManifestResourceStream("Wisp.Cards." + theme.Id))
                if (data != null)
                    using (var art = Image.FromStream(data))
                        landscape = new Bitmap(art);
            AccessibleName = theme.Name;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            TabStop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                     true);
            RefreshTheme();
        }

        internal void RefreshTheme()
        {
            AccessibleDescription = Themes.Current == theme ? "Selected" : theme.Motto;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            if (strip != null)
            {
                strip.Dispose();
                strip = null;
            }
            base.OnSizeChanged(e);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return DesiredSize(Height < 84 * caption.GetHeight() / caption.GetHeight(96f));
        }

        Size DesiredSize(bool compact)
        {
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            int margin = (int)Math.Round(12 * caption.GetHeight() / caption.GetHeight(96f));
            int name = TextRenderer.MeasureText(theme.Name, heading, Size.Empty, flags).Width;
            int line = TextRenderer.MeasureText(theme.Motto, caption, Size.Empty, flags).Width;
            if (compact)
                return new Size(name + 3 * margin, 4 * margin);
            return new Size(Math.Max(name + 3 * margin, line + 2 * margin), 7 * margin);
        }

        internal int MinimumSpan(bool compact)
        {
            double scale = caption.GetHeight() / caption.GetHeight(96f);
            return (int)Math.Ceiling(DesiredSize(compact).Width / scale);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            bool active = Themes.Current == theme, high = SystemInformation.HighContrast;
            var g = e.Graphics;
            float dpi = g.DpiX / 96f;
            int m = (int)(12 * dpi);
            if (Width < 2 * m || Height < 4 * m)
                return;
            Color accent = high ? SystemColors.WindowText : theme.Accent;
            g.Clear(high ? SystemColors.Window : Parent.BackColor);
            if (!high)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var shape = StudioArt.Frame(ClientSize, 11 * dpi, dpi))
                using (var paper = new SolidBrush(theme.Ink))
                using (var wash = new LinearGradientBrush(ClientRectangle,
                           Color.FromArgb(active ? 34 : hover ? 24 : 9, accent),
                           Color.FromArgb(54, 0, 0, 0), 76))
                using (var border = new Pen(Color.FromArgb(active ? 255 : hover ? 156 : 52, accent),
                                            (active ? 1.45f : .75f) * dpi))
                {
                    g.FillPath(paper, shape);
                    g.FillPath(wash, shape);
                    if (strip == null || drawnWith != theme.Design)
                    {
                        if (strip != null)
                            strip.Dispose();
                        drawnWith = theme.Design;
                        strip = new Bitmap(Width, Height);
                        using (var art = Graphics.FromImage(strip)) DrawStrip(art, theme, dpi);
                    }
                    var state = g.Save();
                    g.SetClip(shape, CombineMode.Intersect);
                    g.DrawImageUnscaled(strip, 0, 0);
                    g.Restore(state);
                    g.DrawPath(border, shape);
                }
            }
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, theme.Name, heading, new Rectangle(m, m - 2, Width - m * 3, 2 * m),
                                  active ? accent
                                  : high ? SystemColors.WindowText
                                         : Color.WhiteSmoke,
                                  flags);
            if (Height >= 7 * m)
                TextRenderer.DrawText(g, theme.Motto, caption, new Rectangle(m, 3 * m, Width - m * 2, 2 * m),
                                      high ? SystemColors.WindowText : Color.FromArgb(214, 215, 228), flags);
            if (active)
            {
                float x = Width - 1.6f * m, y = m + 7 * dpi;
                using (var dot = new SolidBrush(accent))
                using (var tick = new Pen(high ? SystemColors.Window : theme.Ink, 1.35f * dpi))
                {
                    g.FillEllipse(dot, x - 6 * dpi, y - 6 * dpi, 12 * dpi, 12 * dpi);
                    g.DrawLines(tick, new[] { new PointF(x - 3 * dpi, y), new PointF(x - dpi, y + 2 * dpi),
                                             new PointF(x + 3 * dpi, y - 2 * dpi) });
                }
            }
            if (high && (active || hover))
                g.DrawRectangle(SystemPens.WindowText, 0, 0, Width - 1, Height - 1);
            if (Focused)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(3, 3, Width - 6, Height - 6), accent,
                                                theme.Ink);
        }

        void DrawStrip(Graphics g, Theme profile, float dpi)
        {
            if (landscape != null)
            {
                int w = Math.Min((int)(Width * 1.08f), (int)(Height * 2.86f));
                int h = w * landscape.Height / landscape.Width;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                var recipe = profile.Design.Colours;
                if (recipe == null || recipe.Matches(ColourRecipe.Original))
                    g.DrawImage(landscape, Width - w, Height - h, w, h);
                else
                    using (var attributes = new ImageAttributes())
                    {
                        // Columns preserve white. Map the two basis colours once
                        // here, before the preview's edge is painted in its own colours.
                        int red = recipe.Map(0xff0000), yellow = recipe.Map(0xffff00);
                        var matrix = new ColorMatrix();
                        for (int i = 0; i < 3; i++)
                        {
                            int shift = (2 - i) * 8;
                            float low = ((red >> shift) & 255) / 255f;
                            float high = ((yellow >> shift) & 255) / 255f;
                            matrix[0, i] = low;
                            matrix[1, i] = high - low;
                            matrix[2, i] = 1 - high;
                        }
                        attributes.SetColorMatrix(matrix);
                        g.DrawImage(landscape, new Rectangle(Width - w, Height - h, w, h),
                                    0, 0, landscape.Width, landscape.Height, GraphicsUnit.Pixel, attributes);
                    }
            }
            else if (profile.Design.Vectors != null)
            {
                // Show the design's own Save gesture even before the author adds
                // a card. Painting a different tile must never switch themes.
                float size = Math.Min(Width / 142f, Height / 70f);
                Marks.Gesture(g, GestureKind.Save, .49, Width * .77f, Height * .62f, size, .98,
                              design: profile.Design);
            }
            var ink = profile.Ink;
            using (var shade = new LinearGradientBrush(ClientRectangle, ink, Color.Transparent, 0f))
            {
                shade.InterpolationColors = new ColorBlend {
                    Positions = new[] { 0f, .50f, .76f, 1f },
                    Colors = new[] { ink, Color.FromArgb(207, ink), Color.FromArgb(52, ink),
                                     Color.FromArgb(94, ink) }
                };
                g.FillRectangle(shade, ClientRectangle);
            }
            using (var fade = new LinearGradientBrush(ClientRectangle, ink, Color.Transparent, 90f))
            {
                fade.InterpolationColors = new ColorBlend {
                    Positions = new[] { 0f, .24f, .53f, .77f, 1f },
                    Colors = new[] { ink, Color.FromArgb(229, ink), Color.FromArgb(8, ink),
                                     Color.FromArgb(14, ink), Color.FromArgb(240, ink) }
                };
                g.FillRectangle(fade, ClientRectangle);
            }
            float scale = Math.Min(.44f * dpi, Height / 162f);
            EdgeRenderer.Paint(g, new Rectangle(0, Height / 2, Width, Height - Height / 2), 2, scale, 5.4,
                            .97, .72, false, 0, profile.Id);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (strip != null)
                    strip.Dispose();
                if (landscape != null)
                    landscape.Dispose();
                heading.Dispose();
                caption.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
