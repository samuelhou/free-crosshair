# 自由准星 · FreeCrosshair

**给 CustomCrosshair 用户的独立替代品：图片准星，尺寸由你决定。**

不强制把图片缩放到 100×100。桌面版默认「原始尺寸」；另有一个可选的 **Xbox Game Bar 小组件版**，用于全屏独占游戏。当前版本：桌面 **1.3.2**，Game Bar **1.2.2**。

![原始尺寸（不缩放）模式](docs/screenshot-native.png)

## 两种形态

| | 桌面覆盖层 | Xbox Game Bar 小组件（可选） |
|---|---|---|
| 适用场景 | 窗口化 / 无边框窗口全屏 | 全屏独占（Exclusive Fullscreen） |
| 运行方式 | 解压即用，无证书、无管理员权限 | 安装 MSIX + 信任开发证书 |
| 入口 | `FreeCrosshair.exe` | `Win+G` → 小组件菜单 → 自由准星 |
| 原始尺寸不缩放 | ✅ | ✅（固定时为透明背景，只留准星） |
| 自定义尺寸 / 锁定宽高比 | ✅ | ✅ |
| 原版 100×100 | ✅ | ✅ |
| 鼠标穿透 | 程序内开关 | 由 Game Bar 小组件设置控制 |
| 最近邻采样 / 多显示器 / 偏移输入 / 全局快捷键 | ✅ | — |

> 仓库只跟踪源码、示例、构建脚本、文档和开发证书公钥。可执行文件、MSIX、发布 ZIP、第三方运行库 DLL、用户设置与构建缓存都在 `.gitignore` 中；它们仍可留在本地工作区。

## 桌面版

### 使用

1. 构建桌面版（见下文）或从外部整理包中取得 `dist/FreeCrosshair.exe` 与 `FreeCrosshair.exe.config`；两者放在一起，双击 exe。
2. 点 **「选择图片…」** 选择透明 PNG（也支持 JPG、BMP、GIF、TIF/TIFF）。文件对话框默认使用 **大图标缩略图** 视图。
3. 选择尺寸模式（默认「原始尺寸（不缩放）」）。进游戏前确认 **「鼠标穿透」** 已勾选。
4. **关闭**：点标题栏 X（或 `Alt+F4`）直接退出并移除准星。**最小化**：用标题栏的最小化按钮；程序留在任务栏，可点任务栏按钮或再次运行 exe 唤回，不会启动第二份。没有托盘后台隐藏。
5. 底部只保留 **「隐藏准星 · Ctrl + Alt + X」** 和 **「重置调整」**；关闭/最小化使用标准窗口按钮。

快捷操作：`Ctrl + Alt + X` 切换准星；取消「鼠标穿透」后可直接在屏幕上拖动准星；「重置调整」恢复原始尺寸、居中、100% 不透明、鼠标穿透并取消翻转，不清除图片。

### 尺寸模式（1.3 起合并了「按比例缩放」）

| 模式 | 行为 |
|---|---|
| **原始尺寸（不缩放）** | 1 个图片像素 = 1 个物理屏幕像素，不重采样。 |
| **自定义尺寸** | 宽、高各自可设 1–8192 px。勾选 **「锁定宽高比」** 即按比例缩放：只改一边，另一边按原图比例四舍五入自动同步（例如 48×24 的图填宽 72，高自动为 36）。不勾选则宽高独立。 |
| **原版 100×100** | 复刻原版行为：无论原图多大，一律强制缩放到 100×100 px。 |

独立的「按比例缩放」模式已经删除。旧版桌面设置里的 `<Mode>Percent</Mode><Percent>150</Percent>`（以及 Game Bar 旧设置里的 `Mode=1`）会在加载图片后自动迁移为「自定义尺寸 + 锁定宽高比」和对应的具体宽高；保存时只写自定义宽高，不再保留 Percent 字段。

