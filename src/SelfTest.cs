using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace FreeCrosshair
{
    /// <summary>
    /// Headless regression checks. Run: FreeCrosshair.exe --self-test report.txt
    /// </summary>
    internal static class SelfTest
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder Log = new StringBuilder();

        public static int Run(string reportPath)
        {
            _passed = 0;
            _failed = 0;
            Log.Length = 0;
            Log.AppendLine("FreeCrosshair self-test " + SettingsStore.Version);
            Log.AppendLine("Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Log.AppendLine();

            AppSettings s = new AppSettings();
            Size src = new Size(37, 19);

            Size native = Geometry.ComputeOutputSize(src, s);
            Check("原始尺寸完全不缩放", native.Width == 37 && native.Height == 19, "37×19 -> " + Describe(native));

            s.Mode = SizeMode.Legacy100;
            Size legacy = Geometry.ComputeOutputSize(src, s);
            Check("原版模式强制 100×100", legacy.Width == 100 && legacy.Height == 100, Describe(legacy));

            s.Mode = SizeMode.Custom;
            s.KeepAspect = true;
            s.CustomWidth = 56;
            s.CustomHeight = 1;
            Geometry.SyncCustomAspect(s, src, true);
            Size proportional = Geometry.ComputeOutputSize(src, s);
            Check("锁定宽高比即按比例缩放（150%）",
                s.CustomWidth == 56 && s.CustomHeight == 29 && proportional.Width == 56 && proportional.Height == 29,
                "37×19，填宽 56 -> " + Describe(proportional));

            s.CustomWidth = 1;
            s.CustomHeight = 1;
            Geometry.SyncCustomAspect(s, src, true);
            Size tiny = Geometry.ComputeOutputSize(src, s);
            Check("极小自定义尺寸至少为 1×1",
                tiny.Width >= 1 && tiny.Height >= 1 && s.CustomHeight == 1,
                "37×19，填宽 1 -> " + Describe(tiny));

            s.KeepAspect = false;
            s.CustomWidth = 54;
            s.CustomHeight = 73;
            Size custom = Geometry.ComputeOutputSize(src, s);
            Check("自定义宽高可独立设置", custom.Width == 54 && custom.Height == 73, Describe(custom));

            s.KeepAspect = true;
            s.CustomWidth = 74;
            s.CustomHeight = 73;
            Geometry.SyncCustomAspect(s, src, true);
            Check("锁定比例：改宽同步改高", s.CustomWidth == 74 && s.CustomHeight == 38, "74 宽 -> 高 " + s.CustomHeight);
            s.CustomHeight = 100;
            Geometry.SyncCustomAspect(s, src, false);
            Check("锁定比例：改高同步改宽", s.CustomWidth == 195 && s.CustomHeight == 100, "100 高 -> 宽 " + s.CustomWidth);

            AppSettings clamped = new AppSettings();
            clamped.LegacyPercent = 9999;
            clamped.Opacity = 1;
            clamped.OffsetX = -99999;
            clamped.CustomWidth = 0;
            clamped.CustomHeight = 99999;
            SettingsStore.Normalize(clamped);
            Check("非法设置会被限制到安全范围",
                clamped.LegacyPercent == Geometry.MaxPercent && clamped.Opacity == 10
                && clamped.OffsetX == -Geometry.MaxOffset && clamped.CustomWidth == 1 && clamped.CustomHeight == Geometry.MaxDimension,
                string.Format("legacyPercent={0}, opacity={1}, offsetX={2}, width={3}, height={4}", clamped.LegacyPercent, clamped.Opacity, clamped.OffsetX, clamped.CustomWidth, clamped.CustomHeight));

            TestSettingsRoundTrip();
            TestLegacyPercentMigration();
            TestImageLoadingAndRendering();
            TestCorruptSettings();

            Log.AppendLine();
            Log.AppendLine("RESULT: " + (_failed == 0 ? "PASS" : "FAIL") + " (" + _passed + " passed, " + _failed + " failed)");

            try
            {
                string dir = Path.GetDirectoryName(Path.GetFullPath(reportPath));
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(reportPath, Log.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
            return _failed == 0 ? 0 : 1;
        }

        private static void TestSettingsRoundTrip()
        {
            string tempDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest-" + Guid.NewGuid().ToString("N"));
            string old = Environment.GetEnvironmentVariable("FREECROSSHAIR_DATA_DIR");
            try
            {
                Directory.CreateDirectory(tempDir);
                Environment.SetEnvironmentVariable("FREECROSSHAIR_DATA_DIR", tempDir);
                AppSettings expected = new AppSettings();
                expected.ImagePath = Path.Combine(tempDir, "a b & c's.png");
                expected.Mode = SizeMode.Custom;
                expected.CustomWidth = 321;
                expected.CustomHeight = 123;
                expected.KeepAspect = false;
                expected.OffsetX = -17;
                expected.OffsetY = 29;
                expected.MonitorDevice = @"\\.\DISPLAY9";
                expected.Opacity = 73;
                expected.ClickThrough = false;
                expected.Visible = false;
                expected.FlipX = true;
                expected.FlipY = true;
                expected.NearestNeighbor = true;
                expected.TrayTipShown = true;

                bool saved = SettingsStore.Save(expected);
                AppSettings actual = SettingsStore.Load();
                bool same = saved
                    && actual.ImagePath == expected.ImagePath
                    && actual.Mode == expected.Mode
                    && actual.CustomWidth == expected.CustomWidth
                    && actual.CustomHeight == expected.CustomHeight
                    && actual.KeepAspect == expected.KeepAspect
                    && actual.OffsetX == expected.OffsetX
                    && actual.OffsetY == expected.OffsetY
                    && actual.MonitorDevice == expected.MonitorDevice
                    && actual.Opacity == expected.Opacity
                    && actual.ClickThrough == expected.ClickThrough
                    && actual.Visible == expected.Visible
                    && actual.FlipX == expected.FlipX
                    && actual.FlipY == expected.FlipY
                    && actual.NearestNeighbor == expected.NearestNeighbor
                    && actual.TrayTipShown == expected.TrayTipShown;
                Check("设置 XML 保存并完整读回", same, same ? "全部字段一致" : "字段读回不一致");
            }
            catch (Exception ex)
            {
                Check("设置 XML 保存并完整读回", false, ex.GetType().Name + ": " + ex.Message + " @ " + ex.StackTrace);
            }
            finally
            {
                Environment.SetEnvironmentVariable("FREECROSSHAIR_DATA_DIR", old);
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void TestLegacyPercentMigration()
        {
            string tempDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest-" + Guid.NewGuid().ToString("N"));
            string old = Environment.GetEnvironmentVariable("FREECROSSHAIR_DATA_DIR");
            try
            {
                Directory.CreateDirectory(tempDir);
                Environment.SetEnvironmentVariable("FREECROSSHAIR_DATA_DIR", tempDir);
                string settingsPath = Path.Combine(tempDir, "settings.xml");
                File.WriteAllText(settingsPath,
                    "<FreeCrosshair version=\"1.2.0\"><ImagePath>old.png</ImagePath><Mode>Percent</Mode><Percent>150</Percent>"
                    + "<CustomWidth>999</CustomWidth><CustomHeight>999</CustomHeight><KeepAspect>false</KeepAspect></FreeCrosshair>",
                    new UTF8Encoding(false));

                AppSettings s = SettingsStore.Load();
                bool mapped = s.Mode == SizeMode.Custom && s.KeepAspect && s.LegacyPercent == 150;
                Geometry.ApplyLegacyPercent(s, new Size(37, 19));
                Check("旧版「按比例缩放」迁移为自定义+锁定比例",
                    mapped && s.CustomWidth == 56 && s.CustomHeight == 29 && s.LegacyPercent == 0,
                    "旧 Percent 150% + 37×19 -> 自定义 56×29，锁定宽高比");

                bool saved = SettingsStore.Save(s);
                string xml = File.ReadAllText(settingsPath);
                AppSettings reloaded = SettingsStore.Load();
                Check("迁移后只保存自定义宽高，不再写 Percent",
                    saved && !xml.Contains("<Percent>") && reloaded.Mode == SizeMode.Custom
                    && reloaded.CustomWidth == 56 && reloaded.CustomHeight == 29 && reloaded.KeepAspect,
                    "Mode=Custom，CustomWidth=56，CustomHeight=29");
            }
            catch (Exception ex)
            {
                Check("旧版「按比例缩放」迁移为自定义+锁定比例", false, ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                Environment.SetEnvironmentVariable("FREECROSSHAIR_DATA_DIR", old);
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void TestImageLoadingAndRendering()
        {
            string tempDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempDir);
                string pngPath = Path.Combine(tempDir, "pixels.png");

                using (Bitmap source = new Bitmap(4, 2, PixelFormat.Format32bppArgb))
                {
                    source.SetResolution(96f, 96f);
                    source.SetPixel(0, 0, Color.FromArgb(0, 0, 0, 0));
                    source.SetPixel(1, 0, Color.FromArgb(128, 200, 100, 50));
                    source.SetPixel(2, 0, Color.FromArgb(255, 255, 0, 0));
                    source.SetPixel(3, 0, Color.FromArgb(255, 0, 255, 0));
                    source.SetPixel(0, 1, Color.FromArgb(255, 0, 0, 255));
                    source.SetPixel(1, 1, Color.FromArgb(64, 10, 20, 30));
                    source.SetPixel(2, 1, Color.FromArgb(255, 255, 255, 255));
                    source.SetPixel(3, 1, Color.FromArgb(0, 0, 0, 0));
                    source.Save(pngPath, ImageFormat.Png);
                }

                Bitmap loaded = ImageRenderer.LoadBitmap(pngPath);
                try
                {
                    Check("PNG 载入并保留透明通道", loaded.Width == 4 && loaded.Height == 2 && loaded.GetPixel(0, 0).A == 0 && loaded.GetPixel(1, 0).A == 128,
                        string.Format("{0}×{1}, alpha(0,0)={2}, alpha(1,0)={3}", loaded.Width, loaded.Height, loaded.GetPixel(0, 0).A, loaded.GetPixel(1, 0).A));

                    AppSettings st = new AppSettings();
                    st.Mode = SizeMode.Native;
                    Size outSize;
                    using (Bitmap rendered = ImageRenderer.CreateDisplayBitmap(loaded, st, out outSize))
                    {
                        bool dims = outSize.Width == 4 && outSize.Height == 2 && rendered.Width == 4 && rendered.Height == 2;
                        Color a = rendered.GetPixel(0, 0);
                        Color b = rendered.GetPixel(1, 0);
                        Color c = rendered.GetPixel(2, 0);
                        bool pixelOk = a.A == 0 && b.A == 128 && b.G >= 98 && b.G <= 102 && b.R >= 198 && b.R <= 201 && c.A == 255 && c.R >= 254 && c.G == 0;
                        Check("原始尺寸 1:1 渲染：尺寸和像素颜色保持", dims && pixelOk,
                            string.Format("dims={0}×{1}, a={2}, b=({3},{4},{5},{6}), c=({7},{8},{9},{10})", rendered.Width, rendered.Height, a.A, b.R, b.G, b.B, b.A, c.R, c.G, c.B, c.A));
                    }

                    st.FlipX = true;
                    st.FlipY = true;
                    st.Mode = SizeMode.Custom;
                    st.CustomWidth = 8;
                    st.CustomHeight = 4;
                    st.NearestNeighbor = true;
                    Size scaledSize;
                    using (Bitmap rendered = ImageRenderer.CreateDisplayBitmap(loaded, st, out scaledSize))
                    {
                        Color originAfterFlip = rendered.GetPixel(0, 0);
                        Color blueAfterFlip = rendered.GetPixel(7, 0);
                        Color redAfterFlip = rendered.GetPixel(3, 3);
                        Check("自定义 2 倍且水平/垂直翻转后方向正确",
                            scaledSize.Width == 8 && scaledSize.Height == 4 && originAfterFlip.A == 0 && blueAfterFlip.B >= 250 && redAfterFlip.R >= 250 && redAfterFlip.G == 0,
                            string.Format("size={0}×{1}, top-left alpha={2}, blue at (7,0)=({3},{4},{5}), red at (3,3)=({6},{7},{8})", scaledSize.Width, scaledSize.Height, originAfterFlip.A, blueAfterFlip.R, blueAfterFlip.G, blueAfterFlip.B, redAfterFlip.R, redAfterFlip.G, redAfterFlip.B));
                    }

                    st.FlipX = false;
                    st.FlipY = false;
                    st.Mode = SizeMode.Legacy100;
                    Size legacySize;
                    using (Bitmap rendered = ImageRenderer.CreateDisplayBitmap(loaded, st, out legacySize))
                    {
                        Check("原版模式实际输出 100×100 位图", legacySize.Width == 100 && legacySize.Height == 100 && rendered.Width == 100 && rendered.Height == 100,
                            rendered.Width + "×" + rendered.Height);
                    }
                }
                finally
                {
                    loaded.Dispose();
                }
            }
            catch (Exception ex)
            {
                Check("图片载入与渲染", false, ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void TestCorruptSettings()
        {
            string tempDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest-" + Guid.NewGuid().ToString("N"));
            string old = Environment.GetEnvironmentVariable("FREECROSSHAIR_DATA_DIR");
            try
            {
                Directory.CreateDirectory(tempDir);
                File.WriteAllText(Path.Combine(tempDir, "settings.xml"), "<FreeCrosshair><Mode>NotAMode</Mode><Percent>bad");
                Environment.SetEnvironmentVariable("FREECROSSHAIR_DATA_DIR", tempDir);
                AppSettings s = SettingsStore.Load();
                Check("损坏的设置文件不会导致启动失败", s != null && s.Mode == SizeMode.Native && s.LegacyPercent == 0 && s.Opacity == 100, "已回退到默认值");
            }
            catch (Exception ex)
            {
                Check("损坏的设置文件不会导致启动失败", false, ex.Message);
            }
            finally
            {
                Environment.SetEnvironmentVariable("FREECROSSHAIR_DATA_DIR", old);
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static string Describe(Size s)
        {
            return s.Width + "×" + s.Height;
        }

        private static void Check(string name, bool ok, string detail)
        {
            if (ok) _passed++;
            else _failed++;
            Log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + name + " — " + detail);
        }
    }
}
