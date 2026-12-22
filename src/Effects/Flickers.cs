// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed class Flickers : IDisposable
    {
        Layer slit, ash;
        readonly LetterEffects dust = new LetterEffects();
        double riftAt = -1;
        float riftScale;
        Rectangle strip;
        internal bool RiftActive
        {
            get
            {
                return riftAt >= 0;
            }
        }
        internal bool Erasing
        {
            get
            {
                return dust.Active;
            }
        }
        internal bool Busy
        {
            get
            {
                return RiftActive || Erasing;
            }
        }

        internal void Open(PanelMetric panel, double now)
        {
            if (panel.scale <= 0 || panel.bounds.Width < 100 || panel.bounds.Height < 90 ||
                panel.bounds.Width > 16384)
                return;
            riftAt = now;
            riftScale = panel.scale;
            strip = EdgeRenderer.RiftBox(panel.bounds, panel.scale);
        }

        internal void Crumble(Rectangle cell, double t, bool ink = false)
        {
            dust.Break(cell, t, ink);
        }

        internal void Example(Point pt, float scale, double t)
        {
            Crumble(LetterEffects.Cell(pt, (int)(30 * scale), (int)(15 * scale), scale), t);
        }

        internal void Render(double t, bool quiet)
        {
            if (RiftActive)
            {
                double u = (t - riftAt) / EdgeRenderer.RiftTime;
                if (u >= 1 || u < 0)
                {
                    riftAt = -1;
                    if (slit != null)
                        slit.Hide();
                }
                else
                {
                    if (slit == null)
                        slit = new Layer("Wisp Rift");
                    EdgeRenderer.Rift(slit.Begin(strip), strip, riftScale, u, quiet);
                    slit.Present(strip);
                }
            }
            if (Erasing)
            {
                var area = dust.Area(t);
                if (area.IsEmpty)
                {
                    EndErase();
                }
                else
                {
                    if (ash == null)
                        ash = new Layer("Wisp Letter magic");
                    dust.Paint(ash.Begin(area), t, quiet);
                    ash.Present(area);
                }
            }
        }

        internal void EndErase()
        {
            dust.Clear();
            if (ash != null)
                ash.Hide();
        }

        internal void Stop()
        {
            riftAt = -1;
            EndErase();
            if (slit != null)
                slit.Hide();
        }

        public void Dispose()
        {
            if (slit != null)
                slit.Dispose();
            if (ash != null)
                ash.Dispose();
        }
    }

}
