using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FreeCrosshair
{
    /// <summary>Minimal architectural preview stage and specification readout.</summary>
    internal sealed class PreviewPanel : Control
    {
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
            int pad = Px(18, scale);

            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath cardPath = Ui.RoundedRect(card, 12f * scale))
            using (SolidBrush cardBrush = new SolidBrush(Theme.Surface))
            using (Pen cardPen = new Pen(Theme.Border, 1f))
            {
                g.FillPath(cardBrush, cardPath);
                g.DrawPath(cardPen, cardPath);
            }

            bool visible = settings != null && settings.Visible;
            Color dotColor = hasImage ? (visible ? Theme.LiveDot : Theme.Faint) : Theme.Faint;

            using (SolidBrush textBrush = new SolidBrush(Theme.Muted))
            {
                g.DrawString("预览", Theme.SmallBold, textBrush, pad, Px(16, scale));
            }
            string statusText = !hasImage ? "未载入" : (visible ? "运行中" : "已隐藏");
            using (SolidBrush dot = new SolidBrush(dotColor))
            {
                float dotSize = 6f * scale;
                SizeF stSize = g.MeasureString(statusText, Theme.Small);
                float statusRight = Width - pad;
                float dotX = statusRight - stSize.Width - dotSize - 5f * scale;
                g.FillEllipse(dot, dotX, Px(20, scale), dotSize, dotSize);
            }
            using (SolidBrush statusBrush = new SolidBrush(hasImage && visible ? Theme.Text : Theme.Muted))
            using (StringFormat right = new StringFormat())
            {
                right.Alignment = StringAlignment.Far;
                g.DrawString(statusText, Theme.Small, statusBrush, Width - pad, Px(16, scale), right);
            }

            int cell = Math.Max(8, (int)Math.Round(CheckerCellSize * scale, MidpointRounding.AwayFromZero));
            float areaWidth = cell * CheckerColumns;
            float areaHeight = cell * CheckerRows;
            float areaX = (Width - areaWidth) / 2f;
            float areaY = Px(46, scale) + (Px(236, scale) - areaHeight) / 2f;
            RectangleF area = new RectangleF(areaX, areaY, areaWidth, areaHeight);
            DrawPreviewArea(g, area, scale, visible);

            int y = Px(294, scale);
            string parityNotice = hasImage ? BuildParityNotice() : null;
            using (SolidBrush captionBrush = new SolidBrush(Theme.Faint))
            {
                TextRenderer.DrawText(g, "输出尺寸", Theme.Small, new Point(pad, y), Theme.Faint, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                if (hasImage)
                {
                    string statText = string.Format("{0} × {1}", outputSize.Width, outputSize.Height);
                    Size statSize = TextRenderer.MeasureText(g, statText, Theme.Stat, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    int statY = y + Px(18, scale);
                    TextRenderer.DrawText(g, statText, Theme.Stat, new Point(pad, statY), Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    TextRenderer.DrawText(g, "px", Theme.Small, new Point(pad + statSize.Width + Px(5, scale), statY + Px(11, scale)), Theme.Faint, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    if (!string.IsNullOrEmpty(parityNotice))
                    {
                        TextRenderer.DrawText(g, parityNotice, Theme.Small, new Point(pad, statY + Px(34, scale)), Theme.Warning, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    }
                }
                else
                {
                    TextRenderer.DrawText(g, "— × —", Theme.Stat, new Point(pad, y + Px(18, scale)), Theme.Faint, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                }
            }

            int divY = Px(366, scale);
            using (Pen hairline = new Pen(Theme.Border, 1f))
            {
                g.DrawLine(hairline, pad, divY, Width - pad, divY);
            }

            using (SolidBrush mutedBrush = new SolidBrush(Theme.Faint))
            using (SolidBrush valueBrush = new SolidBrush(Theme.Text))
            {
                int infoY = Px(380, scale);
                int row = Px(25, scale);
                DrawInfoRow(g, pad, infoY, Width - pad * 2, "模式", hasImage && settings != null ? ModeLabel(settings) : "—", mutedBrush, valueBrush, scale);
                DrawInfoRow(g, pad, infoY + row, Width - pad * 2, "原图", hasImage ? string.Format("{0} × {1} px", source.Width, source.Height) : "—", mutedBrush, valueBrush, scale);
                DrawInfoRow(g, pad, infoY + row * 2, Width - pad * 2, "位置", BuildPositionLine(), mutedBrush, valueBrush, scale);
                DrawInfoRow(g, pad, infoY + row * 3, Width - pad * 2, "状态", BuildFlagsLine(), mutedBrush, valueBrush, scale);
            }
        }

        private void DrawPreviewArea(Graphics g, RectangleF area, float scale, bool visible)
        {
            int pad = (int)Math.Round(18 * scale);
            using (GraphicsPath clipPath = Ui.RoundedRect(area, 8f * scale))
            {
                GraphicsState oldState = g.Save();
                g.SetClip(clipPath, CombineMode.Replace);
                using (SolidBrush backgroundBrush = new SolidBrush(Color.FromArgb(12, 12, 14)))
                {
                    g.FillRectangle(backgroundBrush, area);
                }

                int cell = Math.Max(8, (int)Math.Round(CheckerCellSize * scale, MidpointRounding.AwayFromZero));
                using (SolidBrush a = new SolidBrush(Color.FromArgb(14, 14, 17)))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(19, 19, 23)))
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
                using (Pen guide = new Pen(Color.FromArgb(26, 255, 255, 255), Math.Max(1f, scale)))
                {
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

                    GraphicsState imageState = g.Save();
                    g.TranslateTransform(cx, cy);
                    if (settings.FlipX) g.ScaleTransform(-1f, 1f);
                    if (settings.FlipY) g.ScaleTransform(1f, -1f);
                    g.InterpolationMode = fit >= 2f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;

                    float alpha = Geometry.Clamp(settings.Opacity, 1, 100) / 100f;
                    if (!visible) alpha *= 0.25f;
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
                            string label = "已隐藏";
                            SizeF textSize = g.MeasureString(label, Theme.SmallBold);
                            RectangleF chip = new RectangleF(cx - textSize.Width / 2f - 10f * scale, cy - textSize.Height / 2f - 4f * scale, textSize.Width + 20f * scale, textSize.Height + 8f * scale);
                            using (GraphicsPath chipPath = Ui.RoundedRect(chip, 5f * scale))
                            using (SolidBrush chipFill = new SolidBrush(Color.FromArgb(228, 18, 18, 21)))
                            using (Pen chipBorder = new Pen(Theme.BorderStrong, 1f))
                            {
                                g.FillPath(chipFill, chipPath);
                                g.DrawPath(chipBorder, chipPath);
                            }
                            g.DrawString(label, Theme.SmallBold, hiddenText, chip, center);
                        }
                    }
                }
                else
                {
                    float mark = 44f * scale;
                    RectangleF ring = new RectangleF(cx - mark / 2f, cy - mark / 2f - 12f * scale, mark, mark);
                    AppIconFactory.DrawMark(g, ring, Color.FromArgb(90, 244, 244, 245), Color.FromArgb(90, 244, 244, 245));
                    using (SolidBrush title = new SolidBrush(Theme.Muted))
                    using (StringFormat center = new StringFormat())
                    {
                        center.Alignment = StringAlignment.Center;
                        g.DrawString("拖入或选择准星图片", Theme.Small, title, cx, cy + 20f * scale, center);
                    }
                }
                g.Restore(oldState);
                using (Pen border = new Pen(Theme.Border, Math.Max(1f, scale)))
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
                RectangleF rect = new RectangleF(x + 48f * scale, y, width - 48f * scale, 22f * scale);
                g.DrawString(value, Theme.MonoSmall, valueBrush, rect, right);
            }
        }

        private string ModeLabel(AppSettings s)
        {
            switch (s.Mode)
            {
                case SizeMode.Custom:
                    return s.KeepAspect ? "自定义 · 等比" : "自定义 · 自由";
                case SizeMode.Legacy100:
                    return "原版 100×100";
                default:
                    return "原始 1:1";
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
            return string.Format("{0} ({1}, {2})", nameOrPrimary, Ui.Signed(settings.OffsetX), Ui.Signed(settings.OffsetY));
        }

        private string BuildParityNotice()
        {
            if (settings == null || outputSize.Width <= 0 || outputSize.Height <= 0) return null;
            Screen screen = ScreenChoice.Find(settings.MonitorDevice);
            bool mismatchW = ((screen.Bounds.Width - outputSize.Width) % 2) != 0;
            bool mismatchH = ((screen.Bounds.Height - outputSize.Height) % 2) != 0;
            if (!mismatchW && !mismatchH) return null;
            bool evenScreen = (screen.Bounds.Width % 2) == 0 && (screen.Bounds.Height % 2) == 0;
            if (mismatchW && mismatchH)
                return evenScreen ? "奇数宽高 · 会偏移 0.5 px" : "宽高奇偶不匹配 · 会偏移 0.5 px";
            if (mismatchW)
                return evenScreen ? "奇数宽 · 水平偏移 0.5 px" : "宽度奇偶不匹配 · 水平偏移 0.5 px";
            return evenScreen ? "奇数高 · 垂直偏移 0.5 px" : "高度奇偶不匹配 · 垂直偏移 0.5 px";
        }

        private string BuildFlagsLine()
        {
            if (settings == null) return "—";
            return string.Format("穿透{0} · {1}%",
                settings.ClickThrough ? "开" : "关",
                settings.Opacity);
        }
    }
}
