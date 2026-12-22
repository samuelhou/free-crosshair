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
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Shapes;

namespace FreeCrosshair.GameBar
{
    /// <summary>
    /// Minimal obsidian studio UI for the Xbox Game Bar widget, built purely in code
    /// (no .xaml files required). Palette and typography match the desktop WinForms app.
    /// </summary>
    internal sealed partial class WidgetPage : Page
    {
        private static readonly SolidColorBrush TransparentBrush = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        private static readonly SolidColorBrush PanelBrush = new SolidColorBrush(Color.FromArgb(248, 10, 10, 12));
        private static readonly SolidColorBrush SurfaceBrush = new SolidColorBrush(Color.FromArgb(255, 18, 18, 21));
        private static readonly SolidColorBrush SurfaceAltBrush = new SolidColorBrush(Color.FromArgb(255, 24, 24, 28));
        private static readonly SolidColorBrush InputBrush = new SolidColorBrush(Color.FromArgb(255, 14, 14, 17));
        private static readonly SolidColorBrush SubtleBorderBrush = new SolidColorBrush(Color.FromArgb(255, 38, 38, 44));
        private static readonly SolidColorBrush StrongBorderBrush = new SolidColorBrush(Color.FromArgb(255, 62, 62, 70));
        private static readonly SolidColorBrush TextBrush = new SolidColorBrush(Color.FromArgb(255, 244, 244, 245));
        private static readonly SolidColorBrush MutedBrush = new SolidColorBrush(Color.FromArgb(255, 154, 154, 164));
        private static readonly SolidColorBrush FaintBrush = new SolidColorBrush(Color.FromArgb(255, 104, 104, 114));
        private static readonly SolidColorBrush AccentBrush = new SolidColorBrush(Color.FromArgb(255, 244, 244, 245));
        private static readonly SolidColorBrush AccentTextBrush = new SolidColorBrush(Color.FromArgb(255, 10, 10, 12));
        private static readonly SolidColorBrush LiveDotBrush = new SolidColorBrush(Color.FromArgb(255, 74, 222, 128));
        private static readonly SolidColorBrush WarningBrush = new SolidColorBrush(Color.FromArgb(255, 217, 160, 91));
        private static readonly FontFamily UiFont = new FontFamily("Microsoft YaHei UI, Segoe UI Variable Text, Segoe UI");
        private static readonly FontFamily MonoFont = new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");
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
        private Border pinStateDot;
        private TextBlock fileLabel;
        private TextBlock originalInfoText;
        private TextBlock oddSizeWarning;
        private TextBlock modeHint;
        private TextBlock outputValueText;
        private TextBlock outputUnitText;
        private TextBlock opacityValueText;
        private TextBlock clickThroughText;
        private ComboBox modeCombo;
        private StackPanel customPanel;
        private ObsidianSlider opacitySlider;
        private TextBox widthBox;
        private TextBox heightBox;
        private ObsidianCheckBox lockAspectCheck;
        private ObsidianCheckBox flipXCheck;
        private ObsidianCheckBox flipYCheck;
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
            ApplyMonochromeControlResources();
            BuildUi();
            Loaded += WidgetPage_Loaded;
            Diag.Write("WidgetPage ctor end");
        }

