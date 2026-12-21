# 更新日志

桌面版与 Game Bar 小组件独立编号；两者随同一个仓库发布。日期为 2026-12-21。

## 1.3.2 / Game Bar 1.2.2

- **补齐第三方许可与通知**：仓库新增 `third_party/`，收录 Game Bar SDK `license.txt`、CsWinRT `LICENSE`/`NOTICE.txt`、.NET 9.0.23 runtime `LICENSE.TXT`/`THIRD-PARTY-NOTICES.txt` 和 Windows SDK 许可原文；发布 ZIP 带 `third_party/`，MSIX 由构建脚本复制为 `THIRD-PARTY-NOTICES/`。README/NOTICE 指向这些文件。
- **安装脚本升级修复**：`install-gamebar.ps1` 不再因检测到任意版本就跳过；改用 `Add-AppxPackage -ForceUpdateFromAnyVersion` 升级旧版；相同版本会直接提示跳过，避免 `0x80073CFB` 报错。
- **证书信任需显式同意**：首次安装要在管理员 PowerShell 中显式加 `-TrustCertificate`；未受信任且未传开关时脚本只说明自签名证书风险并停止，不会修改证书存储。证书已受信任时无需再传，可直接更新。
- **MSIX 签名加时间戳**：`build-gamebar.ps1` 默认通过 `http://timestamp.digicert.com` 获取 RFC3161 时间戳，`Get-AuthenticodeSignature` 可看到 DigiCert 时间戳证书；这样开发证书于 2029 年到期后，已签名安装包仍有可信签名时间。
- **纠正卸载数据说明**：实测 `Remove-AppxPackage` 会连同小工具本地数据（LocalState / 设置）一起删除；卸载脚本与 README 不再声称数据会自动保留，并提示需要时先备份 `%LOCALAPPDATA%\Packages\FreeCrosshair.GameBar_yqbrq8sp2smee`。
- 桌面 1.3.2、Game Bar 1.2.2；行为代码未改，仅版本、打包与文档更新。

## 1.3.1 / Game Bar 1.2.1

- **移除不需要的 `GbrtClient.dll`**：重新检查 PE 导入表并做对照实验后确认，`Microsoft.Gaming.XboxGameBar.dll` 中的 “GbrtClient.dll” 只是导出模块名，不是导入依赖。使用相同代码但删除 `GbrtClient.dll` 的测试包，在 Game Bar 中能正常打开设置面板。
- 修正归因：早期 `0x8007007E` 的根因是清单缺少 `Microsoft.VCLibs.140.00` / `Microsoft.VCLibs.140.00.UWPDesktop` 框架依赖，而不是缺少 GbrtClient；之前从 Edge Game Assist 复制该 DLL 的构建步骤已全部移除，仓库里的 `runtime/` 目录也已删除。
- 构建脚本不再需要 `-GbrtClient` 参数，也不再读取 Edge Game Assist。

## 1.3.0 / Game Bar 1.2.0

### 变更

- **合并尺寸模式**：删除独立的「按比例缩放」模式。按比例缩放现在就是「自定义尺寸」+「锁定宽高比」：锁定后只改一边，另一边按原图比例四舍五入自动同步。模式列表统一为：原始尺寸（不缩放）、自定义尺寸、原版 100×100。
- **旧设置迁移**：桌面旧 `settings.xml` 的 `<Mode>Percent</Mode>` 与其 `Percent` 值，以及 Game Bar 旧 `LocalSettings` 的 `Mode=1`，会在拿到原图尺寸后自动转换为「自定义尺寸 + 锁定宽高比」并写入具体宽高；保存时不再写 Percent。
- 桌面自检从 14 项增加到 **16 项**，覆盖锁比例按比例换算、极小尺寸、旧 Percent 迁移和迁移后回写。
- 项目整理为本地 Git 仓库：补 `.gitignore` / `.gitattributes` / `CHANGELOG.md` / `NOTICE.md` / `docs/VALIDATION.md`；构建产物、用户设置、发布 ZIP 与第三方 DLL 不入库。

### 验证

- 桌面：`FreeCrosshair.exe --self-test` 16/16 通过。
- 桌面 UI：旧的 `Mode=Percent, Percent=150, 128×64` 设置启动后显示「自定义尺寸」、锁宽高比、192×96，保存为 `Mode=Custom` 且无 Percent；下拉只有三个模式。
- Game Bar：前台模式列表三项；100×100 源图自定义 100×100 锁比例，把宽改成 150 后输出与高都变成 150；520×700 布局仍无纵向滚动条。

## 1.2.0 / Game Bar 1.1.2

- **桌面**：彻底移除托盘图标和「收起到托盘」隐藏逻辑；关闭 = 退出并移除准星，仅保留标准标题栏最小化到任务栏。删除底部重复的「退出程序 / 最小化到任务栏」按钮，只保留「隐藏准星 · Ctrl + Alt + X」「重置调整」并加宽重排。
- **桌面**：图片选择对话框用后台 UI Automation 自动切到「大图标」缩略图视图；兼容 Explorer 该文件夹原来记住的「详细信息」等视图。
- **Game Bar**：初始窗口改 520×700（最小 460×640），默认不再出现纵向滚动条；取消固定恢复 520×700。
- **Game Bar**：预览改为 184×184 方形舞台 + 暗色渐变背景；1000×1000 等大图用 Fant 下采样为 `SoftwareBitmapSource`；移除导致 0.5px 偏心的两条 1px 参考线。
- 保留此前修复：关闭窗口即退出；24×22 棋盘格对齐；复选框重绘；数字输入禁用 IME；Game Bar 透明固定、点击穿透、独占全屏显示。

## 1.1.0 / Game Bar 1.0.9

- 新增可选 Xbox Game Bar 小组件：选图、原始尺寸/比例/自定义/原版 100×100、不透明度、翻转、固定后透明只留准星并居中、点击穿透提示。
- 修复关闭窗口后仍留在后台的问题（关闭 = 退出并移除准星；后台需显式操作）；修复棋盘格参考线对齐、复选框亮绿外观、中文输入法下数字输入。
- 解决 Game Bar 代码式 UWP 构建、MSIX 签名与安装、类激活注册及 VCLibs 依赖问题（当时误以为另需 `GbrtClient.dll`，已在 1.3.1 移除）。

## 1.0.0

- 首个桌面版：独立图片准星覆盖层，原始尺寸不缩放、自定义宽高、点击穿透、多显示器偏移、全局快捷键；内置 14 项自检。

## 上游基线

- 灵感来源（非代码基线）：CustomCrosshair，发布者 Ole Urbigkeit，Microsoft Store ProductId `9p91wlp2wxn5`；最后可查归档版本 2.0.0.0（2021-07-20）。本项目未使用其安装包、二进制、代码或素材，详见 [NOTICE.md](NOTICE.md)。
