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
        private const int RX = 328;
        private const int RW = 548;

        private static readonly int ShowSettingsMessageId = (int)NativeMethods.RegisterWindowMessage("FreeCrosshair.ShowSettingsMessage");

        private readonly AppSettings settings = new AppSettings();

        private TextBox txtImage;
        private Label lblFileHint;
        private ComboBox cmbMode;
        private CheckBox chkNearest;
        private Label lblModeHint;
        private NumericUpDown nudWidth;
        private Label lblTimes;
        private NumericUpDown nudHeight;
        private CheckBox chkKeepAspect;
        private ComboBox cmbMonitor;
        private TrackBar trkOpacity;
        private Label lblOpacity;
        private NumericUpDown nudOffsetX;
        private NumericUpDown nudOffsetY;
        private CheckBox chkClickThrough;
        private CheckBox chkFlipX;
        private CheckBox chkFlipY;
        private Button btnBrowse;
        private Button btnToggle;
        private Button btnReset;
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
        private string fileHintDefault = "支持透明 PNG、JPG、BMP、GIF · 也可以把图片直接拖进窗口";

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
            tips.SetToolTip(chkNearest, "缩放时使用最近邻采样，像素边缘更硬、更清晰，适合像素画准星。");
            tips.SetToolTip(chkClickThrough, "开启后鼠标点击会穿过准星。关闭后可直接拖动准星调整位置。");
            tips.SetToolTip(chkKeepAspect, "锁定后修改宽或高，会按原图比例自动更新另一边。");
            tips.SetToolTip(trkOpacity, "整个准星的透明度，10% - 100%。");
            tips.SetToolTip(nudOffsetX, "相对所选显示器中心的水平偏移，单位为真实屏幕像素。");
            tips.SetToolTip(nudOffsetY, "相对所选显示器中心的垂直偏移，单位为真实屏幕像素。");
            tips.SetToolTip(cmbMonitor, "准星以这台显示器的中心为基准。");
            tips.SetToolTip(btnBrowse, "选择一张 PNG、JPG、BMP 或 GIF 图片；对话框默认用大图标缩略图视图。");
            tips.SetToolTip(btnReset, "将尺寸、位置、透明度等显示调整恢复默认，不清除当前图片。");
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
            mark.Location = new Point(24, 18);
            mark.Size = new Size(36, 36);
            Controls.Add(mark);

            Label title = MakeLabel("自由准星", 70, 7, 280, 44, Theme.Title, Theme.Text);
            Controls.Add(title);
            Label subtitle = MakeLabel("CustomCrosshair 的独立替代品 · 图片准星，尺寸由你决定", 71, 48, 470, 24, Theme.Small, Theme.Muted);
            Controls.Add(subtitle);

            Label headerRight = MakeLabel("Ctrl + Alt + X  显示 / 隐藏\r\n关闭窗口即退出 · 最小化后留在任务栏", 570, 20, 306, 44, Theme.Small, Theme.Faint);
            headerRight.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(headerRight);

            preview = new PreviewPanel();
            preview.Location = new Point(24, 86);
            preview.Size = new Size(286, 508);
            preview.AllowDrop = true;
            preview.DragEnter += Form_DragEnter;
            preview.DragDrop += Form_DragDrop;
            Controls.Add(preview);

            Label lblImage = MakeLabel("准星图片", RX, 82, 220, 22, Theme.BodyBold, Theme.Text);
            Controls.Add(lblImage);

            Panel imageWell = new Panel();
            imageWell.Location = new Point(RX, 106);
            imageWell.Size = new Size(432, 32);
            imageWell.BackColor = Theme.Input;
            imageWell.BorderStyle = BorderStyle.FixedSingle;
            imageWell.Padding = new Padding(0);
            Controls.Add(imageWell);

            txtImage = new TextBox();
            txtImage.Location = new Point(8, 6);
            txtImage.Size = new Size(416, 22);
            txtImage.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            txtImage.BorderStyle = BorderStyle.None;
            txtImage.BackColor = Theme.Input;
            txtImage.ForeColor = Color.FromArgb(201, 214, 226);
            txtImage.Font = Theme.Body;
            txtImage.ReadOnly = true;
            txtImage.TabStop = false;
            txtImage.ShortcutsEnabled = true;
            txtImage.AccessibleName = "当前准星图片路径";
            txtImage.Text = "";
            imageWell.Controls.Add(txtImage);

            btnBrowse = MakeButton("选择图片…", RX + 440, 106, 108, 32);
            btnBrowse.Click += delegate { BrowseForImage(); };
            Controls.Add(btnBrowse);

            lblFileHint = MakeLabel(fileHintDefault, RX, 143, RW, 20, Theme.Small, Theme.Muted);
            Controls.Add(lblFileHint);

            AddSectionHeader("尺寸与呈现", 176);
            Label lblMode = MakeLabel("尺寸模式", RX, 212, 72, 24, Theme.Body, Theme.Muted);
            Controls.Add(lblMode);

            cmbMode = new ComboBox();
            cmbMode.Location = new Point(RX + 76, 208);
            cmbMode.Size = new Size(264, 32);
            cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMode.FlatStyle = FlatStyle.Flat;
            cmbMode.DrawMode = DrawMode.OwnerDrawFixed;
            cmbMode.ItemHeight = 24;
            cmbMode.BackColor = Theme.Input;
            cmbMode.ForeColor = Theme.Text;
            cmbMode.Font = Theme.Body;
            cmbMode.AccessibleName = "尺寸模式";
            cmbMode.Items.AddRange(new object[]
            {
                "原始尺寸（不缩放）",
                "自定义尺寸",
                "原版 100 × 100（强制缩放）"
            });
            cmbMode.DrawItem += DarkCombo_DrawItem;
            cmbMode.SelectedIndexChanged += Mode_SelectedIndexChanged;
            Controls.Add(cmbMode);

            chkNearest = MakeCheckBox("像素风采样（最近邻）", RX + 352, 212, 196, 26);
            chkNearest.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkNearest);

            nudWidth = MakeNumeric(RX + 76, 247, 88, 1, Geometry.MaxDimension, 1, "CustomWidth");
            nudWidth.ValueChanged += CustomWidth_ValueChanged;
            Controls.Add(nudWidth);
            lblTimes = MakeLabel("×", RX + 170, 250, 22, 22, Theme.Body, Theme.Muted);
            lblTimes.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(lblTimes);
            nudHeight = MakeNumeric(RX + 196, 247, 88, 1, Geometry.MaxDimension, 1, "CustomHeight");
            nudHeight.ValueChanged += CustomHeight_ValueChanged;
            Controls.Add(nudHeight);
            chkKeepAspect = MakeCheckBox("锁定宽高比", RX + 298, 249, 190, 26);
            chkKeepAspect.CheckedChanged += KeepAspect_CheckedChanged;
            Controls.Add(chkKeepAspect);

            lblModeHint = MakeLabel("", RX + 76, 282, RW - 76, 19, Theme.Small, Theme.Muted);
            Controls.Add(lblModeHint);

            Panel divider1 = new Panel();
            divider1.Location = new Point(RX, 306);
            divider1.Size = new Size(RW, 1);
            divider1.BackColor = Theme.Border;
            Controls.Add(divider1);

            AddSectionHeader("位置与可见性", 318);

            Label lblMonitor = MakeLabel("显示器", RX, 350, 72, 22, Theme.Body, Theme.Muted);
            Controls.Add(lblMonitor);
            cmbMonitor = new ComboBox();
            cmbMonitor.Location = new Point(RX + 76, 346);
            cmbMonitor.Size = new Size(210, 32);
            cmbMonitor.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMonitor.FlatStyle = FlatStyle.Flat;
            cmbMonitor.DrawMode = DrawMode.OwnerDrawFixed;
            cmbMonitor.ItemHeight = 24;
            cmbMonitor.BackColor = Theme.Input;
            cmbMonitor.ForeColor = Theme.Text;
            cmbMonitor.Font = Theme.Body;
            cmbMonitor.AccessibleName = "目标显示器";
            cmbMonitor.DrawItem += DarkCombo_DrawItem;
            cmbMonitor.SelectedIndexChanged += SimpleControlChanged;
            Controls.Add(cmbMonitor);

            Label lblOpacityCaption = MakeLabel("不透明度", RX + 294, 350, 68, 22, Theme.Body, Theme.Muted);
            Controls.Add(lblOpacityCaption);
            trkOpacity = new TrackBar();
            trkOpacity.Location = new Point(RX + 362, 343);
            trkOpacity.Size = new Size(128, 38);
            trkOpacity.Minimum = 10;
            trkOpacity.Maximum = 100;
            trkOpacity.Value = 100;
            trkOpacity.TickFrequency = 10;
            trkOpacity.TickStyle = TickStyle.None;
            trkOpacity.SmallChange = 5;
            trkOpacity.LargeChange = 10;
            trkOpacity.AutoSize = false;
            trkOpacity.BackColor = Theme.Background;
            trkOpacity.AccessibleName = "不透明度百分比";
            trkOpacity.ValueChanged += Opacity_ValueChanged;
            Controls.Add(trkOpacity);
            lblOpacity = MakeLabel("100%", RX + 494, 350, 54, 22, Theme.BodyBold, Theme.Accent);
            lblOpacity.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(lblOpacity);

            Label lblOffsetX = MakeLabel("水平偏移", RX, 388, 72, 22, Theme.Body, Theme.Muted);
            Controls.Add(lblOffsetX);
            nudOffsetX = MakeNumeric(RX + 76, 384, 90, -Geometry.MaxOffset, Geometry.MaxOffset, 1, "OffsetX");
            nudOffsetX.ValueChanged += Offset_ValueChanged;
            Controls.Add(nudOffsetX);
            Label lblOffsetY = MakeLabel("垂直偏移", RX + 184, 388, 72, 22, Theme.Body, Theme.Muted);
            Controls.Add(lblOffsetY);
            nudOffsetY = MakeNumeric(RX + 260, 384, 90, -Geometry.MaxOffset, Geometry.MaxOffset, 1, "OffsetY");
            nudOffsetY.ValueChanged += Offset_ValueChanged;
            Controls.Add(nudOffsetY);
            Label lblOffsetUnit = MakeLabel("px · 相对屏幕中心", RX + 360, 388, 188, 22, Theme.Small, Theme.Faint);
            Controls.Add(lblOffsetUnit);

            chkClickThrough = MakeCheckBox("鼠标穿透（不挡鼠标点击）", RX, 424, 262, 26);
            chkClickThrough.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkClickThrough);
            chkFlipX = MakeCheckBox("水平翻转", RX + 278, 424, 100, 26);
            chkFlipX.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkFlipX);
            chkFlipY = MakeCheckBox("垂直翻转", RX + 384, 424, 100, 26);
            chkFlipY.CheckedChanged += SimpleControlChanged;
            Controls.Add(chkFlipY);

            Label lblPositionHint = MakeLabel("偏移按真实屏幕像素计。关闭“鼠标穿透”后，还可直接在屏幕上拖动准星。", RX, 458, RW, 34, Theme.Small, Theme.Muted);
            Controls.Add(lblPositionHint);

            Panel divider2 = new Panel();
            divider2.Location = new Point(RX, 498);
            divider2.Size = new Size(RW, 1);
            divider2.BackColor = Theme.Border;
            Controls.Add(divider2);

            btnToggle = MakeButton("隐藏准星  ·  Ctrl + Alt + X", RX, 512, 368, 44);
            Ui.StylePrimaryButton(btnToggle);
            btnToggle.Font = Theme.Button;
            btnToggle.Click += delegate { ToggleCrosshair(); };
            Controls.Add(btnToggle);

            btnReset = MakeButton("重置调整", RX + 384, 512, 156, 44);
            btnReset.Click += delegate { ResetDisplaySettings(); };
            Controls.Add(btnReset);

            lblFooter = MakeLabel("", RX, 568, RW, 24, Theme.Small, Theme.Faint);
            Controls.Add(lblFooter);

            AllowDrop = true;
            DragEnter += Form_DragEnter;
            DragDrop += Form_DragDrop;

            ResumeLayout(false);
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

        private Button MakeButton(string text, int x, int y, int width, int height)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.TabStop = true;
            Ui.StyleSecondaryButton(button);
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

        private NumericUpDown MakeNumeric(int x, int y, int width, int minimum, int maximum, int increment, string accessibleName)
        {
            NumericUpDown nud = new NumericUpDown();
            nud.Location = new Point(x, y);
            nud.Size = new Size(width, 28);
            nud.Minimum = minimum;
            nud.Maximum = maximum;
            nud.Increment = increment;
            nud.DecimalPlaces = 0;
            nud.ThousandsSeparator = false;
            nud.Minimum = minimum;
            nud.Maximum = maximum;
            nud.Font = Theme.Body;
            nud.BackColor = Theme.Input;
            nud.ForeColor = Theme.Text;
            nud.BorderStyle = BorderStyle.FixedSingle;
            nud.TextAlign = HorizontalAlignment.Left;
            nud.AccessibleName = accessibleName;
            nud.ImeMode = ImeMode.Disable;
            return nud;
        }

        private void AddSectionHeader(string text, int y)
        {
            Panel bar = new Panel();
            bar.Location = new Point(RX, y + 3);
            bar.Size = new Size(3, 18);
            bar.BackColor = Theme.Accent;
            Controls.Add(bar);
            Label label = MakeLabel(text, RX + 12, y, 300, 26, Theme.Section, Theme.Text);
            Controls.Add(label);
        }

        private void DarkCombo_DrawItem(object sender, DrawItemEventArgs e)
        {
            ComboBox combo = (ComboBox)sender;
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool editing = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
            Color back = selected ? Theme.SurfaceHover : Theme.Input;
            if (editing) back = Theme.Input;
            using (SolidBrush fill = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(fill, e.Bounds);
            }
            Rectangle textRect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), combo.Font, textRect, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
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
            cmbMonitor.Items.Clear();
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

                nudWidth.Value = Geometry.Clamp(settings.CustomWidth, (int)nudWidth.Minimum, (int)nudWidth.Maximum);
                nudHeight.Value = Geometry.Clamp(settings.CustomHeight, (int)nudHeight.Minimum, (int)nudHeight.Maximum);
                chkKeepAspect.Checked = settings.KeepAspect;
                chkNearest.Checked = settings.NearestNeighbor;

                int opacity = Geometry.Clamp(settings.Opacity, trkOpacity.Minimum, trkOpacity.Maximum);
                trkOpacity.Value = opacity;
                lblOpacity.Text = opacity.ToString() + "%";

                nudOffsetX.Value = Geometry.Clamp(settings.OffsetX, (int)nudOffsetX.Minimum, (int)nudOffsetX.Maximum);
                nudOffsetY.Value = Geometry.Clamp(settings.OffsetY, (int)nudOffsetY.Minimum, (int)nudOffsetY.Maximum);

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
            settings.CustomWidth = (int)nudWidth.Value;
            settings.CustomHeight = (int)nudHeight.Value;
            settings.KeepAspect = chkKeepAspect.Checked;
            settings.Opacity = trkOpacity.Value;
            settings.OffsetX = (int)nudOffsetX.Value;
            settings.OffsetY = (int)nudOffsetY.Value;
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
                // Keep the filename end visible without leaving the whole path selected.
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
                    lblModeHint.Text = "分别填宽、高；锁定宽高比后，只改一边即可按原图比例缩放。";
                    break;
                case SizeMode.Legacy100:
                    lblModeHint.Text = "复刻 CustomCrosshair 原版：无论原图多大，都强制缩放到 100 × 100 px。";
                    break;
                default:
                    lblModeHint.Text = "不重采样：1 个图片像素 = 1 个屏幕像素，保留图片本来的锐度与大小。";
                    break;
            }

            chkNearest.Enabled = mode != SizeMode.Native;
            chkNearest.ForeColor = chkNearest.Enabled ? Theme.Text : Theme.Faint;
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
                Ui.StylePrimaryButton(btnToggle);
            }
            else
            {
                btnToggle.Text = "请先选择一张图片";
                btnToggle.BackColor = Theme.SurfaceAlt;
                btnToggle.ForeColor = Theme.Faint;
                btnToggle.FlatAppearance.BorderSize = 1;
                btnToggle.FlatAppearance.BorderColor = Theme.Border;
                btnToggle.FlatAppearance.MouseOverBackColor = Theme.SurfaceAlt;
                btnToggle.FlatAppearance.MouseDownBackColor = Theme.SurfaceAlt;
            }

        }

        private void UpdateFooter()
        {
            if (hotkeyRegistered)
            {
                lblFooter.ForeColor = Theme.Faint;
                lblFooter.Text = "Ctrl + Alt + X 切换准星 · 关闭窗口即退出 · 最小化后从任务栏回来";
            }
            else
            {
                lblFooter.ForeColor = Theme.Warning;
                lblFooter.Text = "全局快捷键被占用 · 可从任务栏切回 · 关闭窗口即退出";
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
            lblFileHint.ForeColor = Theme.Muted;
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
                lblFileHint.Text = "上次使用的图片无法读取，请重新选择：" + Path.GetFileName(previous);
            }
        }

        /// <summary>
        /// Converts a legacy "按比例缩放" setting into the merged Custom + KeepAspect
        /// representation now that the source image dimensions are available.
        /// </summary>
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

        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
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
                if ((int)nudHeight.Value != settings.CustomHeight && settings.CustomHeight >= nudHeight.Minimum && settings.CustomHeight <= nudHeight.Maximum)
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
                if ((int)nudWidth.Value != settings.CustomWidth && settings.CustomWidth >= nudWidth.Minimum && settings.CustomWidth <= nudWidth.Maximum)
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
                nudOffsetX.Value = Geometry.Clamp(x, (int)nudOffsetX.Minimum, (int)nudOffsetX.Maximum);
                nudOffsetY.Value = Geometry.Clamp(y, (int)nudOffsetY.Minimum, (int)nudOffsetY.Maximum);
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

                // Explorer remembers a different view per folder (often Details).
                // A background UI Automation worker selects "大图标" from the dialog's view menu.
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
                nudWidth.Value = Geometry.Clamp(loaded.Width, (int)nudWidth.Minimum, (int)nudWidth.Maximum);
                nudHeight.Value = Geometry.Clamp(loaded.Height, (int)nudHeight.Minimum, (int)nudHeight.Maximum);
                ShowImagePath(path);
                lblFileHint.ForeColor = Theme.Muted;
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
            AppIconFactory.DrawMark(e.Graphics, new RectangleF(3f, 3f, Width - 6f, Height - 6f), Theme.Accent, Theme.Accent);
        }
    }

    internal sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.SurfaceHover; } }
        public override Color MenuItemSelected { get { return Theme.SurfaceHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.SurfaceHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.SurfaceHover; } }
        public override Color ToolStripDropDownBackground { get { return Theme.SurfaceAlt; } }
        public override Color ImageMarginGradientBegin { get { return Theme.SurfaceAlt; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.SurfaceAlt; } }
        public override Color ImageMarginGradientEnd { get { return Theme.SurfaceAlt; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.SurfaceAlt; } }
    }
}
