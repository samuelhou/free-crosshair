# FreeCrosshair Game Bar 小组件（源码）

这个目录是可选的 Xbox Game Bar 版本。主说明、安装步骤、已验证结果和限制都在上一级的 [README.md](../README.md)。

## 关键文件

| 文件 | 作用 |
|---|---|
| `Program.cs` | 自己写 UWP 入口（`[MTAThread]` + `Application.Start`），不依赖 XAML 编译器 |
| `App.cs` | 处理 `ms-gamebarwidget` 协议激活，创建 `XboxGameBarWidget` 和 `WidgetPage` |
| `WidgetPage.cs` | 全部 UI 在 C# 里构造：选图、模式、宽高、透明度、翻转、固定后透明覆盖、居中、URL 点击穿透提示 |
| `WidgetModel.cs` | 本地设置（`ApplicationData.LocalSettings`）与像素尺寸计算 |
| `Diag.cs` | 仅写入本应用 LocalState 的 `startup.log`，帮助定位激活失败 |
| `Package.appxmanifest` | 清单：Game Bar 扩展、证书 Publisher、代理接口（35 个）、17 个可激活类、VCLibs 依赖 |
| `build-gamebar.ps1` | .NET 9 构建 → 整理布局 → MakeAppx → osslsigncode 签名 |
| `install/` | 开发证书 `.cer`、管理员安装/卸载脚本；已签名 MSIX 是构建产物，不入 Git |

## 重要设计

- Game Bar 小组件的 XAML 视图与我们的 `WidgetPage` 由 `XboxGameBarWidget` 的构造函数绑定；必须持有这个对象整个生命周期。
- 固定（`Pinned == true`）时：`chrome.Visibility = Collapsed`、`crosshairImage.Visibility = Visible`，根 Grid 背景用 `Color.FromArgb(0,0,0,0)` 的 SolidColorBrush（不要用命名 `Transparent`）；清单设置 `<AllowForegroundTransparency>true</AllowForegroundTransparency>`。
- 固定时调用 `TryResizeWindowAsync`（确保容纳准星）+ `CenterWindowAsync`；取消固定时恢复 520×700 并居中。
- 预览是 184×184 方形舞台；大图先经 Fant 预缩为 `SoftwareBitmapSource`。不要在图上方叠 1px 中心参考线——在偶数像素方框里它会因 0.5px 对齐偏移看起来与图案中心不重合（1.1.2 已移除）。
- **尺寸模式（1.2.0 起）**：枚举为 `Native=0`、`Custom=2`、`Legacy100=3`；值 1 曾是 `Percent`，现在在 `WidgetSettings.Load` 中迁移成 `Custom` + `KeepAspect`，并在拿到图片尺寸后算出具体宽高。新增选项不要再使用数值 1。
- **不需要 `GbrtClient.dll`（1.2.1 起）**：SDK 的 `Microsoft.Gaming.XboxGameBar.dll` 里 “GbrtClient.dll” 只是导出模块名；构建脚本只复制 NuGet 的原生 SDK 文件，不再从 Edge Game Assist 取 DLL。`0x8007007E` 的根因是清单缺少 VCLibs 框架依赖。
- 点击穿透由 Game Bar 的用户设置控制；程序只是读取 `ClickThroughEnabled` 并在面板上提示，不能强制打开。
- 任何跨 `await` 的 UI 修改都必须通过捕获的 `CoreDispatcher` 回到 UI 线程（`OnUi`）；`BitmapImage` 要在 UI 线程创建和启动解码，否则会得到 `0x8001010E` 或静默图片加载失败。
- `XboxGameBarWidget` 需要 `Package.appxmanifest` 中显式注册 Game Bar SDK 的 WinRT 类（in-process server）并使用与本机 Game Bar 对应的代理接口清单；否则会出现 `0x80040154`。

## 构建

见主 README 的“Game Bar 版”。需要 .NET 9 SDK、`makeappx.exe`、`osslsigncode.exe`、匹配 Publisher 的自签名 PFX。签名脚本生成的 MSIX 尚未自动安装；安装/卸载请用 `install/` 下的脚本（需管理员，会优先读取 `dist/` 或 `install/` 的 MSIX）。

## 说明

- 小组件包只做了 x64；没有提交微软商店或进行商店合规审核。
- 代码以 [MIT](../LICENSE) 许可发布；Game Bar SDK 与构建出的包内微软运行库不适用 MIT，详见 [NOTICE](../NOTICE.md)。
