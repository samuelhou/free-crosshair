using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FreeCrosshair
{
    /// <summary>A check box that stays legible on the app's dark background.</summary>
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

            // Some visuals of the parent form may have a different background.
            using (SolidBrush background = new SolidBrush(BackColor))
            {
                g.FillRectangle(background, ClientRectangle);
            }

            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;
            int boxSize = (int)Math.Round(18f * scale);
            int boxX = 1;
            int boxY = (Height - boxSize) / 2;

            Color fill;
            Color border;
            if (!Enabled)
            {
                fill = Theme.SurfaceAlt;
                border = Theme.Border;
            }
            else if (Checked)
            {
                // A dark tick box with a bright check mark. Keeping the fill quiet avoids
                // the heavy glowing edge that a solid accent block gave the controls.
                fill = Theme.AccentDim;
                border = hovered ? Color.FromArgb(112, Theme.Accent) : Color.FromArgb(50, 78, 67);
            }
            else
            {
                fill = hovered ? Theme.SurfaceHover : Theme.Input;
                border = hovered ? Color.FromArgb(115, Theme.Accent) : Theme.Border;
            }

            RectangleF boxRect = new RectangleF(boxX + 0.5f, boxY + 0.5f, boxSize - 1f, boxSize - 1f);
            using (GraphicsPath path = Ui.RoundedRect(boxRect, 4.5f * scale))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, Math.Max(1f, scale)))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }

            if (Checked)
            {
                using (Pen checkPen = new Pen(Enabled ? Theme.Accent : Theme.Muted, Math.Max(1.8f, 2.1f * scale)))
                {
                    checkPen.StartCap = LineCap.Round;
                    checkPen.EndCap = LineCap.Round;
                    checkPen.LineJoin = LineJoin.Round;
                    PointF[] points = new PointF[]
                    {
                        new PointF(boxX + boxSize * 0.25f, boxY + boxSize * 0.52f),
                        new PointF(boxX + boxSize * 0.43f, boxY + boxSize * 0.70f),
                        new PointF(boxX + boxSize * 0.77f, boxY + boxSize * 0.31f)
                    };
                    g.DrawLines(checkPen, points);
                }
            }

            int textX = boxX + boxSize + (int)Math.Round(6f * scale);
            Rectangle textRect = new Rectangle(textX, 0, Math.Max(0, Width - textX), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? ForeColor : Theme.Faint,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            if (Focused && ShowFocusCues)
            {
                Rectangle focusRect = new Rectangle(textX - 2, 1, Math.Max(0, Width - textX + 1), Height - 3);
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
