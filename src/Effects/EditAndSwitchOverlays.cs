// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed class EditAndSwitchOverlays : IDisposable
    {
        Layer switchLayer, editLayer;
        readonly LetterEffects letters = new LetterEffects();
        double switchAt = -1;
        float switchScale;
        Rectangle strip;
        internal bool AppSwitchActive
        {
            get
            {
                return switchAt >= 0;
            }
        }
        internal bool ShowingEdits
        {
            get
            {
                return letters.Active;
            }
        }
        internal bool Busy
        {
            get
            {
                return AppSwitchActive || ShowingEdits;
            }
        }

        internal void ShowAppSwitch(PanelMetric panel, double now)
        {
            if (panel.scale <= 0 || panel.bounds.Width < 100 || panel.bounds.Height < 90 ||
                panel.bounds.Width > 16384)
                return;
            switchAt = now;
            switchScale = panel.scale;
            strip = EdgeRenderer.AppSwitchBounds(panel.bounds, panel.scale);
        }

        internal void ShowEdit(Rectangle cell, double t, bool ink = false)
        {
            letters.Break(cell, t, ink);
        }

        internal void Example(Point pt, float scale, double t)
        {
            ShowEdit(LetterEffects.Cell(pt, (int)(30 * scale), (int)(15 * scale), scale), t);
        }

        internal void Render(double t, bool quiet)
        {
            if (AppSwitchActive)
            {
                double u = (t - switchAt) / EdgeRenderer.AppSwitchDuration;
                if (u >= 1 || u < 0)
                {
                    switchAt = -1;
                    if (switchLayer != null)
                        switchLayer.Hide();
                }
                else
                {
                    if (switchLayer == null)
                        switchLayer = new Layer("Wisp App switch");
                    EdgeRenderer.DrawAppSwitch(switchLayer.Begin(strip), strip, switchScale, u, quiet);
                    switchLayer.Present(strip);
                }
            }
            if (ShowingEdits)
            {
                var area = letters.Area(t);
                if (area.IsEmpty)
                {
                    EndEdits();
                }
                else
                {
                    if (editLayer == null)
                        editLayer = new Layer("Wisp Text edits");
                    letters.Paint(editLayer.Begin(area), t, quiet);
                    editLayer.Present(area);
                }
            }
        }

        internal void EndEdits()
        {
            letters.Clear();
            if (editLayer != null)
                editLayer.Hide();
        }

        internal void Stop()
        {
            switchAt = -1;
            EndEdits();
            if (switchLayer != null)
                switchLayer.Hide();
        }

        public void Dispose()
        {
            if (switchLayer != null)
                switchLayer.Dispose();
            if (editLayer != null)
                editLayer.Dispose();
        }
    }

}