        // Overrides Windows default blue accent tokens on CheckBox/Slider/ComboBox inside this page.
        private void ApplyMonochromeControlResources()
        {
            ResourceDictionary res = Resources;
            res["SystemAccentColor"] = Color.FromArgb(255, 244, 244, 245);
            res["CheckBoxCheckBackgroundFillChecked"] = AccentBrush;
            res["CheckBoxCheckBackgroundFillCheckedPointerOver"] = new SolidColorBrush(Color.FromArgb(255, 228, 228, 234));
            res["CheckBoxCheckBackgroundFillCheckedPressed"] = new SolidColorBrush(Color.FromArgb(255, 208, 208, 216));
            res["CheckBoxCheckBackgroundStrokeChecked"] = AccentBrush;
            res["CheckBoxCheckGlyphForegroundChecked"] = AccentTextBrush;
            res["CheckBoxCheckGlyphForegroundCheckedPointerOver"] = AccentTextBrush;
            res["CheckBoxCheckGlyphForegroundCheckedPressed"] = AccentTextBrush;
            res["CheckBoxCheckBackgroundStrokeUnchecked"] = StrongBorderBrush;
            res["CheckBoxCheckBackgroundFillUnchecked"] = InputBrush;
            res["SliderTrackValueFill"] = AccentBrush;
            res["SliderTrackValueFillPointerOver"] = AccentBrush;
            res["SliderTrackValueFillPressed"] = AccentBrush;
            res["SliderTrackFill"] = StrongBorderBrush;
            res["SliderTrackFillPointerOver"] = StrongBorderBrush;
            res["SliderThumbBackground"] = AccentBrush;
            res["SliderThumbBackgroundPointerOver"] = TextBrush;
            res["SliderThumbBackgroundPressed"] = new SolidColorBrush(Color.FromArgb(255, 208, 208, 216));
            res["ComboBoxDropDownBackground"] = SurfaceBrush;
            res["ComboBoxDropDownBorderBrush"] = StrongBorderBrush;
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
            chrome.Padding = new Thickness(20);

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
            titleStack.Children.Add(Text("自由准星", 18, TextBrush, FontWeights.SemiBold));
            titleStack.Children.Add(Text("Game Bar 小组件", 11, FaintBrush));
            header.Children.Add(titleStack);

            StackPanel pinBadge = new StackPanel();
            pinBadge.Orientation = Orientation.Horizontal;
            pinBadge.Spacing = 6;
            pinBadge.VerticalAlignment = VerticalAlignment.Center;
            pinStateDot = new Border();
            pinStateDot.Width = 6;
            pinStateDot.Height = 6;
            pinStateDot.CornerRadius = new CornerRadius(3);
            pinStateDot.Background = FaintBrush;
            pinStateDot.VerticalAlignment = VerticalAlignment.Center;
            pinBadge.Children.Add(pinStateDot);
            pinStateText = Text("未固定", 11, MutedBrush);
            pinBadge.Children.Add(pinStateText);
            Grid.SetColumn(pinBadge, 1);
            header.Children.Add(pinBadge);
            AddWithBottom(stack, header, 14);

            // Header divider
            AddWithBottom(stack, MakeDivider(), 16);

            // Square preview stage on the left, clean image specs & primary picker on the right.
            Grid top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(188) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border previewBorder = new Border();
            previewBorder.Width = 188;
            previewBorder.Height = 188;
            previewBorder.CornerRadius = new CornerRadius(10);
            previewBorder.BorderThickness = new Thickness(1);
            previewBorder.BorderBrush = SubtleBorderBrush;
            previewBorder.HorizontalAlignment = HorizontalAlignment.Left;
            previewBorder.VerticalAlignment = VerticalAlignment.Top;
            previewBorder.Background = SurfaceBrush;

            Grid previewStage = new Grid();
            previewImage = new Image();
            previewImage.Stretch = Stretch.Uniform;
            previewImage.HorizontalAlignment = HorizontalAlignment.Stretch;
            previewImage.VerticalAlignment = VerticalAlignment.Stretch;
            previewImage.Margin = new Thickness(14);
            previewImage.RenderTransformOrigin = new Point(0.5, 0.5);
            previewImage.IsHitTestVisible = false;
            Rectangle guideH = new Rectangle();
            guideH.Height = 1;
            guideH.Margin = new Thickness(12, 0, 12, 0);
            guideH.HorizontalAlignment = HorizontalAlignment.Stretch;
            guideH.VerticalAlignment = VerticalAlignment.Center;
            guideH.Fill = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
            guideH.IsHitTestVisible = false;
            previewStage.Children.Add(guideH);

            Rectangle guideV = new Rectangle();
            guideV.Width = 1;
            guideV.Margin = new Thickness(0, 12, 0, 12);
            guideV.HorizontalAlignment = HorizontalAlignment.Center;
            guideV.VerticalAlignment = VerticalAlignment.Stretch;
            guideV.Fill = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
            guideV.IsHitTestVisible = false;
            previewStage.Children.Add(guideV);

            previewStage.Children.Add(previewImage);
            previewBorder.Child = previewStage;
            top.Children.Add(previewBorder);

            StackPanel info = new StackPanel();
            info.Margin = new Thickness(18, 4, 0, 0);
            info.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(info, 1);
            fileLabel = Text("正在载入图片…", 12, MutedBrush);
            fileLabel.FontFamily = MonoFont;
            fileLabel.TextTrimming = TextTrimming.CharacterEllipsis;
            fileLabel.TextWrapping = TextWrapping.Wrap;
            fileLabel.MaxLines = 2;
            info.Children.Add(fileLabel);

            TextBlock outCaption = Text("输出尺寸", 11, FaintBrush);
            outCaption.Margin = new Thickness(0, 14, 0, 2);
            info.Children.Add(outCaption);
            StackPanel outRow = new StackPanel();
            outRow.Orientation = Orientation.Horizontal;
            outputValueText = Text("—", 20, TextBrush, FontWeights.SemiBold);
            outputValueText.FontFamily = MonoFont;
            outputValueText.VerticalAlignment = VerticalAlignment.Bottom;
            outRow.Children.Add(outputValueText);
            outputUnitText = Text("px", 12, FaintBrush);
            outputUnitText.Margin = new Thickness(5, 0, 0, 3);
            outputUnitText.VerticalAlignment = VerticalAlignment.Bottom;
            outRow.Children.Add(outputUnitText);
            info.Children.Add(outRow);
            originalInfoText = Text("原图 —", 11, FaintBrush);
            originalInfoText.FontFamily = MonoFont;
            originalInfoText.Margin = new Thickness(0, 4, 0, 0);
            info.Children.Add(originalInfoText);

            oddSizeWarning = Text("", 10.5, WarningBrush, true);
            oddSizeWarning.Margin = new Thickness(0, 5, 0, 0);
            oddSizeWarning.Visibility = Visibility.Collapsed;
            info.Children.Add(oddSizeWarning);

            pickButton = PrimaryButton("选择图片");
            pickButton.HorizontalAlignment = HorizontalAlignment.Stretch;
            pickButton.Margin = new Thickness(0, 14, 0, 0);
            pickButton.Click += PickButton_Click;
            info.Children.Add(pickButton);
            top.Children.Add(info);
            AddWithBottom(stack, top, 20);

            AddWithBottom(stack, MakeDivider(), 18);

            // Size & rendering section
            AddWithBottom(stack, Text("尺寸与呈现", 13, TextBrush, FontWeights.SemiBold), 10);
            modeCombo = new ComboBox();
            modeCombo.HorizontalAlignment = HorizontalAlignment.Stretch;
            modeCombo.MinHeight = 34;
            modeCombo.Height = 34;
            modeCombo.Padding = new Thickness(12, 0, 8, 0);
            modeCombo.VerticalContentAlignment = VerticalAlignment.Center;
            modeCombo.CornerRadius = new CornerRadius(6);
            modeCombo.FontFamily = UiFont;
            modeCombo.FontSize = 12;
            modeCombo.Foreground = TextBrush;
            modeCombo.Background = InputBrush;
            modeCombo.BorderBrush = SubtleBorderBrush;
            modeCombo.BorderThickness = new Thickness(1);
            modeCombo.Items.Add("原始尺寸（不缩放）");
            modeCombo.Items.Add("自定义尺寸");
            modeCombo.Items.Add("原版 100 × 100");
            modeCombo.SelectionChanged += ModeCombo_SelectionChanged;
            AddWithBottom(stack, modeCombo, 10);

            customPanel = new StackPanel();
            customPanel.Orientation = Orientation.Horizontal;
            customPanel.Spacing = 8;
            widthBox = NumberBox();
            widthBox.TextChanged += WidthBox_TextChanged;
            widthBox.LostFocus += NumberBox_LostFocus;
            customPanel.Children.Add(MakeStepperBox(widthBox, -1, 1, "宽度"));
            TextBlock timesLabel = Text("×", 12, FaintBrush);
            timesLabel.VerticalAlignment = VerticalAlignment.Center;
            customPanel.Children.Add(timesLabel);
            heightBox = NumberBox();
            heightBox.TextChanged += HeightBox_TextChanged;
            heightBox.LostFocus += NumberBox_LostFocus;
            customPanel.Children.Add(MakeStepperBox(heightBox, -1, 1, "高度"));
            lockAspectCheck = new ObsidianCheckBox("锁定宽高比");
            lockAspectCheck.VerticalAlignment = VerticalAlignment.Center;
            lockAspectCheck.Margin = new Thickness(8, 0, 0, 0);
            lockAspectCheck.Click += LockAspectCheck_Click;
            customPanel.Children.Add(lockAspectCheck);
            AddWithBottom(stack, customPanel, 8);

            modeHint = Text("", 11, FaintBrush, true);
            AddWithBottom(stack, modeHint, 18);

            AddWithBottom(stack, MakeDivider(), 18);

            // Appearance & position section
            AddWithBottom(stack, Text("显示与定位", 13, TextBrush, FontWeights.SemiBold), 10);
            Grid opacityRow = new Grid();
            opacityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            opacityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            opacityRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            opacityRow.Children.Add(Text("不透明度", 12, MutedBrush));
            opacitySlider = new ObsidianSlider();
            opacitySlider.Minimum = 10;
            opacitySlider.Maximum = 100;
            opacitySlider.Value = 100;
            opacitySlider.VerticalAlignment = VerticalAlignment.Center;
            opacitySlider.ValueChanged += OpacitySlider_ValueChanged;
            Grid.SetColumn(opacitySlider, 1);
            opacityRow.Children.Add(opacitySlider);
            opacityValueText = Text("100%", 12, TextBrush, FontWeights.SemiBold);
            opacityValueText.FontFamily = MonoFont;
            opacityValueText.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(opacityValueText, 2);
            opacityRow.Children.Add(opacityValueText);
            AddWithBottom(stack, opacityRow, 12);

            Grid actionsRow = new Grid();
            actionsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actionsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            StackPanel flipRow = new StackPanel();
            flipRow.Orientation = Orientation.Horizontal;
            flipRow.Spacing = 20;
            flipXCheck = new ObsidianCheckBox("水平翻转");
            flipXCheck.Click += FlipCheck_Click;
            flipRow.Children.Add(flipXCheck);
            flipYCheck = new ObsidianCheckBox("垂直翻转");
            flipYCheck.Click += FlipCheck_Click;
            flipRow.Children.Add(flipYCheck);
            actionsRow.Children.Add(flipRow);

            centerButton = SecondaryButton("居中准星");
            centerButton.Click += CenterButton_Click;
            Grid.SetColumn(centerButton, 1);
            actionsRow.Children.Add(centerButton);
            AddWithBottom(stack, actionsRow, 20);

            AddWithBottom(stack, MakeDivider(), 14);

            // Quiet status footer
            AddWithBottom(stack, Text("点击标题栏图钉固定；固定后仅保留透明准星。", 11, FaintBrush, true), 4);
            clickThroughText = Text("点击穿透：—", 11, MutedBrush);
            stack.Children.Add(clickThroughText);
        }

