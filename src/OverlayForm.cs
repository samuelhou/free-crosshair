using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FreeCrosshair
{
    /// <summary>
    /// A layered, click-through, focus-stealing-free top-level window. The window is only
    /// as large as the rendered image, so it can sit transparently over any borderless game.
    /// </summary>
    internal sealed class OverlayForm : Form
    {
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;

        public event Action<int, int> OffsetDragged;
        public event EventHandler DragEnded;

        public bool ClickThrough { get; private set; }

        private Point dragStartCursor;
        private Point dragStartOffset;
        private Point currentOffset;
        private bool dragging;

        public OverlayForm()
        {
            ClickThrough = true;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ControlBox = false;
            MinimizeBox = false;
            MaximizeBox = false;
            Text = "FreeCrosshairOverlay";
            ClientSize = new Size(1, 1);
            Location = new Point(-32000, -32000);
            Cursor = Cursors.Default;
            BackColor = Color.Black;
            DoubleBuffered = false;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                    | NativeMethods.WS_EX_TOOLWINDOW
                    | NativeMethods.WS_EX_NOACTIVATE
                    | NativeMethods.WS_EX_TOPMOST;
                if (ClickThrough) cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public void Display(Bitmap bitmap, Point location, Size size, Point offset, int opacityPercent, bool clickThrough)
        {
            if (bitmap == null) throw new ArgumentNullException("bitmap");
            if (bitmap.Width != size.Width || bitmap.Height != size.Height)
                throw new ArgumentException("The bitmap must match the requested overlay size.");

            ApplyClickThrough(clickThrough, false);
            currentOffset = offset;

            Rectangle target = new Rectangle(location, size);
            if (Bounds != target) Bounds = target;

            IntPtr hwnd = Handle;
            if (!Visible) Show();

            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                memDc = NativeMethods.CreateCompatibleDC(screenDc);
                hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.POINT dst = new NativeMethods.POINT(location.X, location.Y);
                NativeMethods.SIZE sz = new NativeMethods.SIZE(size.Width, size.Height);
                NativeMethods.POINT src = new NativeMethods.POINT(0, 0);
                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = (byte)Math.Round(Geometry.Clamp(opacityPercent, 1, 100) * 255.0 / 100.0);
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                bool ok = NativeMethods.UpdateLayeredWindow(hwnd, screenDc, ref dst, ref sz, memDc, ref src, 0, ref blend, NativeMethods.ULW_ALPHA);
                if (!ok)
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "UpdateLayeredWindow 失败。");

                // Keep the overlay at the top of the non-client z-order without taking focus.
                NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero) NativeMethods.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(hBitmap);
                if (memDc != IntPtr.Zero) NativeMethods.DeleteDC(memDc);
                if (screenDc != IntPtr.Zero) NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        public void ApplyClickThrough(bool enabled, bool force)
        {
            if (!force && enabled == ClickThrough) return;
            ClickThrough = enabled;
            if (!enabled)
            {
                dragging = false;
                Capture = false;
            }
            Cursor = enabled ? Cursors.Default : Cursors.SizeAll;

            if (IsHandleCreated)
            {
                int style = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
                if (enabled) style |= NativeMethods.WS_EX_TRANSPARENT;
                else style &= ~NativeMethods.WS_EX_TRANSPARENT;
                NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style));
                NativeMethods.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
                    | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE)
            {
                m.Result = new IntPtr(MA_NOACTIVATE);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !ClickThrough)
            {
                dragging = true;
                dragStartCursor = Cursor.Position;
                dragStartOffset = currentOffset;
                Capture = true;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                Point now = Cursor.Position;
                int nx = Geometry.Clamp(dragStartOffset.X + (now.X - dragStartCursor.X), -Geometry.MaxOffset, Geometry.MaxOffset);
                int ny = Geometry.Clamp(dragStartOffset.Y + (now.Y - dragStartCursor.Y), -Geometry.MaxOffset, Geometry.MaxOffset);
                if (nx != currentOffset.X || ny != currentOffset.Y)
                {
                    currentOffset = new Point(nx, ny);
                    if (OffsetDragged != null) OffsetDragged(nx, ny);
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging && e.Button == MouseButtons.Left)
            {
                dragging = false;
                Capture = false;
                if (DragEnded != null) DragEnded(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (dragging && !Capture)
            {
                dragging = false;
                if (DragEnded != null) DragEnded(this, EventArgs.Empty);
            }
            base.OnMouseCaptureChanged(e);
        }
    }
}
