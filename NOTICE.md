# 第三方组件与来源说明

本项目自有代码与素材采用 [MIT](LICENSE)。以下组件/来源不属于 MIT 许可范围，或仅作为参考。

## CustomCrosshair（灵感来源，不含其代码）

- 名称：CustomCrosshair；发布者：Ole Urbigkeit；Microsoft Store ProductId `9p91wlp2wxn5`；旧包名 `53349PlayzPub.CustomCrosshair`。
- 归档：[Appx4Fun](https://www.appx4fun.com/xap/57125/) 最后可查 2.0.0.0（2021-07-20）；[Bilibili 下架后安装记录](https://www.bilibili.com/opus/1012620556743213090)。
- 本项目是独立实现，未使用其安装包、代码、二进制或图片素材，与原作者无关联或背书。

## Microsoft Xbox Game Bar SDK / 运行库

- NuGet 开发依赖：`Microsoft.Gaming.XboxGameBar` **7.3.2607010**、`Microsoft.Windows.CsWinRT` 2.2.0；版权归 Microsoft Corporation，依其各自许可使用，不随本仓库再分发。
- `GbrtClient.dll`（微软 Game Bar Client 运行库）：来自本机已安装的 `Microsoft.Edge.GameAssist` 1.0.4019.0（x64）包；OriginalFilename `GbrtClient.dll`，FileVersion `7.224.10282.0`，SHA-256 `CE93033FA4F27963A579BE4BD014048F356479CA5A28BDA59993A3FF8645EB09`，版权归 Microsoft Corporation。
  - **不纳入 Git**（`.gitignore` 忽略 `gamebar-widget/runtime/GbrtClient.dll` 与 `*.msix`）；`build-gamebar.ps1` 默认从已安装 Edge Game Assist 的包中定位该文件，或用 `-GbrtClient` 指定。
  - 本机测试和构建产生的 MSIX 会包含该 DLL；公开再分发之前请确认微软许可，或仅在有相应授权的环境中构建/使用。
- `Microsoft.VCLibs.140.00` / `Microsoft.VCLibs.140.00.UWPDesktop`：只作为 MSIX 的框架依赖声明，不随本仓库再分发。
- Xbox Game Bar 是 Microsoft 的产品和商标；本项目与微软无关联、无背书。

## 社区参考

- [Patrick-DE/gamebar-transparent-widget](https://github.com/Patrick-DE/gamebar-transparent-widget) 作为透明覆盖方案的参考之一；本项目未复制其源文件。Game Bar 相关行为以微软文档和本机实测为准。

## 开发证书与安装脚本

- `gamebar-widget/install/FreeCrosshair-Dev.cer` 是本项目自行生成的自签名开发证书公钥（Subject `CN=FreeCrosshair Dev`，Thumbprint `1737C87C936F4C870A93A667516C805031D6C39D`）。安装脚本会把它加入本机受信任存储；只有信任此证书与本项目时才能运行 Game Bar 安装脚本。
- 根证书的私钥 `.pfx` 不随仓库提供；重新签名请使用自己的证书并同步修改清单 Publisher。

## 素材

- `assets/`、`gamebar-widget/Assets/`、`gamebar-widget/GameBar/Icons/` 与 `samples/` 中的图标和示例准星由 `tools/`、`gamebar-widget/tools/` 中的脚本生成；`gamebar-widget/Assets/DefaultCrosshair.png` 取自示例素材。
