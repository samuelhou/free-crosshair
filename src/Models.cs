using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace FreeCrosshair
{
    internal enum SizeMode
    {
        Native = 0,
        // Value 1 was "Percent" before 1.3.0. SettingsStore.Load migrates that
        // legacy mode to Custom + KeepAspect before the value is used anywhere.
        Custom = 2,
        Legacy100 = 3
    }

    internal sealed class AppSettings
    {
        public string ImagePath = "";
        public SizeMode Mode = SizeMode.Native;
        public int CustomWidth = 100;
        public int CustomHeight = 100;
        public bool KeepAspect = true;
        /// <summary>Transient migration hint read from an old &lt;Mode&gt;Percent&lt;/Mode&gt; file; never saved.</summary>
        public int LegacyPercent = 0;
        public int OffsetX = 0;
        public int OffsetY = 0;
        public string MonitorDevice = "";
        public int Opacity = 100;
        public bool ClickThrough = true;
        public bool Visible = true;
        public bool FlipX = false;
        public bool FlipY = false;
        public bool NearestNeighbor = false;
        public bool TrayTipShown = false;
    }

    internal static class Geometry
    {
        public const int MaxDimension = 8192;
        public const int MinPercent = 10;
        public const int MaxPercent = 800;
        public const int MaxOffset = 5000;

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static Size ComputeOutputSize(Size source, AppSettings s)
        {
            double width;
            double height;
            switch (s.Mode)
            {
                case SizeMode.Custom:
                    width = s.CustomWidth;
                    height = s.CustomHeight;
                    break;
                case SizeMode.Legacy100:
                    width = 100;
                    height = 100;
                    break;
                default:
                    width = source.Width;
                    height = source.Height;
                    break;
            }

            int w = (int)Math.Round(width, MidpointRounding.AwayFromZero);
            int h = (int)Math.Round(height, MidpointRounding.AwayFromZero);
            return new Size(Clamp(w, 1, MaxDimension), Clamp(h, 1, MaxDimension));
        }

        public static void SyncCustomAspect(AppSettings s, Size original, bool widthChanged)
        {
            if (!s.KeepAspect || original.Width <= 0 || original.Height <= 0) return;
            if (widthChanged)
            {
                double h = s.CustomWidth * (double)original.Height / original.Width;
                s.CustomHeight = Clamp((int)Math.Round(h, MidpointRounding.AwayFromZero), 1, MaxDimension);
            }
            else
            {
                double w = s.CustomHeight * (double)original.Width / original.Height;
                s.CustomWidth = Clamp((int)Math.Round(w, MidpointRounding.AwayFromZero), 1, MaxDimension);
            }
        }

        /// <summary>
        /// Turns an old "Percent" mode into the merged Custom + KeepAspect settings once
        /// the source size is known. Percent is clamped to the historical 10–800 range.
        /// </summary>
        public static void ApplyLegacyPercent(AppSettings s, Size source)
        {
            if (s == null || s.LegacyPercent <= 0 || source.Width <= 0 || source.Height <= 0) return;
            double scale = Geometry.Clamp(s.LegacyPercent, MinPercent, MaxPercent) / 100.0;
            s.CustomWidth = Clamp((int)Math.Round(source.Width * scale, MidpointRounding.AwayFromZero), 1, MaxDimension);
            s.CustomHeight = Clamp((int)Math.Round(source.Height * scale, MidpointRounding.AwayFromZero), 1, MaxDimension);
            s.Mode = SizeMode.Custom;
            s.KeepAspect = true;
            s.LegacyPercent = 0;
        }

        public static string ModeName(SizeMode mode)
        {
            switch (mode)
            {
                case SizeMode.Custom: return "自定义尺寸";
                case SizeMode.Legacy100: return "原版 100 × 100";
                default: return "原始尺寸（不缩放）";
            }
        }
    }

    internal static class SettingsStore
    {
        public const string Version = "1.3.2";
        private static string resolvedDefaultDataDir;

        public static string GetDataDirectory()
        {
            string custom = Environment.GetEnvironmentVariable("FREECROSSHAIR_DATA_DIR");
            if (!string.IsNullOrEmpty(custom)) return custom;

            if (!string.IsNullOrEmpty(resolvedDefaultDataDir)) return resolvedDefaultDataDir;

            // Prefer a folder beside the executable so the whole app stays portable when
            // unzipped into a writable location. Fall back to per-user storage if the
            // program directory is read-only (for example under Program Files).
            string portableDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            if (CanWriteToDirectory(portableDir))
            {
                resolvedDefaultDataDir = portableDir;
            }
            else
            {
                resolvedDefaultDataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FreeCrosshair");
            }
            return resolvedDefaultDataDir;
        }

        private static bool CanWriteToDirectory(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".write-test-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string FilePath
        {
            get { return Path.Combine(GetDataDirectory(), "settings.xml"); }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                XmlDocument doc = new XmlDocument();
                doc.Load(FilePath);
                XmlElement root = doc.DocumentElement;
                if (root == null) return s;

                s.ImagePath = ReadString(root, "ImagePath", s.ImagePath);
                string modeText = ReadString(root, "Mode", "");
                s.Mode = ReadEnum(root, "Mode", s.Mode);
                s.CustomWidth = ReadInt(root, "CustomWidth", s.CustomWidth);
                s.CustomHeight = ReadInt(root, "CustomHeight", s.CustomHeight);
                s.KeepAspect = ReadBool(root, "KeepAspect", s.KeepAspect);
                int savedPercent = ReadInt(root, "Percent", 100);
                s.OffsetX = ReadInt(root, "OffsetX", s.OffsetX);
                s.OffsetY = ReadInt(root, "OffsetY", s.OffsetY);
                s.MonitorDevice = ReadString(root, "MonitorDevice", s.MonitorDevice);
                s.Opacity = ReadInt(root, "Opacity", s.Opacity);
                s.ClickThrough = ReadBool(root, "ClickThrough", s.ClickThrough);
                s.Visible = ReadBool(root, "Visible", s.Visible);
                s.FlipX = ReadBool(root, "FlipX", s.FlipX);
                s.FlipY = ReadBool(root, "FlipY", s.FlipY);
                s.NearestNeighbor = ReadBool(root, "NearestNeighbor", s.NearestNeighbor);
                s.TrayTipShown = ReadBool(root, "TrayTipShown", s.TrayTipShown);

                // "按比例缩放" was merged into Custom + KeepAspect. The image dimensions
                // are not known here, so SettingsForm applies LegacyPercent after loading
                // the image and then saves the migrated CustomWidth/CustomHeight values.
                if (string.Equals(modeText, "Percent", StringComparison.OrdinalIgnoreCase) || modeText == "1")
                {
                    s.Mode = SizeMode.Custom;
                    s.KeepAspect = true;
                    s.LegacyPercent = Geometry.Clamp(savedPercent, Geometry.MinPercent, Geometry.MaxPercent);
                }
            }
            catch
            {
                // A broken or partial settings file should never prevent startup.
            }
            Normalize(s);
            return s;
        }

        public static void Normalize(AppSettings s)
        {
            if (s == null) return;
            if (!Enum.IsDefined(typeof(SizeMode), s.Mode)) s.Mode = SizeMode.Native;
            s.CustomWidth = Geometry.Clamp(s.CustomWidth, 1, Geometry.MaxDimension);
            s.CustomHeight = Geometry.Clamp(s.CustomHeight, 1, Geometry.MaxDimension);
            if (s.LegacyPercent != 0)
                s.LegacyPercent = Geometry.Clamp(s.LegacyPercent, Geometry.MinPercent, Geometry.MaxPercent);
            s.OffsetX = Geometry.Clamp(s.OffsetX, -Geometry.MaxOffset, Geometry.MaxOffset);
            s.OffsetY = Geometry.Clamp(s.OffsetY, -Geometry.MaxOffset, Geometry.MaxOffset);
            s.Opacity = Geometry.Clamp(s.Opacity, 10, 100);
            if (s.ImagePath == null) s.ImagePath = "";
            if (s.MonitorDevice == null) s.MonitorDevice = "";
        }

        public static bool Save(AppSettings s)
        {
            string dir = GetDataDirectory();
            string path = FilePath;
            string tmp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(dir);
                XmlWriterSettings ws = new XmlWriterSettings();
                ws.Indent = true;
                ws.IndentChars = "  ";
                ws.Encoding = new UTF8Encoding(false);
                using (XmlWriter w = XmlWriter.Create(tmp, ws))
                {
                    w.WriteStartDocument();
                    w.WriteStartElement("FreeCrosshair");
                    w.WriteAttributeString("version", Version);
                    Write(w, "ImagePath", s.ImagePath);
                    Write(w, "Mode", s.Mode.ToString());
                    Write(w, "CustomWidth", s.CustomWidth.ToString(CultureInfo.InvariantCulture));
                    Write(w, "CustomHeight", s.CustomHeight.ToString(CultureInfo.InvariantCulture));
                    Write(w, "KeepAspect", s.KeepAspect ? "true" : "false");
                    Write(w, "OffsetX", s.OffsetX.ToString(CultureInfo.InvariantCulture));
                    Write(w, "OffsetY", s.OffsetY.ToString(CultureInfo.InvariantCulture));
                    Write(w, "MonitorDevice", s.MonitorDevice);
                    Write(w, "Opacity", s.Opacity.ToString(CultureInfo.InvariantCulture));
                    Write(w, "ClickThrough", s.ClickThrough ? "true" : "false");
                    Write(w, "Visible", s.Visible ? "true" : "false");
                    Write(w, "FlipX", s.FlipX ? "true" : "false");
                    Write(w, "FlipY", s.FlipY ? "true" : "false");
                    Write(w, "NearestNeighbor", s.NearestNeighbor ? "true" : "false");
                    Write(w, "TrayTipShown", s.TrayTipShown ? "true" : "false");
                    w.WriteEndElement();
                    w.WriteEndDocument();
                }
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                return false;
            }
        }

        private static void Write(XmlWriter w, string name, string value)
        {
            w.WriteElementString(name, value ?? "");
        }

        private static string ReadString(XmlElement root, string name, string fallback)
        {
            XmlNode n = root.SelectSingleNode(name);
            return n == null ? fallback : n.InnerText;
        }

        private static int ReadInt(XmlElement root, string name, int fallback)
        {
            int value;
            string text = ReadString(root, name, "");
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : fallback;
        }

        private static bool ReadBool(XmlElement root, string name, bool fallback)
        {
            bool value;
            string text = ReadString(root, name, "");
            return bool.TryParse(text, out value) ? value : fallback;
        }

        private static SizeMode ReadEnum(XmlElement root, string name, SizeMode fallback)
        {
            SizeMode value;
            string text = ReadString(root, name, "");
            return Enum.TryParse<SizeMode>(text, true, out value) ? value : fallback;
        }
    }

    internal static class ImageRenderer
    {
        public static Bitmap LoadBitmap(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("图片路径为空。");
            if (!File.Exists(path)) throw new FileNotFoundException("找不到图片文件。", path);

            byte[] bytes = File.ReadAllBytes(path);
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image raw = Image.FromStream(ms, true, true))
            {
                if (raw.Width < 1 || raw.Height < 1)
                    throw new InvalidOperationException("图片尺寸无效。");
                if (raw.Width > Geometry.MaxDimension || raw.Height > Geometry.MaxDimension)
                    throw new InvalidOperationException(string.Format("图片尺寸为 {0} × {1}，超过了上限 {2} × {2}。", raw.Width, raw.Height, Geometry.MaxDimension));

                Bitmap normalized = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb);
                normalized.SetResolution(96f, 96f);
                try
                {
                    using (Graphics g = Graphics.FromImage(normalized))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(raw, new Rectangle(0, 0, raw.Width, raw.Height), 0, 0, raw.Width, raw.Height, GraphicsUnit.Pixel);
                    }
                }
                catch
                {
                    normalized.Dispose();
                    throw;
                }
                return normalized;
            }
        }

        /// <summary>
        /// Creates the premultiplied bitmap handed to UpdateLayeredWindow. When the output
        /// size equals the source size, GDI+ copies it without resampling.
        /// </summary>
        public static Bitmap CreateDisplayBitmap(Bitmap source, AppSettings s, out Size outputSize)
        {
            if (source == null) throw new ArgumentNullException("source");
            outputSize = Geometry.ComputeOutputSize(source.Size, s);

            bool flip = s.FlipX || s.FlipY;
            Bitmap oriented = null;
            try
            {
                Bitmap input = source;
                if (flip)
                {
                    oriented = (Bitmap)source.Clone();
                    if (s.FlipX && s.FlipY) oriented.RotateFlip(RotateFlipType.Rotate180FlipNone);
                    else if (s.FlipX) oriented.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    else oriented.RotateFlip(RotateFlipType.RotateNoneFlipY);
                    input = oriented;
                }

                Bitmap result = new Bitmap(outputSize.Width, outputSize.Height, PixelFormat.Format32bppPArgb);
                result.SetResolution(96f, 96f);
                try
                {
                    using (Graphics g = Graphics.FromImage(result))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingMode = CompositingMode.SourceOver;
                        g.SmoothingMode = SmoothingMode.None;
                        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                        bool sameSize = outputSize.Width == input.Width && outputSize.Height == input.Height;
                        g.InterpolationMode = (sameSize || s.NearestNeighbor) ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        if (!sameSize)
                        {
                            g.CompositingQuality = CompositingQuality.HighQuality;
                        }

                        if (sameSize)
                        {
                            // Nearest-neighbour plus Half pixel offset gives a 1:1 copy.
                            g.DrawImage(input, new Rectangle(0, 0, outputSize.Width, outputSize.Height), 0, 0, input.Width, input.Height, GraphicsUnit.Pixel);
                        }
                        else
                        {
                            using (ImageAttributes attr = new ImageAttributes())
                            {
                                attr.SetWrapMode(WrapMode.TileFlipXY);
                                g.DrawImage(input, new Rectangle(0, 0, outputSize.Width, outputSize.Height), 0, 0, input.Width, input.Height, GraphicsUnit.Pixel, attr);
                            }
                        }
                    }
                }
                catch
                {
                    result.Dispose();
                    throw;
                }
                return result;
            }
            finally
            {
                if (oriented != null) oriented.Dispose();
            }
        }
    }

    internal sealed class ScreenChoice
    {
        public readonly Screen Screen;

        public ScreenChoice(Screen screen)
        {
            Screen = screen;
        }

        public override string ToString()
        {
            string name = Screen.DeviceName ?? "";
            if (name.StartsWith("\\\\.\\", StringComparison.Ordinal)) name = name.Substring(4);
            string primary = Screen.Primary ? " · 主屏" : "";
            return string.Format("{0} · {1} × {2}{3}", name, Screen.Bounds.Width, Screen.Bounds.Height, primary);
        }

        public static Screen Find(string deviceName)
        {
            Screen[] screens = Screen.AllScreens;
            if (!string.IsNullOrEmpty(deviceName))
            {
                for (int i = 0; i < screens.Length; i++)
                {
                    if (string.Equals(screens[i].DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                        return screens[i];
                }
            }
            return Screen.PrimaryScreen;
        }
    }

    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(10, 10, 12);
        public static readonly Color Surface = Color.FromArgb(18, 18, 21);
        public static readonly Color SurfaceAlt = Color.FromArgb(24, 24, 28);
        public static readonly Color SurfaceHover = Color.FromArgb(34, 34, 40);
        public static readonly Color Input = Color.FromArgb(14, 14, 17);
        public static readonly Color Border = Color.FromArgb(38, 38, 44);
        public static readonly Color BorderStrong = Color.FromArgb(62, 62, 70);
        public static readonly Color Text = Color.FromArgb(244, 244, 245);
        public static readonly Color Muted = Color.FromArgb(154, 154, 164);
        public static readonly Color Faint = Color.FromArgb(104, 104, 114);
        public static readonly Color Accent = Color.FromArgb(244, 244, 245);
        public static readonly Color AccentHover = Color.FromArgb(228, 228, 234);
        public static readonly Color AccentDown = Color.FromArgb(208, 208, 216);
        public static readonly Color AccentDim = Color.FromArgb(30, 30, 35);
        public static readonly Color AccentText = Color.FromArgb(10, 10, 12);
        public static readonly Color LiveDot = Color.FromArgb(74, 222, 128);
        public static readonly Color Warning = Color.FromArgb(217, 160, 91);
        public static readonly Color Danger = Color.FromArgb(229, 107, 107);

        public static readonly string FamilyName = PickFamily();
        public static readonly string MonoFamilyName = PickMonoFamily();
        public static readonly Font Body = new Font(FamilyName, 9f, FontStyle.Regular);
        public static readonly Font BodyBold = new Font(FamilyName, 9f, FontStyle.Bold);
        public static readonly Font Small = new Font(FamilyName, 8f, FontStyle.Regular);
        public static readonly Font SmallBold = new Font(FamilyName, 8f, FontStyle.Bold);
        public static readonly Font Section = new Font(FamilyName, 9.25f, FontStyle.Bold);
        public static readonly Font Title = new Font(FamilyName, 16f, FontStyle.Bold);
        public static readonly Font Stat = new Font(MonoFamilyName, 18f, FontStyle.Bold);
        public static readonly Font Mono = new Font(MonoFamilyName, 9f, FontStyle.Regular);
        public static readonly Font MonoSmall = new Font(MonoFamilyName, 8.25f, FontStyle.Regular);
        public static readonly Font Button = new Font(FamilyName, 9.25f, FontStyle.Bold);
        public static readonly Font ButtonSmall = new Font(FamilyName, 8.5f, FontStyle.Regular);

        private static string PickFamily()
        {
            // Prefer Microsoft YaHei UI first so CJK + Latin share predictable GDI+ metrics
            // (Segoe UI Variable Text lacks Chinese glyphs and triggers mismatched fallback height).
            string[] wanted = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI Variable Text", "Segoe UI" };
            try
            {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    for (int w = 0; w < wanted.Length; w++)
                    {
                        for (int i = 0; i < fonts.Families.Length; i++)
                        {
                            if (string.Equals(fonts.Families[i].Name, wanted[w], StringComparison.OrdinalIgnoreCase))
                                return fonts.Families[i].Name;
                        }
                    }
                }
            }
            catch
            {
            }
            return "Segoe UI";
        }

        private static string PickMonoFamily()
        {
            string[] wanted = new string[] { "Cascadia Mono", "Consolas", "Segoe UI" };
            try
            {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    for (int w = 0; w < wanted.Length; w++)
                    {
                        for (int i = 0; i < fonts.Families.Length; i++)
                        {
                            if (string.Equals(fonts.Families[i].Name, wanted[w], StringComparison.OrdinalIgnoreCase))
                                return fonts.Families[i].Name;
                        }
                    }
                }
            }
            catch
            {
            }
            return "Consolas";
        }
    }

    internal static class Ui
    {
        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static Color Blend(Color from, Color to, float amount)
        {
            if (amount < 0f) amount = 0f;
            if (amount > 1f) amount = 1f;
            return Color.FromArgb(
                (int)Math.Round(from.A + (to.A - from.A) * amount),
                (int)Math.Round(from.R + (to.R - from.R) * amount),
                (int)Math.Round(from.G + (to.G - from.G) * amount),
                (int)Math.Round(from.B + (to.B - from.B) * amount));
        }

        public static string Signed(int value)
        {
            return value > 0 ? "+" + value.ToString(CultureInfo.InvariantCulture) : value.ToString(CultureInfo.InvariantCulture);
        }

        public static void StylePrimaryButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Theme.AccentHover;
            b.FlatAppearance.MouseDownBackColor = Theme.AccentDown;
            b.BackColor = Theme.Accent;
            b.ForeColor = Theme.AccentText;
            b.Font = Theme.Button;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }

        public static void StyleSecondaryButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Theme.BorderStrong;
            b.FlatAppearance.MouseOverBackColor = Theme.SurfaceHover;
            b.FlatAppearance.MouseDownBackColor = Theme.Surface;
            b.BackColor = Theme.SurfaceAlt;
            b.ForeColor = Theme.Text;
            b.Font = Theme.ButtonSmall;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }

        public static void StyleSubtleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Theme.Border;
            b.FlatAppearance.MouseOverBackColor = Theme.SurfaceAlt;
            b.FlatAppearance.MouseDownBackColor = Theme.Input;
            b.BackColor = Theme.Surface;
            b.ForeColor = Theme.Muted;
            b.Font = Theme.ButtonSmall;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }
    }

    internal static class AppIconFactory
    {
        public static void DrawMark(Graphics g, RectangleF rect, Color color, Color core)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float stroke = Math.Max(1.2f, rect.Width * 0.055f);
            float outerPad = stroke / 2f + Math.Max(0.5f, rect.Width * 0.08f);
            float ringSize = Math.Max(2f, rect.Width - outerPad * 2f);
            float r = ringSize / 2f;

            using (Pen pen = new Pen(color, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawEllipse(pen, cx - r, cy - r, ringSize, ringSize);

                float tickOuter = r + rect.Width * 0.08f;
                float tickInner = r - rect.Width * 0.14f;
                g.DrawLine(pen, cx, cy - tickOuter, cx, cy - tickInner);
                g.DrawLine(pen, cx, cy + tickInner, cx, cy + tickOuter);
                g.DrawLine(pen, cx - tickOuter, cy, cx - tickInner, cy);
                g.DrawLine(pen, cx + tickInner, cy, cx + tickOuter, cy);
            }

            using (SolidBrush brush = new SolidBrush(core))
            {
                float d = Math.Max(2f, rect.Width * 0.13f);
                g.FillEllipse(brush, cx - d / 2f, cy - d / 2f, d, d);
            }
        }
    }

    internal static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int CX;
            public int CY;
            public SIZE(int cx, int cy) { CX = cx; CY = cy; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x02;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        public static int GetWindowLong(IntPtr hWnd, int index)
        {
            return IntPtr.Size == 8 ? (int)GetWindowLongPtr64(hWnd, index).ToInt64() : GetWindowLong32(hWnd, index);
        }

        public static IntPtr SetWindowLong(IntPtr hWnd, int index, IntPtr value)
        {
            return IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, index, value) : new IntPtr(SetWindowLong32(hWnd, index, value.ToInt32()));
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr obj);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string message);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumThreadWindows(uint dwThreadId, EnumWindowsProc lpfn, IntPtr lParam);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

    }
}
