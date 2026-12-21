using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Gaming.XboxGameBar;
using Windows.ApplicationModel;
using Windows.Foundation;
using Windows.Graphics.Display;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace FreeCrosshair.GameBar
{
    /// <summary>
    /// The whole widget UI is constructed in code (no .xaml files). This keeps the build
    /// usable with the plain .NET SDK, without the Visual Studio UWP XAML workload.
    /// </summary>
    internal sealed partial class WidgetPage : Page
    {
        private static readonly SolidColorBrush TransparentBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        private static readonly SolidColorBrush PanelBrush = new SolidColorBrush(Color.FromArgb(246, 13, 17, 23));
        private static readonly SolidColorBrush SurfaceBrush = new SolidColorBrush(Color.FromArgb(255, 20, 25, 33));
        private static readonly SolidColorBrush InputBrush = new SolidColorBrush(Color.FromArgb(255, 12, 16, 22));
        private static readonly SolidColorBrush SubtleBorderBrush = new SolidColorBrush(Color.FromArgb(255, 42, 53, 68));
        private static readonly SolidColorBrush TextBrush = new SolidColorBrush(Color.FromArgb(255, 237, 242, 248));
        private static readonly SolidColorBrush MutedBrush = new SolidColorBrush(Color.FromArgb(255, 143, 157, 172));
        private static readonly SolidColorBrush FaintBrush = new SolidColorBrush(Color.FromArgb(255, 102, 116, 132));
        private static readonly SolidColorBrush AccentBrush = new SolidColorBrush(Color.FromArgb(255, 50, 212, 125));
        private static readonly SolidColorBrush AccentTextBrush = new SolidColorBrush(Color.FromArgb(255, 5, 22, 15));
        private static readonly FontFamily UiFont = new FontFamily("Microsoft YaHei UI");
        private static readonly WidgetSizeMode[] ModeOrder =
        {
            WidgetSizeMode.Native, WidgetSizeMode.Custom, WidgetSizeMode.Legacy100
        };

        private readonly XboxGameBarWidget widget;
        private readonly CoreDispatcher uiDispatcher;
        private WidgetSettings settings = new WidgetSettings();
        private BitmapImage currentBitmap;

        private int sourceWidth;
        private int sourceHeight;
        private bool suppress;
        private bool initialized;
        private bool initStarted;
        private bool picking;
        private DisplayInformation displayInfo;

        private Grid rootGrid;
        private Border chrome;
        private ScrollViewer scroller;
        private Image previewImage;
        private Image crosshairImage;
        private TextBlock pinStateText;
        private TextBlock fileLabel;
        private TextBlock originalInfoText;
        private TextBlock modeHint;
        private TextBlock outputInfoText;
        private TextBlock opacityValueText;
        private TextBlock clickThroughText;
        private ComboBox modeCombo;
        private StackPanel customPanel;
        private Slider opacitySlider;
        private TextBox widthBox;
        private TextBox heightBox;
        private CheckBox lockAspectCheck;
        private CheckBox flipXCheck;
        private CheckBox flipYCheck;
        private Button pickButton;
        private Button centerButton;
        private double lastLayoutViewport = -1;
        private double lastLayoutExtent = -1;

        public WidgetPage(XboxGameBarWidget widget)
        {
            Diag.Write("WidgetPage ctor start; widget=" + (widget != null));
            this.widget = widget;
            uiDispatcher = Dispatcher;
            settings = WidgetSettings.Load();
            BuildUi();
            Loaded += WidgetPage_Loaded;
            Diag.Write("WidgetPage ctor end");
        }

        // ------------------------------------------------------------------ UI construction

        private void BuildUi()
        {
            rootGrid = new Grid();
            rootGrid.Background = TransparentBrush;
            rootGrid.RequestedTheme = ElementTheme.Dark;
            rootGrid.LayoutUpdated += RootGrid_LayoutUpdated;
            Content = rootGrid;

            crosshairImage = new Image();
            crosshairImage.Stretch = Stretch.Fill;
            crosshairImage.HorizontalAlignment = HorizontalAlignment.Center;
            crosshairImage.VerticalAlignment = VerticalAlignment.Center;
            crosshairImage.Visibility = Visibility.Collapsed;
            crosshairImage.RenderTransformOrigin = new Point(0.5, 0.5);
            crosshairImage.IsHitTestVisible = false;
            rootGrid.Children.Add(crosshairImage);

            chrome = new Border();
            chrome.Background = PanelBrush;
            chrome.BorderBrush = SubtleBorderBrush;
            chrome.BorderThickness = new Thickness(1);
            chrome.CornerRadius = new CornerRadius(12);
            chrome.Margin = new Thickness(6);
            chrome.Padding = new Thickness(16);

            scroller = new ScrollViewer();
            scroller.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            StackPanel stack = new StackPanel();
            scroller.Content = stack;
            chrome.Child = scroller;
            rootGrid.Children.Add(chrome);

            // Header
            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            StackPanel titleStack = new StackPanel();
            titleStack.Children.Add(Text("自由准星", 22, TextBrush, FontWeights.SemiBold));
            titleStack.Children.Add(Text("图片准星 · Game Bar 版", 11, MutedBrush));
            header.Children.Add(titleStack);
            pinStateText = Text("未固定", 11, AccentBrush, FontWeights.SemiBold);
            pinStateText.HorizontalAlignment = HorizontalAlignment.Right;
            pinStateText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(pinStateText, 1);
            header.Children.Add(pinStateText);
            AddWithBottom(stack, header, 10);

            // Square preview stage on the left, image facts/actions on the right.
            Grid top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(184) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border previewBorder = new Border();
            previewBorder.Width = 184;
            previewBorder.Height = 184;
            previewBorder.CornerRadius = new CornerRadius(10);
            previewBorder.BorderThickness = new Thickness(1);
            previewBorder.BorderBrush = SubtleBorderBrush;
            previewBorder.HorizontalAlignment = HorizontalAlignment.Left;
            previewBorder.VerticalAlignment = VerticalAlignment.Top;
            LinearGradientBrush previewBackground = new LinearGradientBrush();
            previewBackground.StartPoint = new Point(0, 0);
            previewBackground.EndPoint = new Point(1, 1);
            previewBackground.GradientStops.Add(new GradientStop { Color = Color.FromArgb(255, 24, 34, 47), Offset = 0 });
            previewBackground.GradientStops.Add(new GradientStop { Color = Color.FromArgb(255, 8, 12, 19), Offset = 1 });
            previewBorder.Background = previewBackground;

            Grid previewStage = new Grid();
            previewImage = new Image();
            previewImage.Stretch = Stretch.Uniform;
            previewImage.HorizontalAlignment = HorizontalAlignment.Stretch;
            previewImage.VerticalAlignment = VerticalAlignment.Stretch;
            previewImage.Margin = new Thickness(12);
            previewImage.RenderTransformOrigin = new Point(0.5, 0.5);
            previewImage.IsHitTestVisible = false;
            previewStage.Children.Add(previewImage);
            previewBorder.Child = previewStage;
            top.Children.Add(previewBorder);

            StackPanel info = new StackPanel();
            info.Margin = new Thickness(16, 2, 0, 0);
            info.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(info, 1);
            fileLabel = Text("正在载入图片…", 12, MutedBrush);
            fileLabel.TextTrimming = TextTrimming.CharacterEllipsis;
            fileLabel.TextWrapping = TextWrapping.Wrap;
            fileLabel.MaxLines = 2;
            info.Children.Add(fileLabel);
            outputInfoText = Text("输出尺寸：—", 15, AccentBrush, FontWeights.SemiBold);
            outputInfoText.Margin = new Thickness(0, 8, 0, 0);
            info.Children.Add(outputInfoText);
            originalInfoText = Text("原图 —", 11, FaintBrush);
            originalInfoText.Margin = new Thickness(0, 2, 0, 0);
            info.Children.Add(originalInfoText);
            pickButton = PrimaryButton("选择图片…");
            pickButton.HorizontalAlignment = HorizontalAlignment.Left;
            pickButton.Margin = new Thickness(0, 12, 0, 0);
            pickButton.Click += PickButton_Click;
            info.Children.Add(pickButton);
            TextBlock previewNote = Text("预览按比例适应方框\r\n实际准星按输出尺寸显示", 11, FaintBrush, true);
            previewNote.Margin = new Thickness(0, 10, 0, 0);
            info.Children.Add(previewNote);
            top.Children.Add(info);
            AddWithBottom(stack, top, 10);

            // Size section
            AddWithBottom(stack, Text("尺寸与呈现", 13, TextBrush, FontWeights.SemiBold), 6);
            modeCombo = new ComboBox();
            modeCombo.Width = 270;
            modeCombo.MinHeight = 32;
            modeCombo.HorizontalAlignment = HorizontalAlignment.Left;
            modeCombo.FontFamily = UiFont;
            modeCombo.FontSize = 12;
            modeCombo.Foreground = TextBrush;
            modeCombo.Background = SurfaceBrush;
            modeCombo.BorderBrush = SubtleBorderBrush;
            modeCombo.Items.Add("原始尺寸（不缩放）");
            modeCombo.Items.Add("自定义尺寸");
            modeCombo.Items.Add("原版 100 × 100（强制缩放）");
            modeCombo.SelectionChanged += ModeCombo_SelectionChanged;
            AddWithBottom(stack, modeCombo, 8);

            customPanel = new StackPanel();
            customPanel.Orientation = Orientation.Horizontal;
            customPanel.Spacing = 6;
            customPanel.Children.Add(Text("宽", 12, TextBrush));
            widthBox = NumberBox();
            widthBox.TextChanged += WidthBox_TextChanged;
            widthBox.LostFocus += NumberBox_LostFocus;
            customPanel.Children.Add(widthBox);
            customPanel.Children.Add(Text("×", 12, MutedBrush));
            customPanel.Children.Add(Text("高", 12, TextBrush));
            heightBox = NumberBox();
            heightBox.TextChanged += HeightBox_TextChanged;
            heightBox.LostFocus += NumberBox_LostFocus;
            customPanel.Children.Add(heightBox);
            lockAspectCheck = new CheckBox();
            lockAspectCheck.Content = "锁定宽高比";
            lockAspectCheck.Foreground = TextBrush;
            lockAspectCheck.FontFamily = UiFont;
            lockAspectCheck.FontSize = 12;
            lockAspectCheck.MinHeight = 30;
            lockAspectCheck.VerticalAlignment = VerticalAlignment.Center;
            lockAspectCheck.Margin = new Thickness(8, 0, 0, 0);
            lockAspectCheck.Click += LockAspectCheck_Click;
            customPanel.Children.Add(lockAspectCheck);
            AddWithBottom(stack, customPanel, 6);

            modeHint = Text("", 11, MutedBrush, true);
            AddWithBottom(stack, modeHint, 8);

            // Divider
            Border divider = new Border();
            divider.Height = 1;
            divider.Background = SubtleBorderBrush;
            AddWithBottom(stack, divider, 10);

            // Opacity
            Grid opacityRow = new Grid();
            opacityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            opacityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            opacityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            TextBlock opacityLabel = Text("不透明度", 12, TextBrush);
            opacityLabel.Margin = new Thickness(0, 0, 8, 0);
            opacityRow.Children.Add(opacityLabel);
            opacitySlider = new Slider();
            opacitySlider.Minimum = 10;
            opacitySlider.Maximum = 100;
            opacitySlider.StepFrequency = 1;
            opacitySlider.Value = 100;
            opacitySlider.VerticalAlignment = VerticalAlignment.Center;
            opacitySlider.ValueChanged += OpacitySlider_ValueChanged;
            Grid.SetColumn(opacitySlider, 1);
            opacityRow.Children.Add(opacitySlider);
            opacityValueText = Text("100%", 12, AccentBrush, FontWeights.SemiBold);
            opacityValueText.Width = 40;
            opacityValueText.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(opacityValueText, 2);
            opacityRow.Children.Add(opacityValueText);
            AddWithBottom(stack, opacityRow, 4);

            StackPanel flipRow = new StackPanel();
            flipRow.Orientation = Orientation.Horizontal;
            flipRow.Spacing = 18;
            flipXCheck = new CheckBox();
            flipXCheck.Content = "水平翻转";
            flipXCheck.Foreground = TextBrush;
            flipXCheck.FontFamily = UiFont;
            flipXCheck.FontSize = 12;
            flipXCheck.MinHeight = 30;
            flipXCheck.Click += FlipCheck_Click;
            flipRow.Children.Add(flipXCheck);
            flipYCheck = new CheckBox();
            flipYCheck.Content = "垂直翻转";
            flipYCheck.Foreground = TextBrush;
            flipYCheck.FontFamily = UiFont;
            flipYCheck.FontSize = 12;
            flipYCheck.MinHeight = 30;
            flipYCheck.Click += FlipCheck_Click;
            flipRow.Children.Add(flipYCheck);
            AddWithBottom(stack, flipRow, 6);

            centerButton = SecondaryButton("使准星居中");
            centerButton.HorizontalAlignment = HorizontalAlignment.Left;
            centerButton.Click += CenterButton_Click;
            AddWithBottom(stack, centerButton, 8);

            AddWithBottom(stack, Text("点 Game Bar 标题栏图钉固定；固定后只保留透明准星，再点图钉取消。\r\n在 Game Bar 的小组件设置里开启「点击穿透」。", 11, FaintBrush, true), 6);
            clickThroughText = Text("点击穿透：—（由 Game Bar 控制）", 11, MutedBrush);
            stack.Children.Add(clickThroughText);
        }

        private TextBlock Text(string text, double size, SolidColorBrush foreground)
        {
            return Text(text, size, foreground, FontWeights.Normal, false);
        }

        private TextBlock Text(string text, double size, SolidColorBrush foreground, bool wrap)
        {
            return Text(text, size, foreground, FontWeights.Normal, wrap);
        }

        private TextBlock Text(string text, double size, SolidColorBrush foreground, FontWeight weight)
        {
            return Text(text, size, foreground, weight, false);
        }

        private TextBlock Text(string text, double size, SolidColorBrush foreground, FontWeight weight, bool wrap)
        {
            TextBlock block = new TextBlock();
            block.Text = text;
            block.FontSize = size;
            block.Foreground = foreground;
            block.FontFamily = UiFont;
            block.FontWeight = weight;
            block.TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            block.VerticalAlignment = VerticalAlignment.Center;
            return block;
        }

        private Button PrimaryButton(string text)
        {
            Button button = new Button();
            button.Content = text;
            button.Background = AccentBrush;
            button.Foreground = AccentTextBrush;
            button.BorderThickness = new Thickness(0);
            button.BorderBrush = TransparentBrush;
            button.CornerRadius = new CornerRadius(6);
            button.Padding = new Thickness(12, 6, 12, 6);
            button.MinHeight = 32;
            button.FontFamily = UiFont;
            button.FontSize = 12;
            button.FontWeight = FontWeights.SemiBold;
            return button;
        }

        private Button SecondaryButton(string text)
        {
            Button button = new Button();
            button.Content = text;
            button.Background = SurfaceBrush;
            button.Foreground = TextBrush;
            button.BorderBrush = SubtleBorderBrush;
            button.BorderThickness = new Thickness(1);
            button.CornerRadius = new CornerRadius(6);
            button.Padding = new Thickness(12, 6, 12, 6);
            button.MinHeight = 32;
            button.FontFamily = UiFont;
            button.FontSize = 12;
            return button;
        }

        private TextBox NumberBox()
        {
            TextBox box = new TextBox();
            box.Width = 60;
            box.MinHeight = 30;
            box.MaxLength = 4;
            box.TextAlignment = TextAlignment.Center;
            box.FontFamily = UiFont;
            box.FontSize = 12;
            box.Foreground = TextBrush;
            box.Background = InputBrush;
            box.BorderBrush = SubtleBorderBrush;
            box.BorderThickness = new Thickness(1);
            box.Padding = new Thickness(4, 3, 4, 3);
            InputScope scope = new InputScope();
            InputScopeName name = new InputScopeName();
            name.NameValue = InputScopeNameValue.Number;
            scope.Names.Add(name);
            box.InputScope = scope;
            box.IsSpellCheckEnabled = false;
            box.IsTextPredictionEnabled = false;
            box.BeforeTextChanging += NumberBox_BeforeTextChanging;
            return box;
        }

        private void AddWithBottom(StackPanel parent, FrameworkElement child, double bottom)
        {
            child.Margin = new Thickness(0, 0, 0, bottom);
            parent.Children.Add(child);
        }

        private void RootGrid_LayoutUpdated(object sender, object e)
        {
            if (!initialized || scroller == null) return;
            try
            {
                double viewport = scroller.ViewportHeight;
                double extent = scroller.ExtentHeight;
                if (Math.Abs(viewport - lastLayoutViewport) < 0.5 && Math.Abs(extent - lastLayoutExtent) < 0.5) return;
                lastLayoutViewport = viewport;
                lastLayoutExtent = extent;
                Rect bounds = Window.Current != null ? Window.Current.Bounds : new Rect();
                Diag.Write("layout window=" + bounds.Width.ToString("0.#", CultureInfo.InvariantCulture)
                    + "x" + bounds.Height.ToString("0.#", CultureInfo.InvariantCulture)
                    + " viewport=" + viewport.ToString("0.#", CultureInfo.InvariantCulture)
                    + " extent=" + extent.ToString("0.#", CultureInfo.InvariantCulture)
                    + " scrollable=" + scroller.ScrollableHeight.ToString("0.#", CultureInfo.InvariantCulture));
            }
            catch
            {
            }
        }

        /// <summary>
        /// The 1000px coordinate-style images used for real reticles become fuzzy when XAML
        /// scales them directly into the preview. Decode a Fant-filtered, preview-sized
        /// SoftwareBitmap (downscale only; small images keep their own pixel grid).
        /// </summary>
        private async Task<SoftwareBitmapSource> CreatePreviewSourceAsync(StorageFile file, int w, int h)
        {
            const uint maxPreviewEdge = 360;
            double factor = Math.Min(1.0, maxPreviewEdge / (double)Math.Max(w, h));
            uint scaledW = (uint)Math.Max(1, (int)Math.Round(w * factor));
            uint scaledH = (uint)Math.Max(1, (int)Math.Round(h * factor));
            BitmapInterpolationMode interpolation = factor < 0.999
                ? BitmapInterpolationMode.Fant
                : BitmapInterpolationMode.NearestNeighbor;

            using (IRandomAccessStream read = await file.OpenAsync(FileAccessMode.Read))
            {
                BitmapDecoder decoder = await BitmapDecoder.CreateAsync(read);
                BitmapTransform transform = new BitmapTransform();
                transform.ScaledWidth = scaledW;
                transform.ScaledHeight = scaledH;
                transform.InterpolationMode = interpolation;
                using (SoftwareBitmap previewBitmap = await decoder.GetSoftwareBitmapAsync(
                    BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, transform,
                    ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage))
                {
                    TaskCompletionSource<SoftwareBitmapSource> completion = new TaskCompletionSource<SoftwareBitmapSource>();
                    Windows.Foundation.IAsyncAction started = uiDispatcher.RunAsync(CoreDispatcherPriority.Normal,
                        new DispatchedHandler(async delegate
                        {
                            try
                            {
                                SoftwareBitmapSource source = new SoftwareBitmapSource();
                                await source.SetBitmapAsync(previewBitmap);
                                completion.TrySetResult(source);
                            }
                            catch (Exception ex)
                            {
                                completion.TrySetException(ex);
                            }
                        }));
                    return await completion.Task;
                }
            }
        }

        // ------------------------------------------------------------------ lifecycle

        private async void WidgetPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (initStarted) return;
            initStarted = true;
            Diag.Write("WidgetPage Loaded start; pinned=" + (widget != null && widget.Pinned));
            try
            {
                if (widget != null)
                {
                    widget.PinnedChanged += Widget_PinnedChanged;
                    widget.ClickThroughEnabledChanged += Widget_ClickThroughChanged;
                    widget.GameBarDisplayModeChanged += Widget_ClickThroughChanged;
                }
                try
                {
                    displayInfo = DisplayInformation.GetForCurrentView();
                    displayInfo.DpiChanged += DisplayInfo_DpiChanged;
                }
                catch
                {
                }

                await LoadInitialImageAsync();
                await OnUi(delegate
                {
                    ApplySettingsToUi();
                    initialized = true;
                    UpdateChromeState();
                    UpdatePresentation(false);
                    UpdateStatusTexts();
                });
                Diag.Write("WidgetPage Loaded done");
            }
            catch (Exception ex)
            {
                Diag.Write("Loaded ERROR " + ex);
                await OnUi(delegate
                {
                    fileLabel.Text = "初始化失败：" + DescribeError(ex);
                    fileLabel.Foreground = AccentBrush;
                });
            }
        }

        private async Task LoadInitialImageAsync()
        {
            StorageFile file = null;
            if (!string.IsNullOrEmpty(settings.ImageFileName))
            {
                try
                {
                    file = await ApplicationData.Current.LocalFolder.GetFileAsync(settings.ImageFileName);
                }
                catch
                {
                    file = null;
                }
            }

            if (file != null)
            {
                try
                {
                    if (await SetImageCoreAsync(file, false))
                    {
                        await OnUi(delegate { fileLabel.Text = settings.ImageFileName; });
                        return;
                    }
                }
                catch
                {
                }
            }

            // First use, or the previously picked file disappeared: fall back to the
            // small built-in reticle that ships in the package.
            try
            {
                // Read from InstalledLocation rather than ms-appx:// so it also works
                // when the optional app resource index (.pri) has not been generated.
                StorageFile bundled = await Package.Current.InstalledLocation.GetFileAsync("Assets\\DefaultCrosshair.png");
                await SetImageCoreAsync(bundled, !settings.HasStoredSettings);
                await OnUi(delegate
                {
                    settings.ImageFileName = "";
                    fileLabel.Text = "内置示例准星";
                    settings.Save();
                });
            }
            catch (Exception ex)
            {
                await OnUi(delegate { fileLabel.Text = "没有可用的准星图片，请选择一张 PNG。（" + DescribeError(ex) + "）"; });
            }
        }

        private async Task<bool> SetImageCoreAsync(StorageFile file, bool resetCustomFromImage)
        {
            int w;
            int h;
            using (IRandomAccessStream read = await file.OpenAsync(FileAccessMode.Read))
            {
                BitmapDecoder decoder = await BitmapDecoder.CreateAsync(read);
                w = (int)decoder.PixelWidth;
                h = (int)decoder.PixelHeight;
            }
            if (w < 1 || h < 1 || w > PixelSizes.MaxDimension || h > PixelSizes.MaxDimension)
                throw new InvalidOperationException("图片尺寸超出范围（1 - 8192 px）。");

            BitmapImage bitmap;
            using (IRandomAccessStream read = await file.OpenAsync(FileAccessMode.Read))
            {
                // BitmapImage is a XAML DependencyObject and is bound to the UI thread.
                // Create it and start decoding on the UI thread even though the file
                // stream and BitmapDecoder work run on the worker thread.
                bitmap = null;
                Windows.Foundation.IAsyncAction setSource = null;
                await OnUi(delegate
                {
                    bitmap = new BitmapImage();
                    bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    setSource = bitmap.SetSourceAsync(read);
                });
                await setSource;
            }

            SoftwareBitmapSource previewSource = null;
            try
            {
                previewSource = await CreatePreviewSourceAsync(file, w, h);
            }
            catch
            {
                // Fall back to the XAML-scaled original if the high quality preview
                // decode is not available for this image.
                previewSource = null;
            }

            await OnUi(delegate
            {
                sourceWidth = w;
                sourceHeight = h;
                currentBitmap = bitmap;
                if (previewSource != null) previewImage.Source = previewSource;
                else previewImage.Source = bitmap;
                crosshairImage.Source = bitmap;

                if (settings.LegacyPercent > 0)
                {
                    // Old Mode=1 ("Percent") becomes Custom + locked aspect. This has to
                    // wait for the real source dimensions, which are known only here.
                    double scale = settings.LegacyPercent / 100.0;
                    settings.CustomWidth = Math.Max(1, Math.Min(PixelSizes.MaxDimension,
                        (int)Math.Round(w * scale, MidpointRounding.AwayFromZero)));
                    settings.CustomHeight = Math.Max(1, Math.Min(PixelSizes.MaxDimension,
                        (int)Math.Round(h * scale, MidpointRounding.AwayFromZero)));
                    settings.Mode = WidgetSizeMode.Custom;
                    settings.KeepAspect = true;
                    settings.LegacyPercent = 0;
                    settings.Save();
                }
                else if (resetCustomFromImage)
                {
                    settings.CustomWidth = w;
                    settings.CustomHeight = h;
                }
            });
            return true;
        }

        // ------------------------------------------------------------------ settings and display

        private void ApplySettingsToUi()
        {
            suppress = true;
            try
            {
                int modeIndex = Array.IndexOf(ModeOrder, settings.Mode);
                if (modeIndex < 0) modeIndex = 0;
                modeCombo.SelectedIndex = modeIndex;
                widthBox.Text = settings.CustomWidth.ToString(CultureInfo.InvariantCulture);
                heightBox.Text = settings.CustomHeight.ToString(CultureInfo.InvariantCulture);
                lockAspectCheck.IsChecked = settings.KeepAspect;
                opacitySlider.Value = settings.Opacity;
                opacityValueText.Text = settings.Opacity.ToString(CultureInfo.InvariantCulture) + "%";
                flipXCheck.IsChecked = settings.FlipX;
                flipYCheck.IsChecked = settings.FlipY;
            }
            finally
            {
                suppress = false;
            }
            UpdateModeControls();
            UpdatePinnedHint();
        }

        private void UpdateModeControls()
        {
            customPanel.Visibility = settings.Mode == WidgetSizeMode.Custom ? Visibility.Visible : Visibility.Collapsed;
            switch (settings.Mode)
            {
                case WidgetSizeMode.Custom:
                    modeHint.Text = "宽、高可分别设置；勾选「锁定宽高比」就是按原图比例缩放，只需改一边，另一边自动同步。";
                    break;
                case WidgetSizeMode.Legacy100:
                    modeHint.Text = "复刻 CustomCrosshair 原版：强制缩放到 100 × 100 屏幕像素。";
                    break;
                default:
                    modeHint.Text = "不缩放：按图片原始像素尺寸显示，图片多大就显示多大。";
                    break;
            }
        }

        private void UpdatePinnedHint()
        {
            if (widget == null)
            {
                pinStateText.Text = "前景预览";
                return;
            }
            pinStateText.Text = widget.Pinned ? "已固定" : "未固定";
        }

        private void UpdateStatusTexts()
        {
            UpdatePinnedHint();
            bool clickThrough = widget != null && widget.ClickThroughEnabled;
            clickThroughText.Text = clickThrough
                ? "点击穿透：开（由 Game Bar 控制）"
                : "点击穿透：关 · 固定时建议在 Game Bar 的小组件设置中开启";
        }

        private void UpdateChromeState()
        {
            bool pinned = widget != null && widget.Pinned;
            chrome.Visibility = pinned ? Visibility.Collapsed : Visibility.Visible;
            crosshairImage.Visibility = pinned ? Visibility.Visible : Visibility.Collapsed;
            UpdatePinnedHint();
        }

        private double GetRasterizationScale()
        {
            try
            {
                double scale = DisplayInformation.GetForCurrentView().RawPixelsPerViewPixel;
                if (scale > 0.1) return scale;
            }
            catch
            {
            }
            return 1.0;
        }

        private async Task OnUi(Action action)
        {
            if (uiDispatcher.HasThreadAccess)
            {
                action();
                return;
            }
            await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, new DispatchedHandler(action));
        }

        private static string DescribeError(Exception ex)
        {
            string code = "0x" + ex.HResult.ToString("X8", CultureInfo.InvariantCulture);
            if (string.IsNullOrEmpty(ex.Message)) return ex.GetType().Name + " " + code;
            return ex.GetType().Name + " " + code + " " + ex.Message;
        }

        private void UpdatePresentation(bool save)
        {
            if (sourceWidth <= 0 || sourceHeight <= 0) return;
            double dipScale = GetRasterizationScale();
            Size output = PixelSizes.Compute(sourceWidth, sourceHeight, settings);
            outputInfoText.Text = "输出尺寸：" + output.Width.ToString(CultureInfo.InvariantCulture)
                + " × " + output.Height.ToString(CultureInfo.InvariantCulture) + " px";
            originalInfoText.Text = "原图 " + sourceWidth.ToString(CultureInfo.InvariantCulture)
                + " × " + sourceHeight.ToString(CultureInfo.InvariantCulture) + " px";

            // Game Bar renders a DPI-aware XAML surface. Converting desired physical pixels
            // to DIPs keeps "native" equal to the source pixel count across display scaling.
            crosshairImage.Width = Math.Max(1.0, output.Width / dipScale);
            crosshairImage.Height = Math.Max(1.0, output.Height / dipScale);
            crosshairImage.Opacity = settings.Opacity / 100.0;
            crosshairImage.RenderTransform = new ScaleTransform
            {
                ScaleX = settings.FlipX ? -1 : 1,
                ScaleY = settings.FlipY ? -1 : 1
            };

            previewImage.Opacity = settings.Opacity / 100.0;
            previewImage.RenderTransform = new ScaleTransform
            {
                ScaleX = settings.FlipX ? -1 : 1,
                ScaleY = settings.FlipY ? -1 : 1
            };

            opacityValueText.Text = settings.Opacity.ToString(CultureInfo.InvariantCulture) + "%";
            UpdateModeControls();
            UpdatePinnedHint();
            if (save) settings.Save();
        }

        // ------------------------------------------------------------------ UI events

        private void ModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (suppress || !initialized) return;
            int index = modeCombo.SelectedIndex;
            if (index < 0 || index >= ModeOrder.Length) return;
            settings.Mode = ModeOrder[index];
            UpdateModeControls();
            UpdatePresentation(true);
        }

        private void OpacitySlider_ValueChanged(object sender, Windows.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            int value = (int)Math.Round(opacitySlider.Value);
            value = Math.Max(10, Math.Min(100, value));
            settings.Opacity = value;
            opacityValueText.Text = value.ToString(CultureInfo.InvariantCulture) + "%";
            if (suppress || !initialized) return;
            UpdatePresentation(true);
        }

        private void NumberBox_BeforeTextChanging(TextBox sender, TextBoxBeforeTextChangingEventArgs args)
        {
            if (string.IsNullOrEmpty(args.NewText) || args.NewText.Length > 4)
            {
                args.Cancel = true;
                return;
            }
            for (int i = 0; i < args.NewText.Length; i++)
            {
                if (args.NewText[i] < '0' || args.NewText[i] > '9')
                {
                    args.Cancel = true;
                    return;
                }
            }
        }

        private void WidthBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (suppress || !initialized) return;
            int value;
            if (!int.TryParse(widthBox.Text, out value)) return;
            value = Math.Max(1, Math.Min(PixelSizes.MaxDimension, value));
            settings.CustomWidth = value;
            if (settings.KeepAspect && sourceWidth > 0 && sourceHeight > 0)
            {
                settings.CustomHeight = Math.Max(1, Math.Min(PixelSizes.MaxDimension,
                    (int)Math.Round(value * (double)sourceHeight / sourceWidth, MidpointRounding.AwayFromZero)));
                suppress = true;
                heightBox.Text = settings.CustomHeight.ToString(CultureInfo.InvariantCulture);
                suppress = false;
            }
            UpdatePresentation(true);
        }

        private void HeightBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (suppress || !initialized) return;
            int value;
            if (!int.TryParse(heightBox.Text, out value)) return;
            value = Math.Max(1, Math.Min(PixelSizes.MaxDimension, value));
            settings.CustomHeight = value;
            if (settings.KeepAspect && sourceWidth > 0 && sourceHeight > 0)
            {
                settings.CustomWidth = Math.Max(1, Math.Min(PixelSizes.MaxDimension,
                    (int)Math.Round(value * (double)sourceWidth / sourceHeight, MidpointRounding.AwayFromZero)));
                suppress = true;
                widthBox.Text = settings.CustomWidth.ToString(CultureInfo.InvariantCulture);
                suppress = false;
            }
            UpdatePresentation(true);
        }

        private void NumberBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            suppress = true;
            widthBox.Text = settings.CustomWidth.ToString(CultureInfo.InvariantCulture);
            heightBox.Text = settings.CustomHeight.ToString(CultureInfo.InvariantCulture);
            suppress = false;
        }

        private void LockAspectCheck_Click(object sender, RoutedEventArgs e)
        {
            if (suppress || !initialized) return;
            settings.KeepAspect = lockAspectCheck.IsChecked == true;
            if (settings.KeepAspect && sourceWidth > 0 && sourceHeight > 0)
            {
                settings.CustomHeight = Math.Max(1, Math.Min(PixelSizes.MaxDimension,
                    (int)Math.Round(settings.CustomWidth * (double)sourceHeight / sourceWidth, MidpointRounding.AwayFromZero)));
                suppress = true;
                heightBox.Text = settings.CustomHeight.ToString(CultureInfo.InvariantCulture);
                suppress = false;
            }
            settings.Save();
            UpdatePresentation(false);
        }

        private void FlipCheck_Click(object sender, RoutedEventArgs e)
        {
            if (suppress || !initialized) return;
            settings.FlipX = flipXCheck.IsChecked == true;
            settings.FlipY = flipYCheck.IsChecked == true;
            UpdatePresentation(true);
        }

        private async void PickButton_Click(object sender, RoutedEventArgs e)
        {
            if (picking || !initialized) return;
            picking = true;
            pickButton.IsEnabled = false;
            StorageFile pending = null;
            string pendingName = null;
            try
            {
                FileOpenPicker picker = new FileOpenPicker();
                picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
                picker.FileTypeFilter.Add(".png");
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");
                picker.FileTypeFilter.Add(".bmp");
                picker.FileTypeFilter.Add(".gif");
                picker.FileTypeFilter.Add(".tif");
                picker.FileTypeFilter.Add(".tiff");
                StorageFile picked = await picker.PickSingleFileAsync();
                if (picked == null) return;

                string ext = (picked.FileType ?? "").ToLowerInvariant();
                pendingName = "crosshair-import" + ext;
                pending = await picked.CopyAsync(ApplicationData.Current.LocalFolder, pendingName, NameCollisionOption.ReplaceExisting);
                if (!await SetImageCoreAsync(pending, true))
                    return;

                string finalName = "crosshair" + ext;
                string oldName = settings.ImageFileName;
                if (!string.IsNullOrEmpty(oldName) && oldName != finalName)
                {
                    try
                    {
                        StorageFile old = await ApplicationData.Current.LocalFolder.GetFileAsync(oldName);
                        await old.DeleteAsync();
                    }
                    catch
                    {
                    }
                }
                try
                {
                    if (pending.Name != finalName)
                    {
                        await pending.RenameAsync(finalName, NameCollisionOption.ReplaceExisting);
                        pending = null;
                    }
                }
                catch
                {
                    // If the rename is not allowed for any reason, the import file itself is
                    // still valid; remember that name instead.
                    finalName = pendingName;
                    pending = null;
                }

                await OnUi(delegate
                {
                    settings.ImageFileName = finalName;
                    fileLabel.Text = finalName;
                    fileLabel.Foreground = MutedBrush;
                    settings.Save();
                    ApplySettingsToUi();
                    UpdatePresentation(false);
                });
            }
            catch (Exception ex)
            {
                if (pending != null)
                {
                    try { await pending.DeleteAsync(); } catch { }
                }
                await OnUi(delegate
                {
                    fileLabel.Text = "图片读取失败：" + DescribeError(ex);
                    fileLabel.Foreground = AccentBrush;
                });
            }
            finally
            {
                picking = false;
                await OnUi(delegate { pickButton.IsEnabled = true; });
            }
        }

        private async void CenterButton_Click(object sender, RoutedEventArgs e)
        {
            if (widget == null) return;
            try
            {
                await widget.CenterWindowAsync();
            }
            catch
            {
            }
        }

        // ------------------------------------------------------------------ Game Bar state

        private async void Widget_PinnedChanged(XboxGameBarWidget sender, object args)
        {
            try
            {
                await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, new DispatchedHandler(delegate
                {
                    if (!initialized) return;
                    UpdateChromeState();
                    UpdatePresentation(false);
                    UpdateStatusTexts();
                }));
                await AdjustWindowForPinnedStateAsync();
            }
            catch
            {
            }
        }

        private async Task AdjustWindowForPinnedStateAsync()
        {
            if (widget == null) return;
            double needW = 520;
            double needH = 700;
            try
            {
                await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, new DispatchedHandler(delegate
                {
                    if (widget == null) return;
                    if (!widget.Pinned) return;
                    double dipScale = GetRasterizationScale();
                    Size output = PixelSizes.Compute(sourceWidth, sourceHeight, settings);
                    needW = Math.Min(1600.0, Math.Max(480.0, output.Width / dipScale + 48.0));
                    needH = Math.Min(1200.0, Math.Max(360.0, output.Height / dipScale + 48.0));
                }));
                if (widget == null) return;
                // Restore the full settings panel size after unpinning; otherwise the
                // window would stay at the tiny pinned reticle size and show a scrollbar.
                await widget.TryResizeWindowAsync(new Size(needW, needH));
                await widget.CenterWindowAsync();
            }
            catch
            {
                // Resizing/centering is a convenience. The widget must still remain usable if
                // the Game Bar build refuses a particular window size.
            }
        }

        private async void Widget_ClickThroughChanged(XboxGameBarWidget sender, object args)
        {
            try
            {
                await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, new DispatchedHandler(delegate
                {
                    if (initialized) UpdateStatusTexts();
                }));
            }
            catch
            {
            }
        }

        private async void DisplayInfo_DpiChanged(DisplayInformation sender, object args)
        {
            try
            {
                await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, new DispatchedHandler(delegate
                {
                    if (initialized) UpdatePresentation(false);
                }));
            }
            catch
            {
            }
        }
    }
}
