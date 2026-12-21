# GbrtClient.dll（微软 Game Bar 运行库）

`GbrtClient.dll` 不是本项目的自有代码，也不是 `Microsoft.Gaming.XboxGameBar` NuGet 包携带的文件。

- **来源**：本机已安装的 `Microsoft.Edge.GameAssist` 1.0.4019.0（x64）包内的文件 `Microsoft.Gaming.XboxGameBar.dll`。
- **文件身份**：OriginalFilename = `GbrtClient.dll`，InternalName = `GbrtClient.dll`，FileVersion = `7.224.10282.0`，大小 516,096 字节，SHA-256 `CE93033FA4F27963A579BE4BD014048F356479CA5A28BDA59993A3FF8645EB09`。
- **为什么要它**：Game Bar SDK 的原生 API DLL `Microsoft.Gaming.XboxGameBar.dll`（来自 NuGet 7.3.2607010，637,248 字节）静态导入了 `GbrtClient.dll`。Edge Game Assist 包里的同名文件 `Microsoft.Gaming.XboxGameBar.dll` 其实身份是 `GbrtClient.dll`（516,096 字节）。缺少它时 `new XboxGameBarWidget(...)` 会返回 `0x8007007E`。
- **许可与入库**：版权归 Microsoft Corporation 所有，**不在本项目的 MIT 许可范围内**。该 DLL 被 `.gitignore` 排除，不随 Git 仓库提交；工作区里可能留有一份本机构建用的副本。要公开再分发，请确认微软二进制再分发许可，或只在安装了 Edge Game Assist 的机器上于构建时读取，不把文件随包公开。
- `build-gamebar.ps1` 会优先自动从已安装的 Edge Game Assist 包中查找，参数 `-GbrtClient` 可指定其他来源；`runtime/GbrtClient.dll` 只是本地备选回退。新克隆的仓库需要安装 Edge Game Assist，或自备合法来源的该文件。
- 包还需要 `Microsoft.VCLibs.140.00` 与 `Microsoft.VCLibs.140.00.UWPDesktop` 框架依赖（提供 `VCRUNTIME140_APP.dll`、`MSVCP140_APP.dll` 等），已写入 `Package.appxmanifest`。本机已安装这些框架。
