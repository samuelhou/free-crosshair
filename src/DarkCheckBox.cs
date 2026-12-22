using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FreeCrosshair
{
    /// <summary>Minimal monochrome checkbox styled for the obsidian studio theme.</summary>
    internal sealed class DarkCheckBox : CheckBox
    {
        private bool hovered;

        public DarkCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoSize = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush background = new SolidBrush(BackColor))
            {
                g.FillRectangle(background, ClientRectangle);
            }

            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;
            int boxSize = (int)Math.Round(16f * scale);
            int boxX = 1;
            int boxY = (Height - boxSize) / 2;

            Color fill;
            Color border;
            if (!Enabled)
            {
                fill = Theme.Surface;
                border = Color.FromArgb(46, 46, 54);
            }
            else if (Checked)
            {
                fill = hovered ? Theme.AccentHover : Theme.Accent;
                border = fill;
            }
            else
            {
                fill = hovered ? Theme.SurfaceAlt : Theme.Input;
                border = hovered ? Theme.BorderStrong : Theme.BorderStrong;
            }

            RectangleF boxRect = new RectangleF(boxX + 0.5f, boxY + 0.5f, boxSize - 1f, boxSize - 1f);
            using (GraphicsPath path = Ui.RoundedRect(boxRect, 4f * scale))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, Math.Max(1f, scale)))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }

            if (Checked)
            {
                using (Pen checkPen = new Pen(Enabled ? Theme.AccentText : Theme.Muted, Math.Max(1.7f, 1.9f * scale)))
                {
                    checkPen.StartCap = LineCap.Round;
                    checkPen.EndCap = LineCap.Round;
                    checkPen.LineJoin = LineJoin.Round;
                    PointF[] points = new PointF[]
                    {
                        new PointF(boxX + boxSize * 0.24f, boxY + boxSize * 0.53f),
                        new PointF(boxX + boxSize * 0.43f, boxY + boxSize * 0.72f),
                        new PointF(boxX + boxSize * 0.78f, boxY + boxSize * 0.30f)
                    };
                    g.DrawLines(checkPen, points);
                }
            }

            int textX = boxX + boxSize + (int)Math.Round(8f * scale);
            Rectangle textRect = new Rectangle(textX, 0, Math.Max(0, Width - textX), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? (Checked ? ForeColor : Theme.Muted) : Color.FromArgb(118, 118, 128),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            if (Focused && ShowFocusCues)
            {
                Rectangle focusRect = new Rectangle(textX - 2, 2, Math.Max(0, Width - textX + 1), Height - 4);
                ControlPaint.DrawFocusRectangle(g, focusRect, ForeColor, BackColor);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            Invalidate();
            base.OnCheckedChanged(e);
        }
    }
}
