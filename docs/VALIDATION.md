# 验证记录

环境：Windows 11（10.0.26300）、1920×1080、100% 缩放、单显示器。桌面 1.3.2 / Game Bar 1.2.2。

## UI 视觉重构验证（PR #1，2026-12-22 追加）

- **原生数字输入初始高亮修复**：`DarkNumberInput.hoverBtn` 的 `int` 默认值是 0，被解释为“鼠标在减号按钮上”，因此 X/Y 偏移和宽高输入框启动时减号自带高亮，鼠标经过后才恢复。字段改为初始化为 -1（无悬停），重新构建并重拍桌面截图。
- **第二版 AI Studio 补丁复核**：AI Studio 重新导出补丁（`da447561…`，在当前分支应用为 `1bad474`）替换首版 UI 提交；新增自绘 `ObsidianCheckBox` / `ObsidianSlider`、`DarkButton` 与带 −/＋ 的 Game Bar 宽高步进框，并修正了首版中控件结构与预览不一致的问题。合入后重新施加 `BuildParityNotice` 的 `int` 转换和 `DarkNumberInput` 初始化顺序修复，构建 16/16 PASS。
- **第二版宿主复测**：用户在真实 Game Bar 宿主再次确认 −/＋ 步进、锁定宽高比勾选、不透明度滑杆、固定/取消固定、点击穿透、选图及奇数尺寸提示均正常；默认窗口 `window=520×700 / viewport=646 / extent=646 / scrollable=0`，无需滚动。首轮步进框内数字偏高、−/＋ 偏低；调整 `NumberBox` 和 `StepButton` 的垂直 `Padding` 后，用户确认数字与符号视觉居中。
- 修复验证中发现的构建问题：`WidgetPage.BuildParityNotice` 需要 `int`，而 `Windows.Foundation.Size.Width/Height` 是 `double`，调用处已显式转换。
- 修复验证中发现的启动崩溃：`DarkNumberInput` 构造时先设置 `Size` 触发 `OnResize` → `LayoutEditor()` 访问尚未创建的 `editor`，抛出 `NullReferenceException`；调整初始化顺序并加空保护后，桌面设置窗口可正常打开。
- 构建：`build.ps1 -SelfTest` → 16/16 PASS；`gamebar-widget/build-gamebar.ps1` → MSIX 构建/签名成功（Valid，带时间戳）。
- 桌面真实窗口截图（新 UI）：Native 24×24 与 Custom 192×192 均可启动；文件选择器自动切到大图标并列出 6 个新示例。截图已替换 `docs/screenshot-native.png`、`screenshot-custom.png`、`screenshot-file-picker.png`。
- 图标资产已用更新后的 `tools/make-icon.ps1` 重新生成（`assets/FreeCrosshair-256.png`、`assets/FreeCrosshair.ico`）；Game Bar 磁贴与内嵌图标已用 `gamebar-widget/tools/make-gamebar-assets.ps1` 重新生成。
- Game Bar：使用分支构建的 MSIX 重新安装后以前台方式启动成功；`docs/screenshot-gamebar-widget.png` 为新 UI 的前台窗口（请求 520×760，窗口 506×753，以完整显示内容）。独立前台窗口为 506×693 时底部提示区需要纵向滚动；**真实 Game Bar 宿主内不符**：用户打开新版 UI，startup.log 记录 `window=520×700 / viewport=646 / extent=646 / scrollable=0`，无需滚动。
- **Game Bar 宿主用户复测（通过）**：新版黑色极简界面正常打开；固定后设置面板隐藏、只剩透明准星，取消固定后面板完整恢复 520×700；在 Game Bar 小组件设置启用点击穿透后，底部文案更新为“点击穿透已开启（由 Game Bar 控制）”且鼠标可穿透；选择图片、方形预览和输出尺寸均正常更新；自定义宽度改为 193（锁定宽高比）时出现“奇数宽高 · 常规屏偏移 0.5 px”，改回 100 后消失。startup.log 无 ERROR/Exception。

以下为 1.3.2 / 1.2.2 基线（旧视觉）的验证记录；重构后界面尺寸/辅助线等变化见上方与 README。

## 1.3.2 / 1.2.2 审计修复实测

