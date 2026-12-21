using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace FreeCrosshair
{
    /// <summary>Custom drawn preview and live status card.</summary>
    internal sealed class PreviewPanel : Control
    {
        // Even counts keep the centre of the checkerboard exactly on a grid line, so
        // the dashed crosshair guides and the checker cells share the same geometry.
        private const int CheckerColumns = 24;
        private const int CheckerRows = 22;
        private const float CheckerCellSize = 10f;

        private Bitmap source;
        private AppSettings settings;
        private Size outputSize;
        private bool hasImage;

        public PreviewPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            TabStop = false;
        }

        public void SetState(Bitmap image, AppSettings currentSettings, Size output, bool isSet)
        {
            source = image;
            settings = currentSettings;
            outputSize = output;
            hasImage = isSet && image != null;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;
            int pad = Px(16, scale);

            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath cardPath = Ui.RoundedRect(card, 16f * scale))
            using (SolidBrush cardBrush = new SolidBrush(Theme.Surface))
            using (Pen cardPen = new Pen(Theme.Border, 1f))
            {
                g.FillPath(cardBrush, cardPath);
                g.DrawPath(cardPen, cardPath);
            }

            bool visible = settings != null && settings.Visible;
            Color statusColor = hasImage ? (visible ? Theme.Accent : Theme.Muted) : Theme.Faint;

            using (SolidBrush dot = new SolidBrush(statusColor))
            {
                g.FillEllipse(dot, pad, Px(20, scale), Px(7, scale), Px(7, scale));
            }
            using (SolidBrush textBrush = new SolidBrush(Theme.Text))
            {
                g.DrawString("实时预览", Theme.BodyBold, textBrush, pad + Px(14, scale), Px(14, scale));
            }
            string statusText = !hasImage ? "等待图片" : (visible ? "显示中" : "已隐藏");
            using (SolidBrush statusBrush = new SolidBrush(statusColor))
            using (StringFormat right = new StringFormat())
            {
                right.Alignment = StringAlignment.Far;
                g.DrawString(statusText, Theme.Small, statusBrush, Width - pad, Px(16, scale), right);
            }

            int cell = Math.Max(8, (int)Math.Round(CheckerCellSize * scale, MidpointRounding.AwayFromZero));
            float areaWidth = cell * CheckerColumns;
            float areaHeight = cell * CheckerRows;
            float areaX = (Width - areaWidth) / 2f;
            float areaY = Px(48, scale) + (Px(236, scale) - areaHeight) / 2f;
            RectangleF area = new RectangleF(areaX, areaY, areaWidth, areaHeight);
            DrawPreviewArea(g, area, scale, visible);

            int y = Px(296, scale);
            using (SolidBrush captionBrush = new SolidBrush(Theme.Muted))
            using (SolidBrush whiteBrush = new SolidBrush(Theme.Text))
            {
                g.DrawString("输出尺寸", Theme.Small, captionBrush, pad, y);
                if (hasImage)
                {
                    g.DrawString(string.Format("{0} × {1} px", outputSize.Width, outputSize.Height), Theme.Stat, whiteBrush, pad, y + Px(14, scale));
                    using (StringFormat right = new StringFormat())
                    {
                        right.Alignment = StringAlignment.Far;
                        g.DrawString(string.Format("原图 {0} × {1}", source.Width, source.Height), Theme.Small, captionBrush, Width - pad, y + Px(22, scale), right);
                    }
                }
                else
                {
                    g.DrawString("— × — px", Theme.Stat, captionBrush, pad, y + Px(14, scale));
                }
            }

            RectangleF badge = new RectangleF(pad, Px(352, scale), Width - pad * 2, Px(30, scale));
            using (GraphicsPath badgePath = Ui.RoundedRect(badge, 8f * scale))
            using (SolidBrush badgeFill = new SolidBrush(hasImage ? Theme.AccentDim : Theme.SurfaceAlt))
            using (SolidBrush badgeText = new SolidBrush(hasImage ? Theme.Accent : Theme.Faint))
            {
                g.FillPath(badgeFill, badgePath);
                string modeText = hasImage && settings != null ? ModeBadge(settings) : "请选择准星图片";
                using (StringFormat center = new StringFormat())
                {
                    center.Alignment = StringAlignment.Center;
                    center.LineAlignment = StringAlignment.Center;
                    center.Trimming = StringTrimming.EllipsisCharacter;
                    center.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(modeText, Theme.SmallBold, badgeText, badge, center);
                }
            }

            using (SolidBrush mutedBrush = new SolidBrush(Theme.Muted))
            using (SolidBrush valueBrush = new SolidBrush(Theme.Text))
            {
                int infoY = Px(394, scale);
                int row = Px(27, scale);
                DrawInfoRow(g, pad, infoY, Width - pad * 2, "位置", BuildPositionLine(), mutedBrush, valueBrush, scale);
                DrawInfoRow(g, pad, infoY + row, Width - pad * 2, "状态", BuildFlagsLine(visible), mutedBrush, valueBrush, scale);
                using (SolidBrush hintBrush = new SolidBrush(Theme.Faint))
                using (StringFormat wrap = new StringFormat())
                {
                    wrap.Trimming = StringTrimming.EllipsisCharacter;
                    RectangleF hintRect = new RectangleF(pad, Height - Px(46, scale), Width - pad * 2, Px(34, scale));
                    g.DrawString("预览会适应面板；实际按设置像素尺寸绘制。", Theme.Small, hintBrush, hintRect, wrap);
                }
            }
        }

        private void DrawPreviewArea(Graphics g, RectangleF area, float scale, bool visible)
        {
            int pad = (int)Math.Round(16 * scale);
            using (GraphicsPath clipPath = Ui.RoundedRect(area, 10f * scale))
            {
                GraphicsState oldState = g.Save();
                g.SetClip(clipPath, CombineMode.Replace);
                using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(10, 14, 20)))
                {
                    g.FillRectangle(backgroundBrush, area);
                }

                int cell = Math.Max(8, (int)Math.Round(CheckerCellSize * scale, MidpointRounding.AwayFromZero));
                using (SolidBrush a = new SolidBrush(Color.FromArgb(16, 22, 30)))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(22, 29, 39)))
                {
                    for (int r = 0; r < CheckerRows; r++)
                    {
                        for (int c = 0; c < CheckerColumns; c++)
                        {
                            RectangleF sq = new RectangleF(area.X + c * cell, area.Y + r * cell, cell, cell);
                            g.FillRectangle(((r + c) % 2 == 0) ? a : b, sq);
                        }
                    }
                }

                float cx = area.X + area.Width / 2f;
                float cy = area.Y + area.Height / 2f;
                using (Pen guide = new Pen(Color.FromArgb(42, 255, 255, 255), Math.Max(1f, scale)))
                {
                    guide.DashStyle = DashStyle.Dash;
                    guide.DashPattern = new float[] { 4f, 5f };
                    g.DrawLine(guide, area.X + pad, cy, area.Right - pad, cy);
                    g.DrawLine(guide, cx, area.Y + pad, cx, area.Bottom - pad);
                }

                if (hasImage && source != null && settings != null)
                {
                    float availableW = area.Width - pad * 2f;
                    float availableH = area.Height - pad * 2f;
                    float fit = Math.Min(availableW / source.Width, availableH / source.Height);
                    if (fit > 8f) fit = 8f;
                    float dw = source.Width * fit;
                    float dh = source.Height * fit;
                    RectangleF dest = new RectangleF(cx - dw / 2f, cy - dh / 2f, dw, dh);

                    GraphicsState imageState = g.Save();
                    g.TranslateTransform(cx, cy);
                    if (settings.FlipX) g.ScaleTransform(-1f, 1f);
                    if (settings.FlipY) g.ScaleTransform(1f, -1f);
                    g.InterpolationMode = fit >= 2f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;

                    float alpha = Geometry.Clamp(settings.Opacity, 1, 100) / 100f;
                    if (!visible) alpha *= 0.35f;
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = alpha;
                    cm.Matrix44 = 1f;
                    using (ImageAttributes attr = new ImageAttributes())
                    {
                        attr.SetColorMatrix(cm);
                        Rectangle previewDest = new Rectangle(
                            (int)Math.Round(-dw / 2f),
                            (int)Math.Round(-dh / 2f),
                            Math.Max(1, (int)Math.Round(dw)),
                            Math.Max(1, (int)Math.Round(dh)));
                        g.DrawImage(source, previewDest, 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attr);
                    }
                    g.Restore(imageState);

                    if (!visible)
                    {
                        using (SolidBrush hiddenText = new SolidBrush(Theme.Text))
                        using (StringFormat center = new StringFormat())
                        {
                            center.Alignment = StringAlignment.Center;
                            center.LineAlignment = StringAlignment.Center;
                            string label = "准星已隐藏";
                            SizeF textSize = g.MeasureString(label, Theme.SmallBold);
                            RectangleF chip = new RectangleF(cx - textSize.Width / 2f - 10f * scale, cy - textSize.Height / 2f - 4f * scale, textSize.Width + 20f * scale, textSize.Height + 8f * scale);
                            using (GraphicsPath chipPath = Ui.RoundedRect(chip, 7f * scale))
                            using (SolidBrush chipFill = new SolidBrush(Color.FromArgb(220, 16, 22, 30)))
                            {
                                g.FillPath(chipFill, chipPath);
                            }
                            g.DrawString(label, Theme.SmallBold, hiddenText, chip, center);
                        }
                    }
                }
                else
                {
                    float mark = 62f * scale;
                    RectangleF ring = new RectangleF(cx - mark / 2f, cy - mark / 2f - 13f * scale, mark, mark);
                    AppIconFactory.DrawMark(g, ring, Color.FromArgb(85, Theme.Accent), Color.FromArgb(85, Theme.Accent));
                    using (SolidBrush title = new SolidBrush(Theme.Text))
                    using (SolidBrush sub = new SolidBrush(Theme.Muted))
                    using (StringFormat center = new StringFormat())
                    {
                        center.Alignment = StringAlignment.Center;
                        g.DrawString("选择一张准星图片", Theme.BodyBold, title, cx, cy + 24f * scale, center);
                        g.DrawString("支持透明 PNG、JPG、BMP、GIF", Theme.Small, sub, cx, cy + 48f * scale, center);
                    }
                }
                g.Restore(oldState);
                using (Pen border = new Pen(Color.FromArgb(85, Theme.Border), Math.Max(1f, scale)))
                {
                    g.DrawPath(border, clipPath);
                }
            }
        }

        private void DrawInfoRow(Graphics g, int x, int y, int width, string caption, string value, Brush captionBrush, Brush valueBrush, float scale)
        {
            g.DrawString(caption, Theme.Small, captionBrush, x, y);
            using (StringFormat right = new StringFormat())
            {
                right.Alignment = StringAlignment.Far;
                right.Trimming = StringTrimming.EllipsisCharacter;
                right.FormatFlags = StringFormatFlags.NoWrap;
                RectangleF rect = new RectangleF(x + 58f * scale, y, width - 58f * scale, 22f * scale);
                g.DrawString(value, Theme.Small, valueBrush, rect, right);
            }
        }

        private string ModeBadge(AppSettings s)
        {
            switch (s.Mode)
            {
                case SizeMode.Custom:
                    return string.Format("自定义尺寸 · {0} × {1} px{2}", s.CustomWidth, s.CustomHeight, s.KeepAspect ? " · 锁定比例" : "");
                case SizeMode.Legacy100:
                    return "原版 100 × 100 · 强制缩放";
                default:
                    return "原始尺寸 · 不缩放（1:1）";
            }
        }

        private static int Px(int value, float scale)
        {
            return (int)Math.Round(value * scale);
        }

        private string BuildPositionLine()
        {
            if (settings == null) return "—";
            Screen screen = ScreenChoice.Find(settings.MonitorDevice);
            string name = screen.DeviceName ?? "";
            if (name.StartsWith("\\\\.\\", StringComparison.Ordinal)) name = name.Substring(4);
            string nameOrPrimary = string.IsNullOrEmpty(settings.MonitorDevice) ? "主屏" : name;
            return string.Format("{0} · 中心 {1}, {2} px", nameOrPrimary, Ui.Signed(settings.OffsetX), Ui.Signed(settings.OffsetY));
        }

        private string BuildFlagsLine(bool visible)
        {
            if (settings == null) return "—";
            return string.Format("{0} · 穿透 {1} · {2}% 不透明",
                visible ? "显示中" : "已隐藏",
                settings.ClickThrough ? "开" : "关",
                settings.Opacity);
        }
    }
}
