# 第三方许可与来源

本目录收集发布包中微软组件的许可与通知文本，供随二进制一起分发。文件来自构建时使用的官方 NuGet 包或微软公布的许可链接，未作内容修改。

| 文件 | 对应组件 | 来源 |
|---|---|---|
| `licenses/Microsoft.Gaming.XboxGameBar-7.3.2607010-license.txt` | `Microsoft.Gaming.XboxGameBar.dll` / `.pri` / `.winmd`（随 MSIX 分发） | NuGet `Microsoft.Gaming.XboxGameBar` 7.3.2607010 的 `license.txt` |
| `licenses/Microsoft.Windows.CsWinRT-2.2.0-LICENSE.txt`、`...-NOTICE.txt` | `WinRT.Runtime.dll` | NuGet `Microsoft.Windows.CsWinRT` 2.2.0（MIT） |
| `licenses/dotnet-runtime-9.0.23-LICENSE.txt`、`...-THIRD-PARTY-NOTICES.txt` | .NET 9.0.23 自包含运行时（System.* / coreclr / hostfxr 等） | NuGet `Microsoft.NETCore.App.Runtime.win-x64` 9.0.23（MIT） |
| `licenses/Windows-SDK-license.rtf` | `Microsoft.Windows.SDK.NET.dll`、`Microsoft.Windows.UI.Xaml.dll`（来自 `Microsoft.Windows.SDK.NET.Ref` 10.0.26100.57） | <https://aka.ms/WinSDKLicenseURL>，下载于 2026-12-22 |

## 各组件的分发依据

- **Microsoft Game Bar SDK**：官方文档 [NuGet Package](https://learn.microsoft.com/en-us/xbox/game-bar/guide/nuget) 将 `Microsoft.Gaming.XboxGameBar` 描述为 redistributed NuGet package；SDK 的 `license.txt` 准予在符合其条款的应用中再分发可分发代码。发布包内保留了完整 `license.txt`；分发时不要移除这些文本，也不要暗示微软背书。该 SDK 包不包含 `GbrtClient.dll`，本项目也不需要它。
- **Windows SDK for .NET 投影**：微软的 [Windows SDK redistributable lists](https://learn.microsoft.com/en-us/legal/windows-sdk/redist) 在 `Microsoft.Windows.SDK.NET.Ref` 一节明确列出 `Microsoft.Windows.SDK.NET.dll` 与 `Microsoft.Windows.UI.Xaml.dll`，允许将 NuGet 包内文件“unmodified”作为程序的一部分分发；完整 SDK 许可文本在 `licenses/Windows-SDK-license.rtf`。
- **.NET 9 运行时与 CsWinRT**：MIT。`LICENSE` 与第三方通知按原样附带；其中 .NET 的 `THIRD-PARTY-NOTICES.txt` 还包含其使用的其他开源组件（例如 Apache 许可组件）的通知。
- **Microsoft.VCLibs.140.00 / Microsoft.VCLibs.140.00.UWPDesktop**：只在 `Package.appxmanifest` 中声明为框架依赖，未随本仓库或 MSIX 复制任何 VCLibs 文件。

## 放置位置

- 本仓库：`third_party/licenses/`
- 发布 ZIP：`third_party/licenses/`
- Game Bar MSIX：`THIRD-PARTY-NOTICES/`（由 `gamebar-widget/build-gamebar.ps1` 自动复制）

本项目自有代码与素材仍是 [MIT](../LICENSE)；第三方文件不属于本项目 MIT 许可，版权归 respective owners。以上是工程合规整理，不构成法律意见；若进行商业分发或大规模公开发布，请按微软许可文本确认所有分发条件。