- **第三方法律文本已入包**：`third_party/licenses/` 含 Game Bar SDK `license.txt`、CsWinRT `LICENSE`/`NOTICE.txt`、.NET 9.0.23 runtime `LICENSE.TXT`/`THIRD-PARTY-NOTICES.txt`、Windows SDK 许可原文；Game Bar 1.2.2 MSIX 内出现 `THIRD-PARTY-NOTICES/` 共 7 个文件（README + 6 个许可），发布 ZIP 含完整 `third_party/`。此前“MSIX 中 0 个 license/notice 文件”的审计阻断项已消除。
- **升级实测**：在已安装 1.2.1.0、证书已受信任的状态下，用非管理员 PowerShell 运行新版 `install-gamebar.ps1`：脚本检测到 1.2.1.0，调用 `Add-AppxPackage -ForceUpdateFromAnyVersion` 成功升级到 **1.2.2.0**（Status Ok）；`LocalState`（crosshair.png、startup.log）仍在。
- **卸载与证书清理实测**（UAC 提升的 PowerShell）：卸载脚本移除 1.2.2.0 包；`CurrentUser` 与 `LocalMachine` 的 `Root`/`TrustedPeople` 中该证书计数都变为 0；LocalState / Settings 也被系统删除（已提前备份，随后已恢复）。文档和卸载脚本已纠正“本地数据会保留”的错误说明。
- **首次/重新安装实测**（UAC 提升）：在包不存在、证书四个存储均为 0 的状态下运行 `install-gamebar.ps1 -TrustCertificate`：脚本打印自签名证书风险与指纹、把证书加入 LocalMachine 的 Root 与 TrustedPeople、安装 1.2.2.0 成功；最终 Status Ok，证书在四个存储均存在。不带 `-TrustCertificate` 且证书未受信任时的提前退出分支由静态检查确认。
- **签名时间戳**：1.2.2 的构建脚本默认给 MSIX 添加 `http://timestamp.digicert.com` 的 RFC3161 时间戳；用 `Get-AuthenticodeSignature` 检查，`Status=Valid` 且 `TimeStamperCertificate` 存在（DigiCert SHA256 RSA4096 Timestamp Responder 2026 1，有效期至 2037-11-05）。
- **同版本保护**：安装 1.2.2.0 后再运行 `install-gamebar.ps1` 会读取 MSIX 内清单版本并直接提示“已安装相同版本，无需重复安装”，退出码 0；不再走到 `Add-AppxPackage` 的同版本 `0x80073CFB` 报错。重新签名后若要同版本重装，仍需先卸载再安装（会删本地数据）。

## 桌面版

- 内置自检 **16/16 通过**（报告：[self-test.txt](self-test.txt)）：
  - 原始 37×19 保持 37×19；原版模式强制 100×100。
  - 合并后的比例缩放：自定义 37×19 的图填宽 56，锁定宽高比，自动得到 56×29（四舍五入）；极小尺寸至少 1×1。
  - 自定义宽高独立设置；锁比例时改宽同步改高、改高同步改宽。
  - 无效数值限制到安全范围；设置 XML 保存并完整读回。
  - 旧版 `<Mode>Percent</Mode><Percent>150</Percent>` 读成 `Mode=Custom`、锁定宽高比；按原图尺寸应用后得到 56×29；再保存时不含 `<Percent>`，重新加载仍为 Custom 56×29。
  - PNG 透明通道、1:1 像素颜色、自定义 2 倍 + 双轴翻转（最近邻）、原版 100×100 位图输出、损坏设置回退。
- 界面自动化走通：首次启动 → 选图 → 各尺寸模式 → 翻转/不透明度/最近邻/穿透 → 重置；覆盖层窗口几何曾用 Win32 `GetWindowRect` 核对（17×17、128×64、240×70、320×160 等）。
- 关闭行为：点设置窗口标题栏 X 后进程数为 0，覆盖层一并消失；`Esc` 不隐藏。
- 最小化：标准标题栏最小化后窗口成为正常最小化窗口、进程存活且响应正常，可恢复到原位置；任务栏按钮可见。此前版本用户已确认任务栏可恢复。
- 托盘：旧版在测试机点「收起到托盘」后其实仍有隐藏进程，但托盘没有可见图标。1.2.0 起全部 `NotifyIcon` 与隐藏逻辑已删除；底部重复的退出/最小化按钮也已删除，只保留「隐藏准星」与「重置调整」。
- 大图标选图：Windows 11 文件对话框原本停在「详细信息」时，后台 UI Automation 日志显示视图名按 `详细信息 → 平铺 → 内容 → 大图标` 变化；之后同一文件夹直接是大图标。截图确认缩略图视图，双击样本 `cross-33.png` 后成功加载为 33×33。
- 合并模式：自动化展开「尺寸模式」下拉，只有「原始尺寸（不缩放）」「自定义尺寸」「原版 100 × 100（强制缩放）」三项，没有「按比例缩放」。
- 旧版迁移实测：用 `Mode=Percent`、`Percent=150`、图片 128×64 的桌面 `settings.xml` 启动，界面直接显示「自定义尺寸」、锁定宽高比、192×96，输出 192×96；文件被回写为 `Mode=Custom`、`CustomWidth=192`、`CustomHeight=96`，不含 `Percent`。