其他能力：缩放采样可选「最近邻」保持硬边；水平/垂直翻转；10%–100% 不透明度；目标显示器；相对屏幕中心 ±5000 px 的 X/Y 偏移（物理像素）；自动保存。输出尺寸与所选显示器的宽高奇偶不一致时，预览会在输出尺寸下方提示 0.5 px 偏移。

`samples/` 现在是 6 枚带深色描边的偶数像素示例准星：`cross-dot-24`、`cross-16`、`dot-8`、`t-sight-20`、`chevron-24`、`circle-28`；由 `tools/make-samples.ps1` 生成。

![自定义尺寸模式](docs/screenshot-custom.png)

### 设置保存在哪

默认便携优先：exe 同目录可写时保存到 `data/settings.xml`；否则保存到 `%LOCALAPPDATA%\FreeCrosshair\settings.xml`。可用 `FREECROSSHAIR_DATA_DIR` 指定数据目录。桌面版不写注册表。

## Xbox Game Bar 小组件（可选）

Game Bar 是系统级覆盖层，可以叠在部分全屏独占游戏之上，这是独立 Win32 置顶窗口做不到的。

### 功能

- 选择图片（PNG/JPG/BMP/GIF/TIF/TIFF），复制到应用自己的 LocalState；设置与桌面版独立。
- **原始尺寸 / 自定义尺寸（可锁定宽高比，即按比例缩放）/ 原版 100×100**；没有单独的 Percent 模式。
- 不透明度、水平/垂直翻转、「使准星居中」。
- 自定义宽高为带 − / + 的步进输入框；复选框、不透明度滑杆与按钮采用自绘深色控件。
- 输出宽或高为奇数时，在输出尺寸旁提示常规屏幕上的 0.5 px 居中偏移。
- 点 Game Bar 标题栏的**固定图钉**：设置面板隐藏，窗口缩放到足够容纳准星并自动居中，只留下透明背景上的准星；再点图钉恢复面板，窗口回到 520×700。
- **方形预览**：188×188 舞台 + 低对比棋盘背景和很淡的中心辅助线；大图（例如 1000×1000 坐标系/细网格准星）用 Fant 高质量下采样成 `SoftwareBitmapSource` 预览。
- **窗口 520×700**（最小 460×640，最大 1600×1200）；内容放在纵向滚动容器中。真实 Game Bar 宿主实测 `window=520×700 / viewport=646 / extent=646 / scrollable=0`，默认窗口完整显示无需滚动；独立前台预览窗口较小时底部提示可能需要滚动。
- 固定时 `AllowForegroundTransparency` 让背景真正透明；**点击穿透由 Game Bar 的小组件设置控制**，程序不能强制打开。

![Game Bar 小组件设置面板（前台预览）](docs/screenshot-gamebar-widget.png)

### 安装与使用

仓库不跟踪已签名 MSIX。先从源码构建 `gamebar-widget/dist/FreeCrosshairGameBar.msix`。**首次安装**需要以管理员身份运行并显式传入 `-TrustCertificate`，表示你同意信任本项目的自签名开发证书：

```powershell
powershell -ExecutionPolicy Bypass -File .\gamebar-widget\install\install-gamebar.ps1 -TrustCertificate
```

不传 `-TrustCertificate` 且证书尚未受信任时，脚本只会说明风险并停止，不会偷偷改信任存储。脚本会把 `FreeCrosshair-Dev.cer`（Subject `CN=FreeCrosshair Dev`，Thumbprint `1737C87C936F4C870A93A667516C805031D6C39D`，有效期至 2029-12-21）加入本机 `Root` 与 `TrustedPeople`，然后安装 `install/` 或 `dist/` 中的 MSIX。Windows AppX 安装服务不认仅安装在当前用户的证书，所以需要管理员步骤。

**更新**：证书已受信任时直接运行同一脚本即可（无需再次传 `-TrustCertificate`）；脚本使用 `Add-AppxPackage -ForceUpdateFromAnyVersion` 更新旧版本，并在已安装相同版本时提示跳过（相同版本重装需先卸载再安装，会删除本地数据）。

