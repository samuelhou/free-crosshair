using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FreeCrosshair
{
    /// <summary>
    /// Minimal monochrome dark dropdown replacing the native white WinForms ComboBox chrome.
    /// C# 5 compatible for .NET Framework 4.x csc.exe.
    /// </summary>
    internal sealed class DarkSelect : Control
    {
        private readonly List<object> items = new List<object>();
        private int selectedIndex = -1;
        private bool hovered;
        private bool menuOpen;
        private ContextMenuStrip menu;

        public event EventHandler SelectedIndexChanged;

        public DarkSelect()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            Size = new Size(220, 32);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public List<object> Items
        {
            get { return items; }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                int next = value;
                if (items.Count == 0) next = -1;
                else if (next < 0) next = 0;
                else if (next >= items.Count) next = items.Count - 1;
                if (next == selectedIndex) return;
                selectedIndex = next;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public object SelectedItem
        {
            get
            {
                if (selectedIndex < 0 || selectedIndex >= items.Count) return null;
                return items[selectedIndex];
            }
        }

        public void AddRange(object[] values)
        {
            if (values == null) return;
            for (int i = 0; i < values.Length; i++) items.Add(values[i]);
            Invalidate();
        }

        public void ClearItems()
        {
            items.Clear();
            selectedIndex = -1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;
            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill = (hovered || menuOpen) ? Theme.SurfaceAlt : Theme.Input;
            Color border = (Focused || menuOpen) ? Theme.BorderStrong : (hovered ? Color.FromArgb(52, 52, 60) : Theme.Border);

            using (GraphicsPath path = Ui.RoundedRect(box, 6f * scale))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, Math.Max(1f, scale)))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }

            string text = SelectedItem != null ? SelectedItem.ToString() : "";
            int padLeft = (int)Math.Round(10f * scale);
            int padRight = (int)Math.Round(28f * scale);
            Rectangle textRect = new Rectangle(padLeft, 0, Math.Max(0, Width - padLeft - padRight), Height);
            TextRenderer.DrawText(g, text, Font, textRect, Enabled ? ForeColor : Theme.Faint,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            float cx = Width - 14f * scale;
            float cy = Height / 2f;
            float arm = 3.5f * scale;
            using (Pen chevron = new Pen(Enabled ? Theme.Muted : Theme.Faint, Math.Max(1.2f, 1.35f * scale)))
            {
                chevron.StartCap = LineCap.Round;
                chevron.EndCap = LineCap.Round;
                chevron.LineJoin = LineJoin.Round;
                g.DrawLines(chevron, new PointF[]
                {
                    new PointF(cx - arm, cy - arm * 0.45f),
                    new PointF(cx, cy + arm * 0.55f),
                    new PointF(cx + arm, cy - arm * 0.45f)
                });
            }
        }

        private void OpenMenu()
        {
            if (!Enabled || items.Count == 0) return;
            DisposeMenu();
            menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkColorTable());
            menu.ShowImageMargin = false;
            menu.BackColor = Theme.Surface;
            menu.ForeColor = Theme.Text;
            menu.Font = Font;
            menu.AutoSize = false;
            int itemH = 30;
            menu.Size = new Size(Math.Max(Width, 160), items.Count * itemH + 8);
            menu.Padding = new Padding(4);

            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                string label = items[i] != null ? items[i].ToString() : "";
                ToolStripMenuItem mi = new ToolStripMenuItem(label);
                mi.ForeColor = idx == selectedIndex ? Theme.Text : Theme.Muted;
                mi.Font = idx == selectedIndex ? Theme.BodyBold : Font;
                mi.AutoSize = false;
                mi.Size = new Size(menu.Width - 8, itemH);
                mi.TextAlign = ContentAlignment.MiddleLeft;
                mi.Click += delegate { SelectedIndex = idx; };
                menu.Items.Add(mi);
            }

            menu.Closed += delegate
            {
                menuOpen = false;
                Invalidate();
            };

            menuOpen = true;
            Invalidate();
            menu.Show(this, new Point(0, Height + 4));
        }

        private void DisposeMenu()
        {
            if (menu != null)
            {
                menu.Dispose();
                menu = null;
            }
        }

        protected override void OnClick(EventArgs e)
        {
            Focus();
            OpenMenu();
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || (e.Alt && e.KeyCode == Keys.Down))
            {
                OpenMenu();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down && selectedIndex < items.Count - 1)
            {
                SelectedIndex = selectedIndex + 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up && selectedIndex > 0)
            {
                SelectedIndex = selectedIndex - 1;
                e.Handled = true;
            }
            base.OnKeyDown(e);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) DisposeMenu();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Minimal dark numeric input replacing the default bright-white WinForms NumericUpDown.
    /// Supports keyboard editing, mouse wheel stepping, and quiet inline -/+ buttons.
    /// </summary>
    internal sealed class DarkNumberInput : Control
    {
        private readonly TextBox editor;
        private int minimum;
        private int maximum = 100;
        private int value;
        private int increment = 1;
        private bool hovered;
        private bool updatingText;
        private int hoverBtn = -1; // -1 none, 0 minus, 1 plus

        public event EventHandler ValueChanged;

        public DarkNumberInput()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Mono;

            editor = new TextBox();
            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = Theme.Input;
            editor.ForeColor = Theme.Text;
            editor.Font = Theme.Mono;
            editor.TextAlign = HorizontalAlignment.Center;
            editor.Text = "0";
            editor.ImeMode = ImeMode.Disable;
            editor.TextChanged += Editor_TextChanged;
            editor.KeyDown += Editor_KeyDown;
            editor.GotFocus += delegate { Invalidate(); };
            editor.LostFocus += delegate { CommitText(); Invalidate(); };
            Controls.Add(editor);
            Size = new Size(104, 30);
            LayoutEditor();
        }

        public int Minimum
        {
            get { return minimum; }
            set
            {
                minimum = value;
                if (this.value < minimum) Value = minimum;
            }
        }

        public int Maximum
        {
            get { return maximum; }
            set
            {
                maximum = value;
                if (this.value > maximum) Value = maximum;
            }
        }

        public int Increment
        {
            get { return increment; }
            set { increment = value < 1 ? 1 : value; }
        }

        public int Value
        {
            get { return value; }
            set
            {
                int clamped = Geometry.Clamp(value, minimum, maximum);
                bool changed = clamped != this.value;
                this.value = clamped;
                SyncText();
                if (changed && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        private void SyncText()
        {
            updatingText = true;
            try
            {
                string next = value.ToString();
                if (editor.Text != next) editor.Text = next;
            }
            finally
            {
                updatingText = false;
            }
        }

        private void CommitText()
        {
            int parsed;
            if (int.TryParse(editor.Text.Trim(), out parsed)) Value = parsed;
            else SyncText();
        }

        private void Editor_TextChanged(object sender, EventArgs e)
        {
            if (updatingText) return;
            string t = editor.Text.Trim();
            if (t.Length == 0 || t == "-") return;
            int parsed;
            if (int.TryParse(t, out parsed))
            {
                int clamped = Geometry.Clamp(parsed, minimum, maximum);
                if (clamped != value)
                {
                    value = clamped;
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        private void Editor_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up)
            {
                Value = value + increment;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                Value = value - increment;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                CommitText();
                e.SuppressKeyPress = true;
            }
        }

        private int StepWidth()
        {
            return 22;
        }

        private void LayoutEditor()
        {
            if (editor == null) return;
            int sw = StepWidth();
            int innerW = Math.Max(16, Width - sw * 2 - 4);
            int editorH = editor.PreferredHeight;
            editor.Location = new Point(sw + 2, Math.Max(2, (Height - editorH) / 2));
            editor.Size = new Size(innerW, editorH);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutEditor();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;
            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color border = editor.Focused ? Theme.BorderStrong : (hovered ? Color.FromArgb(52, 52, 60) : Theme.Border);

            using (GraphicsPath path = Ui.RoundedRect(box, 6f * scale))
            using (SolidBrush fill = new SolidBrush(Theme.Input))
            using (Pen borderPen = new Pen(border, Math.Max(1f, scale)))
            {
                g.FillPath(fill, path);
                g.DrawPath(borderPen, path);
            }

            int sw = StepWidth();
            if (hoverBtn == 0)
            {
                using (SolidBrush hb = new SolidBrush(Theme.SurfaceHover))
                    g.FillRectangle(hb, 2, 2, sw - 2, Height - 4);
            }
            else if (hoverBtn == 1)
            {
                using (SolidBrush hb = new SolidBrush(Theme.SurfaceHover))
                    g.FillRectangle(hb, Width - sw, 2, sw - 2, Height - 4);
            }

            using (Pen sep = new Pen(Theme.Border, 1f))
            {
                g.DrawLine(sep, sw, 6, sw, Height - 6);
                g.DrawLine(sep, Width - sw, 6, Width - sw, Height - 6);
            }

            float cy = Height / 2f;
            float arm = 3.5f;
            using (Pen minusPen = new Pen(hoverBtn == 0 ? Theme.Text : Theme.Muted, 1.3f))
            {
                float lx = sw / 2f;
                g.DrawLine(minusPen, lx - arm, cy, lx + arm, cy);
            }
            using (Pen plusPen = new Pen(hoverBtn == 1 ? Theme.Text : Theme.Muted, 1.3f))
            {
                float rx = Width - sw / 2f;
                g.DrawLine(plusPen, rx - arm, cy, rx + arm, cy);
                g.DrawLine(plusPen, rx, cy - arm, rx, cy + arm);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int sw = StepWidth();
            int next = -1;
            if (e.X < sw) next = 0;
            else if (e.X > Width - sw) next = 1;
            if (next != hoverBtn)
            {
                hoverBtn = next;
                Cursor = next >= 0 ? Cursors.Hand : Cursors.IBeam;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int sw = StepWidth();
                if (e.X < sw) Value = value - increment;
                else if (e.X > Width - sw) Value = value + increment;
                else editor.Focus();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (e.Delta > 0) Value = value + increment;
            else if (e.Delta < 0) Value = value - increment;
            base.OnMouseWheel(e);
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
            hoverBtn = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }
    }

    /// <summary>
    /// Precision monochrome horizontal slider replacing the default blue Windows TrackBar.
    /// </summary>
    internal sealed class DarkSlider : Control
    {
        private int minimum = 10;
        private int maximum = 100;
        private int value = 100;
        private bool dragging;
        private bool hovered;

        public event EventHandler ValueChanged;

        public DarkSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            BackColor = Theme.Background;
            Size = new Size(160, 28);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; Invalidate(); }
        }

        public int Value
        {
            get { return value; }
            set
            {
                int clamped = Geometry.Clamp(value, minimum, maximum);
                if (clamped == this.value) return;
                this.value = clamped;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;
            float thumbR = (hovered || dragging ? 6.5f : 5.5f) * scale;
            float left = 7f * scale;
            float right = Width - 7f * scale;
            float trackW = Math.Max(1f, right - left);
            float cy = Height / 2f;
            float trackH = 2.5f * scale;

            float t = maximum > minimum ? (float)(value - minimum) / (maximum - minimum) : 0f;
            float tx = left + trackW * t;

            using (GraphicsPath railPath = Ui.RoundedRect(new RectangleF(left, cy - trackH / 2f, trackW, trackH), trackH / 2f))
            using (SolidBrush railBrush = new SolidBrush(Theme.BorderStrong))
            {
                g.FillPath(railBrush, railPath);
            }

            float activeW = Math.Max(0f, tx - left);
            if (activeW > 0.5f)
            {
                using (GraphicsPath activePath = Ui.RoundedRect(new RectangleF(left, cy - trackH / 2f, activeW, trackH), trackH / 2f))
                using (SolidBrush activeBrush = new SolidBrush(Theme.Accent))
                {
                    g.FillPath(activeBrush, activePath);
                }
            }

            RectangleF thumb = new RectangleF(tx - thumbR, cy - thumbR, thumbR * 2f, thumbR * 2f);
            using (SolidBrush thumbFill = new SolidBrush(Theme.Accent))
            using (Pen thumbRim = new Pen(Theme.Background, 1.5f * scale))
            {
                g.FillEllipse(thumbFill, thumb);
                g.DrawEllipse(thumbRim, thumb);
            }
        }

        private void SetFromX(int x)
        {
            float left = 7f;
            float right = Width - 7f;
            if (right <= left) return;
            float ratio = (x - left) / (right - left);
            if (ratio < 0f) ratio = 0f;
            if (ratio > 1f) ratio = 1f;
            Value = minimum + (int)Math.Round(ratio * (maximum - minimum), MidpointRounding.AwayFromZero);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                dragging = true;
                Capture = true;
                SetFromX(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) SetFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging)
            {
                dragging = false;
                Capture = false;
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value = value - 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value = value + 1; e.Handled = true; }
            else if (e.KeyCode == Keys.PageDown) { Value = value - 10; e.Handled = true; }
            else if (e.KeyCode == Keys.PageUp) { Value = value + 10; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
    }

    internal enum DarkButtonVariant
    {
        Primary,
        Secondary,
        Subtle
    }

    /// <summary>Owner-drawn rounded button eliminating sharp WinForms FlatStyle corners.</summary>
    internal sealed class DarkButton : Button
    {
        private DarkButtonVariant variant = DarkButtonVariant.Secondary;
        private bool hovered;
        private bool pressed;

        public DarkButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.ButtonSmall;
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
        }

        public DarkButtonVariant Variant
        {
            get { return variant; }
            set { variant = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color parentBg = Parent != null ? Parent.BackColor : Theme.Background;
            using (SolidBrush bg = new SolidBrush(parentBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;

            Color fill;
            Color border;
            Color textColor;
            Color shortcutColor;

            if (!Enabled)
            {
                fill = Theme.SurfaceAlt;
                border = Theme.Border;
                textColor = Theme.Faint;
                shortcutColor = Theme.Faint;
            }
            else if (variant == DarkButtonVariant.Primary)
            {
                fill = pressed ? Theme.AccentDown : (hovered ? Theme.AccentHover : Theme.Accent);
                border = Focused ? Color.FromArgb(160, 160, 170) : fill;
                textColor = Theme.AccentText;
                shortcutColor = Color.FromArgb(63, 63, 70);
            }
            else if (variant == DarkButtonVariant.Subtle)
            {
                fill = pressed ? Theme.Input : (hovered ? Theme.SurfaceAlt : Theme.Surface);
                border = Focused ? Theme.BorderStrong : (hovered ? Theme.BorderStrong : Theme.Border);
                textColor = hovered ? Theme.Text : Theme.Muted;
                shortcutColor = Theme.Faint;
            }
            else
            {
                fill = pressed ? Theme.Surface : (hovered ? Theme.SurfaceHover : Theme.SurfaceAlt);
                border = Focused ? Theme.Muted : (hovered ? Color.FromArgb(82, 82, 91) : Theme.BorderStrong);
                textColor = Theme.Text;
                shortcutColor = Theme.Muted;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Ui.RoundedRect(rect, 6f * scale))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, Math.Max(1f, scale)))
            {
                g.FillPath(fillBrush, path);
                if (variant != DarkButtonVariant.Primary || !Enabled || Focused)
                {
                    g.DrawPath(borderPen, path);
                }
            }

            string text = Text ?? "";
            int sep = text.IndexOf("  ·  ", StringComparison.Ordinal);
            if (sep > 0 && variant == DarkButtonVariant.Primary && Enabled)
            {
                string leftPart = text.Substring(0, sep);
                string midPart = "  ·  ";
                string rightPart = text.Substring(sep + midPart.Length);
                TextFormatFlags mFlags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                Size sLeft = TextRenderer.MeasureText(g, leftPart, Font, new Size(int.MaxValue, int.MaxValue), mFlags);
                Size sMid = TextRenderer.MeasureText(g, midPart, Font, new Size(int.MaxValue, int.MaxValue), mFlags);
                Size sRight = TextRenderer.MeasureText(g, rightPart, Theme.MonoSmall, new Size(int.MaxValue, int.MaxValue), mFlags);
                int totalW = sLeft.Width + sMid.Width + sRight.Width;
                int startX = Math.Max(8, (Width - totalW) / 2);

                Rectangle rLeft = new Rectangle(startX, 0, sLeft.Width + 2, Height);
                Rectangle rMid = new Rectangle(startX + sLeft.Width, 0, sMid.Width + 2, Height);
                Rectangle rRight = new Rectangle(startX + sLeft.Width + sMid.Width, 0, sRight.Width + 4, Height);
                TextFormatFlags dFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                TextRenderer.DrawText(g, leftPart, Font, rLeft, textColor, dFlags);
                TextRenderer.DrawText(g, midPart, Font, rMid, Color.FromArgb(113, 113, 122), dFlags);
                TextRenderer.DrawText(g, rightPart, Theme.MonoSmall, rRight, shortcutColor, dFlags);
            }
            else
            {
                TextRenderer.DrawText(g, text, Font, ClientRectangle, textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    }
}
