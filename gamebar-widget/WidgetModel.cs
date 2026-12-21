using System;
using Windows.Foundation;
using Windows.Storage;

namespace FreeCrosshair.GameBar
{
    internal enum WidgetSizeMode
    {
        Native = 0,
        // Value 1 was "Percent" before 1.2.0. WidgetSettings.Load migrates that
        // legacy value to Custom + KeepAspect.
        Custom = 2,
        Legacy100 = 3
    }

    internal sealed class WidgetSettings
    {
        private const string ContainerKey = "FreeCrosshairGameBar";

        public WidgetSizeMode Mode = WidgetSizeMode.Native;
        /// <summary>Transient one-shot migration hint from legacy Mode=1; never saved.</summary>
        public int LegacyPercent = 0;
        public int CustomWidth = 100;
        public int CustomHeight = 100;
        public bool KeepAspect = true;
        public int Opacity = 100;
        public bool FlipX = false;
        public bool FlipY = false;
        public string ImageFileName = "";
        public bool HasStoredSettings = false;

        private static ApplicationDataContainer Container
        {
            get { return ApplicationData.Current.LocalSettings.CreateContainer(ContainerKey, ApplicationDataCreateDisposition.Always); }
        }

        public static WidgetSettings Load()
        {
            WidgetSettings s = new WidgetSettings();
            try
            {
                ApplicationDataContainer c = Container;
                s.HasStoredSettings = c.Values.ContainsKey("Initialized");
                int rawMode = (int)WidgetSizeMode.Native;
                int savedPercent = 100;
                object v;
                if (c.Values.TryGetValue("Mode", out v)) rawMode = Convert.ToInt32(v);
                if (c.Values.TryGetValue("Percent", out v)) savedPercent = Convert.ToInt32(v);
                if (c.Values.TryGetValue("CustomWidth", out v)) s.CustomWidth = Convert.ToInt32(v);
                if (c.Values.TryGetValue("CustomHeight", out v)) s.CustomHeight = Convert.ToInt32(v);
                if (c.Values.TryGetValue("KeepAspect", out v)) s.KeepAspect = Convert.ToBoolean(v);
                if (c.Values.TryGetValue("Opacity", out v)) s.Opacity = Convert.ToInt32(v);
                if (c.Values.TryGetValue("FlipX", out v)) s.FlipX = Convert.ToBoolean(v);
                if (c.Values.TryGetValue("FlipY", out v)) s.FlipY = Convert.ToBoolean(v);
                if (c.Values.TryGetValue("ImageFileName", out v)) s.ImageFileName = Convert.ToString(v) ?? "";

                if (rawMode == 1)
                {
                    s.Mode = WidgetSizeMode.Custom;
                    s.KeepAspect = true;
                    s.LegacyPercent = Math.Max(10, Math.Min(800, savedPercent));
                }
                else if (rawMode == 2) s.Mode = WidgetSizeMode.Custom;
                else if (rawMode == 3) s.Mode = WidgetSizeMode.Legacy100;
                else s.Mode = WidgetSizeMode.Native;
            }
            catch
            {
                return new WidgetSettings();
            }
            Normalize(s);
            return s;
        }

        public void Save()
        {
            try
            {
                ApplicationDataContainer c = Container;
                c.Values["Initialized"] = true;
                c.Values["Mode"] = (int)Mode;
                if (c.Values.ContainsKey("Percent")) c.Values.Remove("Percent");
                c.Values["CustomWidth"] = CustomWidth;
                c.Values["CustomHeight"] = CustomHeight;
                c.Values["KeepAspect"] = KeepAspect;
                c.Values["Opacity"] = Opacity;
                c.Values["FlipX"] = FlipX;
                c.Values["FlipY"] = FlipY;
                c.Values["ImageFileName"] = ImageFileName ?? "";
            }
            catch
            {
            }
        }

        public static void Normalize(WidgetSettings s)
        {
            if (!Enum.IsDefined(typeof(WidgetSizeMode), s.Mode)) s.Mode = WidgetSizeMode.Native;
            if (s.LegacyPercent != 0) s.LegacyPercent = Math.Max(10, Math.Min(800, s.LegacyPercent));
            s.CustomWidth = Math.Max(1, Math.Min(PixelSizes.MaxDimension, s.CustomWidth));
            s.CustomHeight = Math.Max(1, Math.Min(PixelSizes.MaxDimension, s.CustomHeight));
            s.Opacity = Math.Max(10, Math.Min(100, s.Opacity));
            if (s.ImageFileName == null) s.ImageFileName = "";
        }
    }

    internal static class PixelSizes
    {
        public const int MaxDimension = 8192;

        public static Size Compute(int sourceWidth, int sourceHeight, WidgetSettings s)
        {
            double w;
            double h;
            switch (s.Mode)
            {
                case WidgetSizeMode.Custom:
                    w = s.CustomWidth;
                    h = s.CustomHeight;
                    break;
                case WidgetSizeMode.Legacy100:
                    w = 100;
                    h = 100;
                    break;
                default:
                    w = sourceWidth;
                    h = sourceHeight;
                    break;
            }
            int iw = Math.Max(1, Math.Min(MaxDimension, (int)Math.Round(w, MidpointRounding.AwayFromZero)));
            int ih = Math.Max(1, Math.Min(MaxDimension, (int)Math.Round(h, MidpointRounding.AwayFromZero)));
            return new Size(iw, ih);
        }

        public static void SyncAspect(WidgetSettings s, int sourceWidth, int sourceHeight, bool widthChanged)
        {
            if (!s.KeepAspect || sourceWidth <= 0 || sourceHeight <= 0) return;
            if (widthChanged)
            {
                double h = s.CustomWidth * (double)sourceHeight / sourceWidth;
                s.CustomHeight = Math.Max(1, Math.Min(MaxDimension, (int)Math.Round(h, MidpointRounding.AwayFromZero)));
            }
            else
            {
                double w = s.CustomHeight * (double)sourceWidth / sourceHeight;
                s.CustomWidth = Math.Max(1, Math.Min(MaxDimension, (int)Math.Round(w, MidpointRounding.AwayFromZero)));
            }
        }
    }
}