使用：`Win+G` → 小组件菜单 → **自由准星 FreeCrosshair** → 选图/选模式 → 点标题栏图钉固定。建议在 Game Bar 的小组件设置中打开「点击穿透」，否则透明区域会拦截鼠标；再点图钉取消固定。Game Bar 版的定位依靠固定后自动居中 + 「使准星居中」；最近邻、多显示器选择、偏移输入和全局快捷键仅在桌面版提供。

卸载（管理员 PowerShell）：

```powershell
powershell -ExecutionPolicy Bypass -File .\gamebar-widget\install\uninstall-gamebar.ps1
```

默认同时移除小组件与 `LocalMachine`/`CurrentUser` 的开发证书；只想删包加 `-KeepCertificate`。**卸载会同时删除小工具本地数据（自定义图片与设置）**；如需保留，请先备份 `%LOCALAPPDATA%\Packages\FreeCrosshair.GameBar_yqbrq8sp2smee`。

### 技术说明与限制

- 代码构建 XAML UI，无 `.xaml` 文件；SDK `Microsoft.Gaming.XboxGameBar` **7.3.2607010**，与 Win11 Game Bar **7.326.11042.0** 的 35 个私有代理接口对齐；清单显式注册 17 个 in-process 激活类。
- **不需要 `GbrtClient.dll`**：Game Bar SDK 的 `Microsoft.Gaming.XboxGameBar.dll` 里 “GbrtClient.dll” 只是导出模块名，不是导入依赖；1.2.1 的构建不再复制该文件，并已用移除它的测试包确认 Game Bar 能正常加载。SDK 原生 DLL 来自 `Microsoft.Gaming.XboxGameBar` NuGet，构建时由 NuGet 还原，不进 Git。早期 `0x8007007E` 的根因是缺少 `Microsoft.VCLibs` 框架依赖。第三方条款见 [NOTICE.md](NOTICE.md)。
- 要求 Windows 10 19041+ / Windows 11（x64）、Game Bar 7.x 和已安装的 `Microsoft.VCLibs.140.00` / `Microsoft.VCLibs.140.00.UWPDesktop` 框架。MSIX 声明了这两个框架依赖。
- 仅验证 x64；未验证其他机器、ARM64/x86、高 DPI/多显示器。是否能在某个游戏的全屏独占中显示取决于该游戏/反作弊与 Game Bar 的兼容性。

## 从源码构建

### 桌面版

需要 Windows 自带的 .NET Framework 4.x C# 编译器，以及 Windows 自带的 WPF UI Automation 客户端程序集（大图标选图用到）。

```powershell
cd free-crosshair
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

输出 `dist/FreeCrosshair.exe` 与 `dist/FreeCrosshair.exe.config`。运行内置自检：

```powershell
.\dist\FreeCrosshair.exe --self-test .\dist\self-test.txt
Start-Sleep -Seconds 2
Get-Content .\dist\self-test.txt
```

当前自检 **16/16** 通过（含旧版 Percent 迁移）；最新报告见 [docs/self-test.txt](docs/self-test.txt)。

### Game Bar 版

需要：.NET 9 SDK、Windows SDK / `Microsoft.Windows.SDK.BuildTools` 的 `makeappx.exe`、[osslsigncode](https://github.com/mtrojnar/osslsigncode/releases)、Publisher 为 `CN=FreeCrosshair Dev` 的 PFX 证书。签名默认请求 RFC3161 时间戳（DigiCert）；可用 `-TimestampServer ''` 关闭（不推荐）。不需要 `GbrtClient.dll` 或 Edge Game Assist。

```powershell
.\gamebar-widget\build-gamebar.ps1 `
  -DotNet 'C:\path\to\dotnet.exe' `
  -MakeAppx 'C:\path\to\makeappx.exe' `
  -OsslSignCode 'C:\path\to\osslsigncode.exe' `
  -CertificatePfx 'C:\path\to\FreeCrosshair-Dev.pfx' `
  -CertificatePassword 'cert-password'
```

