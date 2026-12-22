using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace FreeCrosshair
{
    internal sealed class SettingsForm : Form
    {
        private const int WM_HOTKEY = 0x0312;
        private const int HotkeyId = 0x4348;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;
        private const uint VK_X = 0x58;
        private const int RX = 336;
        private const int RW = 536;

        private static readonly int ShowSettingsMessageId = (int)NativeMethods.RegisterWindowMessage("FreeCrosshair.ShowSettingsMessage");

        private readonly AppSettings settings = new AppSettings();

        private TextBox txtImage;
        private Label lblFileHint;
        private DarkSelect cmbMode;
        private CheckBox chkNearest;
        private Label lblModeHint;
        private DarkNumberInput nudWidth;
        private Label lblTimes;
        private DarkNumberInput nudHeight;
        private CheckBox chkKeepAspect;
        private Panel divider2;
        private Label lblPlacementHeader;
        private Label lblMonitor;
        private Label lblOpacityCaption;
        private DarkSelect cmbMonitor;
        private DarkSlider trkOpacity;
        private Label lblOpacity;
        private Label lblOffsetX;
        private Label lblOffsetY;
        private Label lblOffsetUnit;
        private DarkNumberInput nudOffsetX;
        private DarkNumberInput nudOffsetY;
        private CheckBox chkClickThrough;
        private CheckBox chkFlipX;
        private CheckBox chkFlipY;
        private DarkButton btnBrowse;
        private DarkButton btnToggle;
        private DarkButton btnReset;
        private Label lblFooter;
        private PreviewPanel preview;

        private OverlayForm overlay;
        private Timer refreshTimer;
        private Timer saveTimer;
        private ToolTip tips;
        private Icon appIcon;
        private bool ownsAppIcon;

        private Bitmap sourceBitmap;
        private int sourceVersion;
        private Bitmap overlayBitmap;
        private string overlayBitmapKey = "";
        private bool uiReady;
        private bool suppressEvents;
        private bool exiting;
        private bool hotkeyRegistered;
        private bool saveWarningShown;
        private bool renderErrorShown;
        private string fileHintDefault = "支持透明 PNG、JPG、BMP、GIF，或直接拖入窗口";

        public SettingsForm()
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = Theme.Body;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            ClientSize = new Size(900, 608);
            StartPosition = FormStartPosition.CenterScreen;
            Text = "自由准星 · FreeCrosshair";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            KeyPreview = true;

            AppSettings loaded = SettingsStore.Load();
            CopySettings(loaded, settings);

            BuildUi();
            LoadAppIcon();
            BuildOverlayAndTimers();
            tips = new ToolTip();
            tips.AutoPopDelay = 9000;
            tips.InitialDelay = 350;
            tips.ReshowDelay = 100;
            tips.SetToolTip(chkNearest, "缩放时使用最近邻采样，像素边缘更锐利。");
            tips.SetToolTip(chkClickThrough, "开启后鼠标点击穿过准星；关闭后可直接在屏幕上拖动。");
            tips.SetToolTip(chkKeepAspect, "锁定后修改宽或高，会按原图比例同步另一边。");
            tips.SetToolTip(trkOpacity, "准星不透明度，10% - 100%。");
            tips.SetToolTip(nudOffsetX, "相对显示器中心的水平偏移（物理像素）。");
            tips.SetToolTip(nudOffsetY, "相对显示器中心的垂直偏移（物理像素）。");
            tips.SetToolTip(cmbMonitor, "准星以此显示器中心为基准。");
            tips.SetToolTip(btnBrowse, "选择一张准星图片，默认大图标视图。");
            tips.SetToolTip(btnReset, "恢复默认尺寸、位置与显示选项，保留当前图片。");
        }

        private static void CopySettings(AppSettings from, AppSettings to)
        {
            to.ImagePath = from.ImagePath;
            to.Mode = from.Mode;
            to.CustomWidth = from.CustomWidth;
            to.CustomHeight = from.CustomHeight;
            to.KeepAspect = from.KeepAspect;
            to.LegacyPercent = from.LegacyPercent;
            to.OffsetX = from.OffsetX;
            to.OffsetY = from.OffsetY;
            to.MonitorDevice = from.MonitorDevice;
            to.Opacity = from.Opacity;
            to.ClickThrough = from.ClickThrough;
            to.Visible = from.Visible;
            to.FlipX = from.FlipX;
            to.FlipY = from.FlipY;
            to.NearestNeighbor = from.NearestNeighbor;
            to.TrayTipShown = from.TrayTipShown;
        }

        // ---------------------------------------------------------------- UI construction

        private void BuildUi()
        {
            SuspendLayout();

            BrandMark mark = new BrandMark();
            mark.Location = new Point(28, 22);
            mark.Size = new Size(28, 28);
            Controls.Add(mark);

            Label title = MakeLabel("自由准星", 64, 20, 140, 32, Theme.Title, Theme.Text);
            Controls.Add(title);

            Label headerRight = MakeLabel("Ctrl + Alt + X  切换显示", 660, 27, 212, 22, Theme.MonoSmall, Theme.Faint);
            headerRight.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(headerRight);

            Panel headerLine = new Panel();
            headerLine.Location = new Point(28, 66);
            headerLine.Size = new Size(844, 1);
            headerLine.BackColor = Theme.Border;
            Controls.Add(headerLine);

            preview = new PreviewPanel();
            preview.Location = new Point(28, 88);
            preview.Size = new Size(280, 492);
            preview.AllowDrop = true;
            preview.DragEnter += Form_DragEnter;
            preview.DragDrop += Form_DragDrop;
            Controls.Add(preview);

            // Section 1: Source Image
            AddSectionHeader("准星图片", 88);

            RoundedWell imageWell = new RoundedWell();
            imageWell.Location = new Point(RX, 118);
            imageWell.Size = new Size(424, 36);
            Controls.Add(imageWell);

            txtImage = new TextBox();
            txtImage.BorderStyle = BorderStyle.None;
            txtImage.BackColor = Theme.Input;
            txtImage.ForeColor = Theme.Text;
            txtImage.Font = Theme.MonoSmall;
            txtImage.ReadOnly = true;
            txtImage.TabStop = false;
            txtImage.ShortcutsEnabled = true;
            txtImage.AccessibleName = "当前准星图片路径";
            txtImage.Text = "";
            int txtH = Math.Max(18, txtImage.PreferredHeight + 2);
            txtImage.Location = new Point(12, Math.Max(4, (imageWell.Height - txtH) / 2));
            txtImage.Size = new Size(imageWell.Width - 24, txtH);
            txtImage.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            imageWell.Controls.Add(txtImage);
            imageWell.Resize += delegate
            {
                int h = Math.Max(18, txtImage.PreferredHeight + 2);
                txtImage.Height = h;
                txtImage.Top = Math.Max(4, (imageWell.Height - h) / 2);
                txtImage.Width = Math.Max(40, imageWell.Width - 24);
            };

            btnBrowse = MakeButton("选择图片", RX + 432, 118, 104, 36, DarkButtonVariant.Secondary);
            btnBrowse.Click += delegate { BrowseForImage(); };
            Controls.Add(btnBrowse);

            lblFileHint = MakeLabel(fileHintDefault, RX, 160, RW, 20, Theme.Small, Theme.Faint);
            Controls.Add(lblFileHint);

            Panel divider1 = MakeDivider(194);
            Controls.Add(divider1);

            // Section 2: Size & Rendering
            AddSectionHeader("尺寸与呈现", 214);

            Label lblMode = MakeLabel("模式", RX, 250, 54, 22, Theme.Body, Theme.Muted);
            lblMode.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblMode);

            cmbMode = new DarkSelect();
            cmbMode.Location = new Point(RX + 58, 244);
            cmbMode.Size = new Size(276, 32);
            cmbMode.AccessibleName = "尺寸模式";
            cmbMode.AddRange(new object[]
            {
                "原始尺寸（不缩放）",
                "自定义尺寸",
                "原版 100 × 100"
            });
            cmbMode.SelectedIndexChanged += Mode_SelectedIndexChanged;
            Controls.Add(cmbMode);

            chkNearest = MakeCheckBox("最近邻采样", RX + 358, 248, 178, 24);
            chkNearest.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkNearest);

            nudWidth = MakeNumeric(RX + 58, 288, 108, 1, Geometry.MaxDimension, 1, "CustomWidth");
            nudWidth.ValueChanged += CustomWidth_ValueChanged;
            Controls.Add(nudWidth);
            lblTimes = MakeLabel("×", RX + 170, 291, 20, 22, Theme.Body, Theme.Faint);
            lblTimes.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(lblTimes);
            nudHeight = MakeNumeric(RX + 194, 288, 108, 1, Geometry.MaxDimension, 1, "CustomHeight");
            nudHeight.ValueChanged += CustomHeight_ValueChanged;
            Controls.Add(nudHeight);
            chkKeepAspect = MakeCheckBox("锁定宽高比", RX + 320, 291, 160, 24);
            chkKeepAspect.CheckedChanged += KeepAspect_CheckedChanged;
            Controls.Add(chkKeepAspect);

            lblModeHint = MakeLabel("", RX + 58, 326, RW - 58, 20, Theme.Small, Theme.Faint);
            Controls.Add(lblModeHint);

            divider2 = MakeDivider(356);
            Controls.Add(divider2);

            // Section 3: Placement & Visibility
            lblPlacementHeader = MakeLabel("位置与显示", RX, 376, 260, 22, Theme.Section, Theme.Text);
            Controls.Add(lblPlacementHeader);

            lblMonitor = MakeLabel("显示器", RX, 412, 54, 22, Theme.Body, Theme.Muted);
            lblMonitor.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblMonitor);
            cmbMonitor = new DarkSelect();
            cmbMonitor.Location = new Point(RX + 58, 406);
            cmbMonitor.Size = new Size(256, 32);
            cmbMonitor.AccessibleName = "目标显示器";
            cmbMonitor.SelectedIndexChanged += SimpleControlChanged;
            Controls.Add(cmbMonitor);

            lblOpacityCaption = MakeLabel("不透明度", RX + 326, 412, 68, 22, Theme.Body, Theme.Muted);
            lblOpacityCaption.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblOpacityCaption);
            trkOpacity = new DarkSlider();
            trkOpacity.Location = new Point(RX + 398, 408);
            trkOpacity.Size = new Size(92, 28);
            trkOpacity.Minimum = 10;
            trkOpacity.Maximum = 100;
            trkOpacity.Value = 100;
            trkOpacity.AccessibleName = "不透明度百分比";
            trkOpacity.ValueChanged += Opacity_ValueChanged;
            Controls.Add(trkOpacity);
            lblOpacity = MakeLabel("100%", RX + 492, 412, 44, 22, Theme.MonoSmall, Theme.Text);
            lblOpacity.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(lblOpacity);

            lblOffsetX = MakeLabel("X 偏移", RX, 452, 54, 22, Theme.Body, Theme.Muted);
            lblOffsetX.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblOffsetX);
            nudOffsetX = MakeNumeric(RX + 58, 446, 108, -Geometry.MaxOffset, Geometry.MaxOffset, 1, "OffsetX");
            nudOffsetX.ValueChanged += Offset_ValueChanged;
            Controls.Add(nudOffsetX);
            lblOffsetY = MakeLabel("Y 偏移", RX + 186, 452, 54, 22, Theme.Body, Theme.Muted);
            lblOffsetY.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblOffsetY);
            nudOffsetY = MakeNumeric(RX + 244, 446, 108, -Geometry.MaxOffset, Geometry.MaxOffset, 1, "OffsetY");
            nudOffsetY.ValueChanged += Offset_ValueChanged;
            Controls.Add(nudOffsetY);
            lblOffsetUnit = MakeLabel("px · 相对中心", RX + 366, 452, 170, 22, Theme.Small, Theme.Faint);
            lblOffsetUnit.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblOffsetUnit);

            chkClickThrough = MakeCheckBox("鼠标穿透", RX + 58, 488, 128, 24);
            chkClickThrough.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkClickThrough);
            chkFlipX = MakeCheckBox("水平翻转", RX + 196, 488, 118, 24);
            chkFlipX.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkFlipX);
            chkFlipY = MakeCheckBox("垂直翻转", RX + 322, 488, 118, 24);
            chkFlipY.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkFlipY);

            Panel divider3 = MakeDivider(524);
            Controls.Add(divider3);

            btnToggle = MakeButton("隐藏准星", RX, 538, 396, 42, DarkButtonVariant.Primary);
            btnToggle.Font = Theme.Button;
            btnToggle.Click += delegate { ToggleCrosshair(); };
            Controls.Add(btnToggle);

            btnReset = MakeButton("重置", RX + 408, 538, 128, 42, DarkButtonVariant.Subtle);
            btnReset.Font = Theme.ButtonSmall;
            btnReset.Click += delegate { ResetDisplaySettings(); };
            Controls.Add(btnReset);

            lblFooter = MakeLabel("", RX, 586, RW, 18, Theme.Small, Theme.Faint);
            Controls.Add(lblFooter);

            AllowDrop = true;
            DragEnter += Form_DragEnter;
            DragDrop += Form_DragDrop;

            ResumeLayout(false);
        }

        private Panel MakeDivider(int y)
        {
            Panel divider = new Panel();
            divider.Location = new Point(RX, y);
            divider.Size = new Size(RW, 1);
            divider.BackColor = Theme.Border;
            return divider;
        }

        private Label MakeLabel(string text, int x, int y, int width, int height, Font font, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(x, y);
            label.Size = new Size(width, height);
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Theme.Background;
            label.AutoSize = false;
            label.UseMnemonic = false;
            return label;
        }

        private DarkButton MakeButton(string text, int x, int y, int width, int height, DarkButtonVariant variant)
        {
            DarkButton button = new DarkButton();
            button.Text = text;
            button.Variant = variant;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.TabStop = true;
            return button;
        }

        private CheckBox MakeCheckBox(string text, int x, int y, int width, int height)
        {
            DarkCheckBox box = new DarkCheckBox();
            box.Text = text;
            box.Location = new Point(x, y);
            box.Size = new Size(width, height);
            box.Font = Theme.Body;
            box.ForeColor = Theme.Text;
            box.BackColor = Theme.Background;
            box.UseMnemonic = false;
            return box;
        }

        private DarkNumberInput MakeNumeric(int x, int y, int width, int minimum, int maximum, int increment, string accessibleName)
        {
            DarkNumberInput nud = new DarkNumberInput();
            nud.Location = new Point(x, y);
            nud.Size = new Size(width, 30);
            nud.Minimum = minimum;
            nud.Maximum = maximum;
            nud.Increment = increment;
            nud.AccessibleName = accessibleName;
            return nud;
        }

        private void AddSectionHeader(string text, int y)
        {
            Label label = MakeLabel(text, RX, y, 260, 22, Theme.Section, Theme.Text);
            Controls.Add(label);
        }

        // ---------------------------------------------------------------- icon, tray, overlay

        private void LoadAppIcon()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream("FreeCrosshair.ico"))
                {
                    if (stream != null)
                    {
                        using (Icon temp = new Icon(stream))
                        {
                            appIcon = (Icon)temp.Clone();
                            ownsAppIcon = true;
                        }
                    }
                }
            }
            catch
            {
                appIcon = null;
            }
            if (appIcon == null)
            {
                appIcon = SystemIcons.Application;
                ownsAppIcon = false;
            }
            Icon = appIcon;
        }

        private void BuildOverlayAndTimers()
        {
            overlay = new OverlayForm();
            overlay.OffsetDragged += Overlay_OffsetDragged;
            overlay.DragEnded += delegate { SaveSettings(); };

            refreshTimer = new Timer();
            refreshTimer.Interval = 24;
            refreshTimer.Tick += delegate
            {
                refreshTimer.Stop();
                RefreshNow(true);
            };

            saveTimer = new Timer();
            saveTimer.Interval = 320;
            saveTimer.Tick += delegate
            {
                saveTimer.Stop();
                SaveSettings();
            };
        }

        // ---------------------------------------------------------------- settings <-> controls

        private void PopulateMonitors()
        {
            cmbMonitor.ClearItems();
            Screen[] screens = Screen.AllScreens;
            List<Screen> ordered = new List<Screen>();
            for (int i = 0; i < screens.Length; i++) if (screens[i].Primary) ordered.Add(screens[i]);
            for (int i = 0; i < screens.Length; i++) if (!screens[i].Primary) ordered.Add(screens[i]);
            for (int i = 0; i < ordered.Count; i++) cmbMonitor.Items.Add(new ScreenChoice(ordered[i]));
        }

        private void ApplySettingsToUi()
        {
            suppressEvents = true;
            try
            {
                if (cmbMonitor.Items.Count == 0) PopulateMonitors();
                cmbMode.SelectedIndex = ComboIndexFromMode(settings.Mode);

                nudWidth.Value = Geometry.Clamp(settings.CustomWidth, nudWidth.Minimum, nudWidth.Maximum);
                nudHeight.Value = Geometry.Clamp(settings.CustomHeight, nudHeight.Minimum, nudHeight.Maximum);
                chkKeepAspect.Checked = settings.KeepAspect;
                chkNearest.Checked = settings.NearestNeighbor;

                int opacity = Geometry.Clamp(settings.Opacity, trkOpacity.Minimum, trkOpacity.Maximum);
                trkOpacity.Value = opacity;
                lblOpacity.Text = opacity.ToString() + "%";

                nudOffsetX.Value = Geometry.Clamp(settings.OffsetX, nudOffsetX.Minimum, nudOffsetX.Maximum);
                nudOffsetY.Value = Geometry.Clamp(settings.OffsetY, nudOffsetY.Minimum, nudOffsetY.Maximum);

                chkClickThrough.Checked = settings.ClickThrough;
                chkFlipX.Checked = settings.FlipX;
                chkFlipY.Checked = settings.FlipY;
                ShowImagePath(settings.ImagePath ?? "");

                int monitorIndex = -1;
                for (int i = 0; i < cmbMonitor.Items.Count; i++)
                {
                    ScreenChoice choice = cmbMonitor.Items[i] as ScreenChoice;
                    if (choice != null && string.Equals(choice.Screen.DeviceName, settings.MonitorDevice, StringComparison.OrdinalIgnoreCase))
                    {
                        monitorIndex = i;
                        break;
                    }
                }
                if (monitorIndex < 0)
                {
                    monitorIndex = 0;
                    for (int i = 0; i < cmbMonitor.Items.Count; i++)
                    {
                        ScreenChoice choice = cmbMonitor.Items[i] as ScreenChoice;
                        if (choice != null && choice.Screen.Primary) { monitorIndex = i; break; }
                    }
                }
                if (monitorIndex >= 0)
                {
                    cmbMonitor.SelectedIndex = monitorIndex;
                    ScreenChoice selected = cmbMonitor.Items[monitorIndex] as ScreenChoice;
                    if (selected != null) settings.MonitorDevice = selected.Screen.DeviceName;
                }
            }
            finally
            {
                suppressEvents = false;
            }
        }

        private void ReadUiToSettings()
        {
            settings.Mode = ModeFromComboIndex(cmbMode.SelectedIndex);
            settings.CustomWidth = nudWidth.Value;
            settings.CustomHeight = nudHeight.Value;
            settings.KeepAspect = chkKeepAspect.Checked;
            settings.Opacity = trkOpacity.Value;
            settings.OffsetX = nudOffsetX.Value;
            settings.OffsetY = nudOffsetY.Value;
            settings.ClickThrough = chkClickThrough.Checked;
            settings.FlipX = chkFlipX.Checked;
            settings.FlipY = chkFlipY.Checked;
            settings.NearestNeighbor = chkNearest.Checked;
            ScreenChoice choice = cmbMonitor.SelectedItem as ScreenChoice;
            if (choice != null) settings.MonitorDevice = choice.Screen.DeviceName;
        }

        private void ShowImagePath(string path)
        {
            txtImage.Text = path ?? "";
            if (txtImage.IsHandleCreated)
            {
                txtImage.SelectionStart = txtImage.TextLength;
                txtImage.SelectionLength = 0;
            }
        }

        private void UpdateOptionControls()
        {
            SizeMode mode = ModeFromComboIndex(cmbMode.SelectedIndex);
            bool custom = mode == SizeMode.Custom;

            nudWidth.Visible = custom;
            lblTimes.Visible = custom;
            nudHeight.Visible = custom;
            chkKeepAspect.Visible = custom;

            switch (mode)
            {
                case SizeMode.Custom:
                    lblModeHint.Text = "自定义像素尺寸；锁定比例后修改单边自动同步。";
                    break;
                case SizeMode.Legacy100:
                    lblModeHint.Text = "复刻 CustomCrosshair 原版 100 × 100 强制缩放。";
                    break;
                default:
                    lblModeHint.Text = "1 图片像素 = 1 物理像素，不重采样。";
                    break;
            }

            // Collapse the dead vertical gap when custom W x H inputs are hidden
            if (custom)
            {
                lblModeHint.Top = 326;
                divider2.Top = 358;
                lblPlacementHeader.Top = 378;
                cmbMonitor.Top = 408;
                lblMonitor.Top = 414;
                lblOpacityCaption.Top = 414;
                trkOpacity.Top = 410;
                lblOpacity.Top = 414;
                nudOffsetX.Top = 448;
                lblOffsetX.Top = 454;
                nudOffsetY.Top = 448;
                lblOffsetY.Top = 454;
                lblOffsetUnit.Top = 454;
                chkClickThrough.Top = 488;
                chkFlipX.Top = 488;
                chkFlipY.Top = 488;
            }
            else
            {
                lblModeHint.Top = 286;
                divider2.Top = 326;
                lblPlacementHeader.Top = 348;
                cmbMonitor.Top = 382;
                lblMonitor.Top = 388;
                lblOpacityCaption.Top = 388;
                trkOpacity.Top = 384;
                lblOpacity.Top = 388;
                nudOffsetX.Top = 424;
                lblOffsetX.Top = 430;
                nudOffsetY.Top = 424;
                lblOffsetY.Top = 430;
                lblOffsetUnit.Top = 430;
                chkClickThrough.Top = 466;
                chkFlipX.Top = 466;
                chkFlipY.Top = 466;
            }

            chkNearest.Enabled = mode != SizeMode.Native;
            chkNearest.Invalidate();
        }

        private static SizeMode ModeFromComboIndex(int index)
        {
            if (index == 1) return SizeMode.Custom;
            if (index == 2) return SizeMode.Legacy100;
            return SizeMode.Native;
        }

        private static int ComboIndexFromMode(SizeMode mode)
        {
            if (mode == SizeMode.Custom) return 1;
            if (mode == SizeMode.Legacy100) return 2;
            return 0;
        }

        private void UpdateVisibilityUi()
        {
            bool hasImage = sourceBitmap != null;
            btnToggle.Enabled = hasImage;
            if (hasImage)
            {
                btnToggle.Text = settings.Visible ? "隐藏准星  ·  Ctrl + Alt + X" : "显示准星  ·  Ctrl + Alt + X";
                btnToggle.Variant = DarkButtonVariant.Primary;
            }
            else
            {
                btnToggle.Text = "请先选择图片";
                btnToggle.Variant = DarkButtonVariant.Subtle;
            }
        }

        private void UpdateFooter()
        {
            if (hotkeyRegistered)
            {
                lblFooter.ForeColor = Theme.Faint;
                lblFooter.Text = "";
            }
            else
            {
                lblFooter.ForeColor = Theme.Warning;
                lblFooter.Text = "全局快捷键 Ctrl + Alt + X 已被占用，可从任务栏切回。";
            }
        }

        // ---------------------------------------------------------------- lifecycle

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWindowChrome();
            TryRegisterHotkey();
            UpdateFooter();
        }

        private void ApplyWindowChrome()
        {
            if (!IsHandleCreated) return;
            try
            {
                int enabled = 1;
                NativeMethods.DwmSetWindowAttribute(Handle, 20, ref enabled, 4);
                int caption = ToColorRef(Theme.Background);
                NativeMethods.DwmSetWindowAttribute(Handle, 35, ref caption, 4);
                int captionText = ToColorRef(Theme.Text);
                NativeMethods.DwmSetWindowAttribute(Handle, 36, ref captionText, 4);
                NativeMethods.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
                    | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
            }
            catch
            {
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (hotkeyRegistered)
            {
                try { NativeMethods.UnregisterHotKey(Handle, HotkeyId); } catch { }
                hotkeyRegistered = false;
            }
            base.OnHandleDestroyed(e);
        }

        private static int ToColorRef(Color c)
        {
            return c.R | (c.G << 8) | (c.B << 16);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplySettingsToUi();
            LoadImageFromSettingsAtStartup();
            UpdateOptionControls();
            UpdateVisibilityUi();
            uiReady = true;
            RefreshNow(true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyWindowChrome();
            if (sourceBitmap == null) btnBrowse.Focus();
            else btnToggle.Focus();
        }

        private void LoadImageFromSettingsAtStartup()
        {
            lblFileHint.ForeColor = Theme.Faint;
            lblFileHint.Text = fileHintDefault;
            if (string.IsNullOrEmpty(settings.ImagePath)) return;
            try
            {
                Bitmap loaded = ImageRenderer.LoadBitmap(settings.ImagePath);
                sourceBitmap = loaded;
                sourceVersion++;
                ApplyLegacyPercentMigration();
                ShowImagePath(settings.ImagePath);
            }
            catch
            {
                string previous = settings.ImagePath;
                settings.ImagePath = "";
                ShowImagePath("");
                lblFileHint.ForeColor = Theme.Warning;
                lblFileHint.Text = "无法读取上次图片：" + Path.GetFileName(previous);
            }
        }

        private void ApplyLegacyPercentMigration()
        {
            if (settings.LegacyPercent <= 0 || sourceBitmap == null) return;
            Geometry.ApplyLegacyPercent(settings, sourceBitmap.Size);
            ApplySettingsToUi();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting)
            {
                exiting = true;
                if (refreshTimer != null && refreshTimer.Enabled)
                {
                    refreshTimer.Stop();
                    RefreshNow(false);
                }
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            exiting = true;
            try
            {
                if (refreshTimer != null)
                {
                    bool pending = refreshTimer.Enabled;
                    refreshTimer.Stop();
                    if (pending) RefreshNow(true);
                }
                SaveSettings();
            }
            catch
            {
            }

            if (hotkeyRegistered)
            {
                try { NativeMethods.UnregisterHotKey(Handle, HotkeyId); } catch { }
                hotkeyRegistered = false;
            }
            if (overlay != null)
            {
                overlay.Hide();
                overlay.Dispose();
                overlay = null;
            }
            if (refreshTimer != null) refreshTimer.Dispose();
            if (saveTimer != null) saveTimer.Dispose();
            if (tips != null) tips.Dispose();
            if (overlayBitmap != null)
            {
                overlayBitmap.Dispose();
                overlayBitmap = null;
            }
            if (sourceBitmap != null)
            {
                sourceBitmap.Dispose();
                sourceBitmap = null;
            }
            if (ownsAppIcon && appIcon != null)
            {
                appIcon.Dispose();
                appIcon = null;
            }
            base.OnFormClosed(e);
        }

        private void TryRegisterHotkey()
        {
            if (hotkeyRegistered || !IsHandleCreated) return;
            try
            {
                hotkeyRegistered = NativeMethods.RegisterHotKey(Handle, HotkeyId, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_X);
                if (!hotkeyRegistered)
                    hotkeyRegistered = NativeMethods.RegisterHotKey(Handle, HotkeyId, MOD_CONTROL | MOD_ALT, VK_X);
            }
            catch
            {
                hotkeyRegistered = false;
            }
            if (lblFooter != null) UpdateFooter();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                ToggleCrosshair();
                return;
            }
            if (ShowSettingsMessageId != 0 && m.Msg == ShowSettingsMessageId)
            {
                RestoreFromTaskbar();
                return;
            }
            base.WndProc(ref m);
        }

        private void Form_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void Form_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null || files.Length == 0) return;
                if (!IsSupportedImagePath(files[0]))
                {
                    MessageBox.Show(this, "仅支持 PNG、JPG、JPEG、BMP、GIF、TIF/TIFF 图片。", "无法使用这个文件", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                TryLoadImageFile(files[0]);
            }
            catch
            {
            }
        }

        private static bool IsSupportedImagePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp"
                || ext == ".gif" || ext == ".tif" || ext == ".tiff";
        }

        // ---------------------------------------------------------------- event handlers

        private void Mode_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!uiReady || suppressEvents) return;
            ReadUiToSettings();
            UpdateOptionControls();
            ScheduleRefresh();
        }

        private void CustomWidth_ValueChanged(object sender, EventArgs e)
        {
            if (!uiReady || suppressEvents) return;
            ReadUiToSettings();
            if (settings.KeepAspect && sourceBitmap != null)
            {
                Geometry.SyncCustomAspect(settings, sourceBitmap.Size, true);
                if (nudHeight.Value != settings.CustomHeight && settings.CustomHeight >= nudHeight.Minimum && settings.CustomHeight <= nudHeight.Maximum)
                {
                    suppressEvents = true;
                    nudHeight.Value = settings.CustomHeight;
                    suppressEvents = false;
                }
            }
            ScheduleRefresh();
        }

        private void CustomHeight_ValueChanged(object sender, EventArgs e)
        {
            if (!uiReady || suppressEvents) return;
            ReadUiToSettings();
            if (settings.KeepAspect && sourceBitmap != null)
            {
                Geometry.SyncCustomAspect(settings, sourceBitmap.Size, false);
                if (nudWidth.Value != settings.CustomWidth && settings.CustomWidth >= nudWidth.Minimum && settings.CustomWidth <= nudWidth.Maximum)
                {
                    suppressEvents = true;
                    nudWidth.Value = settings.CustomWidth;
                    suppressEvents = false;
                }
            }
            ScheduleRefresh();
        }

        private void KeepAspect_CheckedChanged(object sender, EventArgs e)
        {
            if (!uiReady || suppressEvents) return;
            ReadUiToSettings();
            if (settings.KeepAspect && sourceBitmap != null)
            {
                Geometry.SyncCustomAspect(settings, sourceBitmap.Size, true);
                suppressEvents = true;
                if (settings.CustomHeight >= nudHeight.Minimum && settings.CustomHeight <= nudHeight.Maximum)
                    nudHeight.Value = settings.CustomHeight;
                suppressEvents = false;
            }
            ScheduleRefresh();
        }

        private void SimpleControlChanged(object sender, EventArgs e)
        {
            if (!uiReady || suppressEvents) return;
            ReadUiToSettings();
            ScheduleRefresh();
        }

        private void Opacity_ValueChanged(object sender, EventArgs e)
        {
            lblOpacity.Text = trkOpacity.Value.ToString() + "%";
            if (!uiReady || suppressEvents) return;
            ReadUiToSettings();
            ScheduleRefresh();
        }

        private void Offset_ValueChanged(object sender, EventArgs e)
        {
            if (!uiReady || suppressEvents) return;
            ReadUiToSettings();
            ScheduleRefresh();
        }

        private void Overlay_OffsetDragged(int x, int y)
        {
            if (!uiReady) return;
            suppressEvents = true;
            try
            {
                nudOffsetX.Value = Geometry.Clamp(x, nudOffsetX.Minimum, nudOffsetX.Maximum);
                nudOffsetY.Value = Geometry.Clamp(y, nudOffsetY.Minimum, nudOffsetY.Maximum);
            }
            finally
            {
                suppressEvents = false;
            }
            ReadUiToSettings();
            RefreshRendering();
            UpdatePreview();
            ScheduleSave();
        }

        // ---------------------------------------------------------------- actions

        private void BrowseForImage()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择准星图片";
                dialog.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|透明 PNG|*.png|所有文件|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                dialog.RestoreDirectory = true;
                if (!string.IsNullOrEmpty(settings.ImagePath) && File.Exists(settings.ImagePath))
                    dialog.InitialDirectory = Path.GetDirectoryName(settings.ImagePath);

                using (new FileDialogViewAutomation(NativeMethods.GetCurrentThreadId()))
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                        TryLoadImageFile(dialog.FileName);
                }
            }
        }

        private bool TryLoadImageFile(string path)
        {
            Bitmap loaded;
            try
            {
                loaded = ImageRenderer.LoadBitmap(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开这张图片。\r\n\r\n" + ex.Message, "图片读取失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (sourceBitmap != null) sourceBitmap.Dispose();
            sourceBitmap = loaded;
            sourceVersion++;
            settings.ImagePath = path;
            settings.CustomWidth = loaded.Width;
            settings.CustomHeight = loaded.Height;
            settings.LegacyPercent = 0;
            settings.Visible = true;

            suppressEvents = true;
            try
            {
                nudWidth.Value = Geometry.Clamp(loaded.Width, nudWidth.Minimum, nudWidth.Maximum);
                nudHeight.Value = Geometry.Clamp(loaded.Height, nudHeight.Minimum, nudHeight.Maximum);
                ShowImagePath(path);
                lblFileHint.ForeColor = Theme.Faint;
                lblFileHint.Text = fileHintDefault;
            }
            finally
            {
                suppressEvents = false;
            }

            ReadUiToSettings();
            UpdateOptionControls();
            UpdateVisibilityUi();
            RefreshNow(false);
            SaveSettings();
            return true;
        }

        private void ToggleCrosshair()
        {
            if (!uiReady || sourceBitmap == null) return;
            if (refreshTimer.Enabled)
            {
                refreshTimer.Stop();
                RefreshNow(false);
            }
            settings.Visible = !settings.Visible;
            UpdateVisibilityUi();
            RenderOverlayNow();
            UpdatePreview();
            SaveSettings();
        }

        private void ResetDisplaySettings()
        {
            if (!uiReady) return;
            suppressEvents = true;
            try
            {
                settings.Mode = SizeMode.Native;
                settings.LegacyPercent = 0;
                settings.KeepAspect = true;
                if (sourceBitmap != null)
                {
                    settings.CustomWidth = sourceBitmap.Width;
                    settings.CustomHeight = sourceBitmap.Height;
                }
                else
                {
                    settings.CustomWidth = 100;
                    settings.CustomHeight = 100;
                }
                settings.OffsetX = 0;
                settings.OffsetY = 0;
                settings.Opacity = 100;
                settings.ClickThrough = true;
                settings.FlipX = false;
                settings.FlipY = false;
                settings.NearestNeighbor = false;
                settings.MonitorDevice = Screen.PrimaryScreen.DeviceName;
            }
            finally
            {
                suppressEvents = false;
            }
            ApplySettingsToUi();
            UpdateOptionControls();
            RefreshNow(true);
        }

        private void RestoreFromTaskbar()
        {
            if (exiting) return;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        // ---------------------------------------------------------------- rendering

        private void ScheduleRefresh()
        {
            if (!uiReady) return;
            refreshTimer.Stop();
            refreshTimer.Start();
        }

        private void ScheduleSave()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        private void RefreshNow(bool persist)
        {
            if (!uiReady) return;
            refreshTimer.Stop();
            ReadUiToSettings();
            RefreshRendering();
            UpdatePreview();
            if (persist) SaveSettings();
        }

        private void RefreshRendering()
        {
            if (sourceBitmap == null)
            {
                if (overlay.Visible) overlay.Hide();
                return;
            }
            if (!settings.Visible)
            {
                if (overlay.Visible) overlay.Hide();
                return;
            }
            RenderOverlayNow();
        }

        private void RenderOverlayNow()
        {
            if (sourceBitmap == null || !settings.Visible) return;
            Size output = Geometry.ComputeOutputSize(sourceBitmap.Size, settings);
            if (output.Width < 1 || output.Height < 1) return;

            string key = string.Format("{0}|{1}|{2}|{3}|{4}|{5}", sourceVersion, output.Width, output.Height, settings.FlipX ? 1 : 0, settings.FlipY ? 1 : 0, settings.NearestNeighbor ? 1 : 0);
            if (overlayBitmap == null || key != overlayBitmapKey)
            {
                Bitmap fresh;
                try
                {
                    fresh = ImageRenderer.CreateDisplayBitmap(sourceBitmap, settings, out output);
                }
                catch (Exception ex)
                {
                    ReportRenderError(ex);
                    return;
                }
                if (overlayBitmap != null) overlayBitmap.Dispose();
                overlayBitmap = fresh;
                overlayBitmapKey = key;
            }

            Screen screen = ScreenChoice.Find(settings.MonitorDevice);
            Rectangle area = screen.Bounds;
            int left = area.Left + (area.Width - output.Width) / 2 + settings.OffsetX;
            int top = area.Top + (area.Height - output.Height) / 2 + settings.OffsetY;
            try
            {
                overlay.Display(overlayBitmap, new Point(left, top), output, new Point(settings.OffsetX, settings.OffsetY), settings.Opacity, settings.ClickThrough);
            }
            catch (Exception ex)
            {
                ReportRenderError(ex);
            }
        }

        private void UpdatePreview()
        {
            if (sourceBitmap == null)
            {
                preview.SetState(null, settings, Size.Empty, false);
                return;
            }
            Size output = Geometry.ComputeOutputSize(sourceBitmap.Size, settings);
            preview.SetState(sourceBitmap, settings, output, true);
        }

        private void ReportRenderError(Exception ex)
        {
            try { if (overlay.Visible) overlay.Hide(); } catch { }
            if (!renderErrorShown)
            {
                renderErrorShown = true;
                MessageBox.Show(this, "准星暂时无法绘制：\r\n\r\n" + ex.Message, "自由准星", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveSettings()
        {
            if (!uiReady) return;
            saveTimer.Stop();
            bool ok = SettingsStore.Save(settings);
            if (!ok && !saveWarningShown)
            {
                saveWarningShown = true;
                lblFooter.ForeColor = Theme.Warning;
                lblFooter.Text = "设置保存失败：无法写入 " + SettingsStore.GetDataDirectory();
            }
            else if (ok && saveWarningShown)
            {
                saveWarningShown = false;
                UpdateFooter();
            }
        }
    }

    internal sealed class RoundedWell : Panel
    {
        public RoundedWell()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(Theme.Background))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
            float scale = g.DpiX / 96f;
            if (scale <= 0f) scale = 1f;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Ui.RoundedRect(rect, 6f * scale))
            using (SolidBrush fill = new SolidBrush(Theme.Input))
            using (Pen border = new Pen(Theme.Border, Math.Max(1f, scale)))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
        }
    }

    internal sealed class BrandMark : Control
    {
        public BrandMark()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Background;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            AppIconFactory.DrawMark(e.Graphics, new RectangleF(2f, 2f, Width - 4f, Height - 4f), Theme.Accent, Theme.Accent);
        }
    }

    internal sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Theme.BorderStrong; } }
        public override Color MenuItemBorder { get { return Theme.SurfaceHover; } }
        public override Color MenuItemSelected { get { return Theme.SurfaceHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.SurfaceHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.SurfaceHover; } }
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Surface; } }
    }
}