        private Border MakeDivider()
        {
            Border divider = new Border();
            divider.Height = 1;
            divider.Background = SubtleBorderBrush;
            return divider;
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
            button.Padding = new Thickness(16, 8, 16, 8);
            button.MinHeight = 36;
            button.FontFamily = UiFont;
            button.FontSize = 12;
            button.FontWeight = FontWeights.SemiBold;
            return button;
        }

        private Button SecondaryButton(string text)
        {
            Button button = new Button();
            button.Content = text;
            button.Background = SurfaceAltBrush;
            button.Foreground = TextBrush;
            button.BorderBrush = StrongBorderBrush;
            button.BorderThickness = new Thickness(1);
            button.CornerRadius = new CornerRadius(6);
            button.Padding = new Thickness(14, 7, 14, 7);
            button.MinHeight = 34;
            button.FontFamily = UiFont;
            button.FontSize = 12;
            return button;
        }

        private TextBox NumberBox()
        {
            TextBox box = new TextBox();
            box.Width = 52;
            box.MinWidth = 44;
            box.MinHeight = 28;
            box.Height = 30;
            box.MaxLength = 4;
            box.TextAlignment = TextAlignment.Center;
            box.VerticalContentAlignment = VerticalAlignment.Center;
            box.FontFamily = MonoFont;
            box.FontSize = 12;
            box.Foreground = TextBrush;
            box.Background = TransparentBrush;
            box.BorderBrush = TransparentBrush;
            box.BorderThickness = new Thickness(0);
            // TextBox content is top-aligned in the WinUI template; this keeps the
            // single-line number optically centered in the 32px stepper shell.
            box.Padding = new Thickness(2, 8, 2, 0);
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

        private Border MakeStepperBox(TextBox box, int decDelta, int incDelta, string name)
        {
            Border shell = new Border();
            shell.Height = 32;
            shell.CornerRadius = new CornerRadius(6);
            shell.Background = InputBrush;
            shell.BorderBrush = SubtleBorderBrush;
            shell.BorderThickness = new Thickness(1);

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });

            Button minus = StepButton("−", "减少" + name);
            minus.Click += delegate { StepTextBox(box, decDelta); };
            grid.Children.Add(minus);

            Border sepL = new Border();
            sepL.Width = 1;
            sepL.Background = SubtleBorderBrush;
            Grid.SetColumn(sepL, 1);
            grid.Children.Add(sepL);

            box.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(box, 2);
            grid.Children.Add(box);

            Border sepR = new Border();
            sepR.Width = 1;
            sepR.Background = SubtleBorderBrush;
            Grid.SetColumn(sepR, 3);
            grid.Children.Add(sepR);

            Button plus = StepButton("+", "增加" + name);
            plus.Click += delegate { StepTextBox(box, incDelta); };
            Grid.SetColumn(plus, 4);
            grid.Children.Add(plus);

            shell.Child = grid;
            return shell;
        }

        private Button StepButton(string glyph, string a11yName)
        {
            Button btn = new Button();
            btn.Content = glyph;
            btn.Width = 24;
            btn.Height = 30;
            btn.MinWidth = 24;
            btn.MinHeight = 28;
            // Button content has a small optical downward bias at this font size;
            // a little extra bottom padding centers the glyph in the 32px shell.
            btn.Padding = new Thickness(0, 0, 0, 4);
            btn.Background = TransparentBrush;
            btn.BorderThickness = new Thickness(0);
            btn.Foreground = MutedBrush;
            btn.FontFamily = UiFont;
            btn.FontSize = 13;
            btn.CornerRadius = new CornerRadius(0);
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(btn, a11yName);
            return btn;
        }

        private static void StepTextBox(TextBox box, int delta)
        {
            int current = 1;
            if (!int.TryParse(box.Text, out current)) current = 1;
            int next = Math.Max(1, Math.Min(PixelSizes.MaxDimension, current + delta));
            box.Text = next.ToString(CultureInfo.InvariantCulture);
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
                    fileLabel.Foreground = WarningBrush;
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

            try
            {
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
                    modeHint.Text = "自定义像素尺寸；锁定比例后修改单边自动同步。";
                    break;
                case WidgetSizeMode.Legacy100:
                    modeHint.Text = "复刻 CustomCrosshair 原版 100 × 100 强制缩放。";
                    break;
                default:
                    modeHint.Text = "1 图片像素 = 1 物理像素，不缩放。";
                    break;
            }
        }

        private void UpdatePinnedHint()
        {
            if (widget == null)
            {
                pinStateText.Text = "预览模式";
                pinStateDot.Background = LiveDotBrush;
                return;
            }
            pinStateText.Text = widget.Pinned ? "已固定" : "未固定";
            pinStateDot.Background = widget.Pinned ? LiveDotBrush : FaintBrush;
        }

        private void UpdateStatusTexts()
        {
            UpdatePinnedHint();
            bool clickThrough = widget != null && widget.ClickThroughEnabled;
            clickThroughText.Text = clickThrough
                ? "点击穿透已开启（由 Game Bar 控制）"
                : "点击穿透未开启 · 建议在 Game Bar 设置中启用";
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

        private static string BuildParityNotice(int width, int height)
        {
            bool oddW = (width % 2) != 0;
            bool oddH = (height % 2) != 0;
            if (!oddW && !oddH) return null;
            if (oddW && oddH) return "奇数宽高 · 常规屏偏移 0.5 px";
            if (oddW) return "奇数宽 · 水平偏移 0.5 px";
            return "奇数高 · 垂直偏移 0.5 px";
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
            outputValueText.Text = output.Width.ToString(CultureInfo.InvariantCulture)
                + " × " + output.Height.ToString(CultureInfo.InvariantCulture);
            originalInfoText.Text = "原图 " + sourceWidth.ToString(CultureInfo.InvariantCulture)
                + " × " + sourceHeight.ToString(CultureInfo.InvariantCulture) + " px";
            string parityNotice = BuildParityNotice((int)output.Width, (int)output.Height);
            if (string.IsNullOrEmpty(parityNotice))
            {
                oddSizeWarning.Text = "";
                oddSizeWarning.Visibility = Visibility.Collapsed;
            }
            else
            {
                oddSizeWarning.Text = parityNotice;
                oddSizeWarning.Visibility = Visibility.Visible;
            }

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

        private void OpacitySlider_ValueChanged(object sender, EventArgs e)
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

        private void LockAspectCheck_Click(object sender, EventArgs e)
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

        private void FlipCheck_Click(object sender, EventArgs e)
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
                    fileLabel.Foreground = WarningBrush;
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
                await widget.TryResizeWindowAsync(new Size(needW, needH));
                await widget.CenterWindowAsync();
            }
            catch
            {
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

    /// <summary>Sleek 16x16 rounded monochrome checkbox matching the desktop and web studio.</summary>
    internal sealed class ObsidianCheckBox : Grid
    {
        private static readonly SolidColorBrush BgChecked = new SolidColorBrush(Color.FromArgb(255, 244, 244, 245));
        private static readonly SolidColorBrush BgCheckedHover = new SolidColorBrush(Color.FromArgb(255, 228, 228, 234));
        private static readonly SolidColorBrush BgUnchecked = new SolidColorBrush(Color.FromArgb(255, 14, 14, 17));
        private static readonly SolidColorBrush BgUncheckedHover = new SolidColorBrush(Color.FromArgb(255, 24, 24, 28));
        private static readonly SolidColorBrush BorderUnchecked = new SolidColorBrush(Color.FromArgb(255, 62, 62, 70));
        private static readonly SolidColorBrush TickBrush = new SolidColorBrush(Color.FromArgb(255, 10, 10, 12));
        private static readonly SolidColorBrush LabelActive = new SolidColorBrush(Color.FromArgb(255, 244, 244, 245));
        private static readonly SolidColorBrush LabelMuted = new SolidColorBrush(Color.FromArgb(255, 154, 154, 164));
        private static readonly FontFamily UiFont = new FontFamily("Microsoft YaHei UI, Segoe UI Variable Text, Segoe UI");

        private readonly Border box;
        private readonly Polyline tick;
        private readonly TextBlock label;
        private bool isChecked;
        private bool hovered;

        public event EventHandler Click;

        public ObsidianCheckBox(string text)
        {
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
            MinHeight = 28;
            VerticalAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(this, text);

            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            row.VerticalAlignment = VerticalAlignment.Center;

            box = new Border();
            box.Width = 16;
            box.Height = 16;
            box.CornerRadius = new CornerRadius(4);
            box.BorderThickness = new Thickness(1);
            box.VerticalAlignment = VerticalAlignment.Center;

            tick = new Polyline();
            PointCollection pts = new PointCollection();
            pts.Add(new Point(3.2, 7.6));
            pts.Add(new Point(6.1, 10.6));
            pts.Add(new Point(11.0, 4.4));
            tick.Points = pts;
            tick.Stroke = TickBrush;
            tick.StrokeThickness = 1.9;
            tick.StrokeStartLineCap = PenLineCap.Round;
            tick.StrokeEndLineCap = PenLineCap.Round;
            tick.StrokeLineJoin = PenLineJoin.Round;
            tick.Width = 14;
            tick.Height = 14;
            tick.HorizontalAlignment = HorizontalAlignment.Center;
            tick.VerticalAlignment = VerticalAlignment.Center;
            tick.Visibility = Visibility.Collapsed;
            box.Child = tick;
            row.Children.Add(box);

            label = new TextBlock();
            label.Text = text;
            label.FontFamily = UiFont;
            label.FontSize = 12;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(label);

            Children.Add(row);
            PointerEntered += delegate { hovered = true; RefreshVisual(); };
            PointerExited += delegate { hovered = false; RefreshVisual(); };
            PointerPressed += delegate(object s, PointerRoutedEventArgs e)
            {
                isChecked = !isChecked;
                RefreshVisual();
                e.Handled = true;
                if (Click != null) Click(this, EventArgs.Empty);
            };
            RefreshVisual();
        }

        public bool? IsChecked
        {
            get { return isChecked; }
            set
            {
                isChecked = value == true;
                RefreshVisual();
            }
        }

        private void RefreshVisual()
        {
            if (isChecked)
            {
                box.Background = hovered ? BgCheckedHover : BgChecked;
                box.BorderBrush = box.Background;
                tick.Visibility = Visibility.Visible;
                label.Foreground = LabelActive;
            }
            else
            {
                box.Background = hovered ? BgUncheckedHover : BgUnchecked;
                box.BorderBrush = BorderUnchecked;
                tick.Visibility = Visibility.Collapsed;
                label.Foreground = hovered ? LabelActive : LabelMuted;
            }
        }
    }

    /// <summary>Minimal horizontal slider with a 12px circular porcelain knob (replaces chunky UWP pill thumb).</summary>
    internal sealed class ObsidianSlider : Grid
    {
        private static readonly SolidColorBrush RailBrush = new SolidColorBrush(Color.FromArgb(255, 62, 62, 70));
        private static readonly SolidColorBrush FillBrush = new SolidColorBrush(Color.FromArgb(255, 244, 244, 245));
        private static readonly SolidColorBrush RimBrush = new SolidColorBrush(Color.FromArgb(255, 10, 10, 12));

        private readonly Border rail;
        private readonly Border activeTrack;
        private readonly Ellipse thumb;
        private readonly Canvas trackCanvas;

        private double minimum;
        private double maximum = 100;
        private double currentValue = 100;
        private bool dragging;
        private bool hovered;

        public event EventHandler ValueChanged;

        public ObsidianSlider()
        {
            Height = 28;
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));

            trackCanvas = new Canvas();
            trackCanvas.VerticalAlignment = VerticalAlignment.Center;
            trackCanvas.Height = 28;

            rail = new Border();
            rail.Height = 2.5;
            rail.CornerRadius = new CornerRadius(1.25);
            rail.Background = RailBrush;
            trackCanvas.Children.Add(rail);

            activeTrack = new Border();
            activeTrack.Height = 2.5;
            activeTrack.CornerRadius = new CornerRadius(1.25);
            activeTrack.Background = FillBrush;
            trackCanvas.Children.Add(activeTrack);

            thumb = new Ellipse();
            thumb.Width = 12;
            thumb.Height = 12;
            thumb.Fill = FillBrush;
            thumb.Stroke = RimBrush;
            thumb.StrokeThickness = 1.5;
            trackCanvas.Children.Add(thumb);

            Children.Add(trackCanvas);

            SizeChanged += delegate { LayoutTrack(); };
            PointerEntered += delegate { hovered = true; LayoutTrack(); };
            PointerExited += delegate { hovered = false; LayoutTrack(); };
            PointerPressed += OnPointerDown;
            PointerMoved += OnPointerMove;
            PointerReleased += OnPointerUp;
            PointerCaptureLost += delegate { dragging = false; LayoutTrack(); };
        }

        public double Minimum
        {
            get { return minimum; }
            set { minimum = value; LayoutTrack(); }
        }

        public double Maximum
        {
            get { return maximum; }
            set { maximum = value; LayoutTrack(); }
        }

        public double Value
        {
            get { return currentValue; }
            set
            {
                double clamped = Math.Max(minimum, Math.Min(maximum, Math.Round(value)));
                if (Math.Abs(clamped - currentValue) < 0.001) return;
                currentValue = clamped;
                LayoutTrack();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        private void LayoutTrack()
        {
            double w = ActualWidth;
            if (w <= 16) return;
            double pad = 7;
            double span = w - pad * 2;
            double t = maximum > minimum ? (currentValue - minimum) / (maximum - minimum) : 0;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            double knobSize = (hovered || dragging) ? 14 : 12;
            double tx = pad + span * t;

            rail.Width = span;
            Canvas.SetLeft(rail, pad);
            Canvas.SetTop(rail, 14 - 1.25);

            activeTrack.Width = Math.Max(0, span * t);
            Canvas.SetLeft(activeTrack, pad);
            Canvas.SetTop(activeTrack, 14 - 1.25);

            thumb.Width = knobSize;
            thumb.Height = knobSize;
            Canvas.SetLeft(thumb, tx - knobSize / 2);
            Canvas.SetTop(thumb, 14 - knobSize / 2);
        }

        private void SetFromX(double x)
        {
            double pad = 7;
            double span = ActualWidth - pad * 2;
            if (span <= 0) return;
            double t = (x - pad) / span;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            Value = minimum + t * (maximum - minimum);
        }

        private void OnPointerDown(object sender, PointerRoutedEventArgs e)
        {
            dragging = true;
            CapturePointer(e.Pointer);
            SetFromX(e.GetCurrentPoint(this).Position.X);
            LayoutTrack();
            e.Handled = true;
        }

        private void OnPointerMove(object sender, PointerRoutedEventArgs e)
        {
            if (!dragging) return;
            SetFromX(e.GetCurrentPoint(this).Position.X);
            e.Handled = true;
        }

        private void OnPointerUp(object sender, PointerRoutedEventArgs e)
        {
            if (!dragging) return;
            dragging = false;
            ReleasePointerCapture(e.Pointer);
            LayoutTrack();
            e.Handled = true;
        }
    }
}