输出 `gamebar-widget/dist/FreeCrosshairGameBar.msix`。源码与实现笔记见 [gamebar-widget/README.md](gamebar-widget/README.md)。

## 项目结构

| 路径 | 作用 |
|---|---|
| `src/` + `build.ps1` | 桌面源码与构建脚本（系统 `csc.exe`） |
| `src/SettingsForm.cs` | 设置窗、快捷键、标准最小化/关闭、合并后的尺寸模式 |
| `src/FileDialogViewHelper.cs` | 后台 UI Automation 把选图对话框切到「大图标」 |
| `src/PreviewPanel.cs` / `DarkCheckBox.cs` | 24×22 棋盘预览与状态卡 / 深色复选框 |
| `gamebar-widget/` | Game Bar 小组件源码、清单、构建脚本 |
| `gamebar-widget/install/` | 安装/卸载脚本与开发证书 `.cer`（MSIX 为构建产物，不入 Git） |
| `docs/` | 截图、自检报告与详细验证记录 |
| `third_party/` | 微软组件许可原文与第三方通知（随发布 ZIP 和 MSIX 的 `THIRD-PARTY-NOTICES/` 分发） |
| `samples/` / `assets/` / `tools/` | 示例准星、图标源文件、素材生成脚本 |

## 验证与已知限制

本机（Windows 11 10.0.26300、1920×1080、100% 缩放、单显示器）已完成：桌面自检 16/16、真实标题栏 X 退出/最小化到任务栏、选图大图标、旧 Percent 设置迁移；Game Bar 1.2.2 的证书信任流程、从 1.2.1 更新、卸载并清理证书、重新安装均已实测；1.2.1 起移除 GbrtClient 的测试包也能在 Game Bar 中正常打开设置面板。1.2.0 起的前台模式列表、锁比例缩放（100×100 源图填宽 150 自动得 150×150）与旧视觉的 520×700 无滚动条布局也曾验证。固定后透明、点击穿透与全屏独占显示已在此前版本确认。新版黑曜石 UI 已重新截取桌面窗口、选图对话框和 Game Bar 前台页面，并在真实 Game Bar 宿主内复测：520×700 时 viewport=646、extent=646、无需滚动，固定/取消固定、点击穿透、选图和奇数尺寸提示都正常。详细过程与未验证项见 [docs/VALIDATION.md](docs/VALIDATION.md)。

尚未验证：其他游戏/反作弊、其他 DPI/多显示器、ARM64/x86、其他机器的证书安装、桌面版全屏独占、真实鼠标拖动与物理快捷键按键。不要把本机结果外推到所有环境。

## 致谢与来源

- 原版 [CustomCrosshair](https://www.appx4fun.com/xap/57125/) — Ole Urbigkeit / `53349PlayzPub.CustomCrosshair`；[Appx4Fun 归档](https://www.appx4fun.com/xap/57125/) 最后版本 2.0.0.0（2021-07-20）；[Bilibili 下架后安装记录](https://www.bilibili.com/opus/1012620556743213090)。
- [Xbox Game Bar 开发文档](https://learn.microsoft.com/en-us/xbox/game-bar/quickstart/introduction)（清单、透明、点击穿透、图标）。社区参考：[Patrick-DE/gamebar-transparent-widget](https://github.com/Patrick-DE/gamebar-transparent-widget)。
- 本项目为独立实现，没有使用原 CustomCrosshair 的安装包、代码或素材，与原作者、微软均无关联或背书。

## 许可证

本项目自有代码与素材：[MIT](LICENSE)。第三方组件（Game Bar SDK、Windows SDK、.NET 9 运行时、CsWinRT、开发证书、NuGet 依赖）不在 MIT 范围内；完整许可原文与通知见 [third_party/README.md](third_party/README.md)，概览见 [NOTICE.md](NOTICE.md)。版本历史见 [CHANGELOG.md](CHANGELOG.md)。