![大图标选图](screenshot-file-picker.png)

## Game Bar 小组件

- 构建：`.NET 9 SDK` + `makeappx` + `osslsigncode` 成功；MSIX 用开发证书签名。
- 激活链路：从早期 `0x80040154` / `0x8007007E` 等问题，到最终 `new XboxGameBarWidget`、`WidgetPage Loaded done` 全程成功。需要的 in-process 类注册、与 Game Bar 7.326.11042.0 对齐的代理接口和 VCLibs 框架依赖均已写入清单。
- **不需要 `GbrtClient.dll`（1.2.1）**：PE 导入表里没有 GbrtClient 导入，`Microsoft.Gaming.XboxGameBar.dll` 的 “GbrtClient.dll” 只是导出模块名。制作了一个同代码、移除 `GbrtClient.dll`、使用独立包名 `FreeCrosshair.GameBarNoGbrtTest` 的测试 MSIX（1.2.1.0），安装后在 Game Bar 里打开「自由准星 NoGbrtTest」，设置面板正常显示。由此确认早期 `0x8007007E` 缺的是 VCLibs 运行库，而非 GbrtClient。测试包随后已卸载。
- 前台功能测试（不带 Game Bar）：默认图片加载、系统选图对话框、自定义宽高和自动锁比例、输出尺寸文本、设置持久化、`SoftwareBitmapSource` 方形预览、1000×1000 网格准星。
- 窗口布局：520×700（客户区约 504×659）时 `viewport=613`、`extent=613`、`scrollable=0`，无纵向滚动条；用户也在 Game Bar 宿主内确认默认窗口无滚动条。
- 预览：184×184 方形舞台 + 暗色渐变背景。曾叠加两条 1px 中心参考线，但偶数像素方框里产生 0.5px 对齐偏移；1.1.2 已移除，随后确认「预览已居中，没有滚动条」。大尺寸图先经 Fant 下采样为 360px 预览位图。
  - 1000×1000 网格图的预览在 184 方形舞台内居中；预览只影响显示，不改实际准星输出。
- 合并模式：1.2.0 的「尺寸模式」下拉只有三个选项；来源 100×100、自定义 100×100 且锁定宽高比时，把宽改成 150，输出文字与高输入框自动显示 150，即 150×150；随后已恢复为 100×100。旧 `Mode=1` 的 Game Bar 本地设置会迁移为 Custom + 锁比例，并在首次读到图片尺寸后计算宽高；这一迁移路径未在真实旧 LocalSettings 上单独走 UI 测试。
- 固定/取消固定：早期用户反馈确认固定后只剩准星、背景透明、设置面板消失，点击穿透已开启，且在全屏独占游戏中看到准星。取消固定恢复 520×700 的逻辑已实现，但未在本轮单独复测。
- 用户确认记录（历史版本）：Game Bar 1.0.9 可打开并固定；1.1.1 无滚动条；1.1.2 预览居中。1.2.0 的合并模式仅在开发者前台页面做了本机实测。1.2.1 的 no-Gbrt 测试包已由用户在 Game Bar 中打开并确认设置面板正常显示。

## 未验证 / 风险

- 其他游戏与反作弊、其他 DPI 与多显示器、ARM64/x86、其他机器的证书安装。
- 桌面版全屏独占显示；真实鼠标拖动；物理快捷键按键。
- 取消固定后窗口尺寸恢复；Game Bar 旧 `Mode=1` 本地设置的迁移端到端流程。
- 不要把本机验证结果外推到所有环境。
