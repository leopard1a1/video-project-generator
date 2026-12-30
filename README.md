# 视频工程创建器（video-project-generator）

一个离线、中文界面的 Windows 小工具：按照“视频工程基本样板”的目录约定创建新工程，并允许在程序内设计模板、根据描述生成 `说明.md`，再与样板目录安全地双向适配。首次 GitHub 发布的 `1.0.0` 版本（开发过程文档称为第二版）增加默认工程名称、专属图标、本机快捷方式和本机代码签名支持；当前 `1.1.0` 版本新增系统托盘图标和菜单。

程序是手工复制样板的可选替代方案，不是使用样板的前提。随工程生成的 `说明.md` 保留模板标记，仍可直接阅读、手工编辑或在文本编辑器中查看。

## 功能

- **创建工程**：输入项目名字自动得到 `Video_yyyyMMdd_项目名字` 默认工程名称，也可手动修改或清空；选择保存位置后创建当前模板启用的文件夹和 `说明.md`。
- **模板设计**：维护一套活动模板，编辑当前文件夹及用途、未来可扩展目录、简介和各类规则；多级文件夹支持到任意深度，但必须在表中同时列出其上级目录。
- **生成说明**：`说明.md` 从模板描述生成，而不是把程序里固定的一段文档直接输出。未来扩展目录只出现在说明中，不会自动创建。
- **双向适配**：程序侧模板和关联的样板目录都可以独立修改。程序用“上次同步基线”做三方比较，检测任一侧变化，冲突时展示两边差异，由用户确认以哪一侧为准。
- **安全写入**：写入样板目录前备份原 `说明.md`；不删除非空目录；不删除、不复制样板目录中不属于模板的额外文件；写入失败尽量回滚。
- **程序图标和快捷方式**：exe 与窗口使用视频主题图标；提供脚本在项目根目录和当前用户桌面创建 `视频工程创建器.lnk`。
- **系统托盘图标**：程序运行期间在通知区域显示图标；左键可恢复并激活主窗口，右键菜单支持“显示主窗口”“隐藏到托盘”“退出”。
- **代码签名**：构建脚本在检测到本机签名证书时自动签名；提供本机自签名证书初始化和验证脚本，并保留以后改用 CA 证书/PFX 的签名入口。
- **本地运行**：不联网、不需要管理员权限、运行时不依赖 Python/SDK/NuGet/第三方运行库。
- **不做自动文件分类**：不会按扩展名或内容扫描、移动或自动归类素材。

## 系统要求

- Windows 10 或 Windows 11。
- 程序是 .NET Framework 4.x 的 WinForms 可执行文件，通常无需另装运行库。
- 从源码构建需要系统自带的 .NET Framework 4.x 编译器 `csc.exe`（通常位于 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\`）。
- 本机签名使用系统自带 PowerShell 证书和 Authenticode 命令，不需要 `signtool.exe` 或 Windows SDK。
- `tools\generate_icon.py` 是开发时重新生成图标的可选工具，需要 Python 和 Pillow；构建只使用已提交的 `assets\app.ico`，CI 不依赖 Python。

## 第二版文档

> 版本说明：需求确认稿、PRD 和开发计划中的“第二版”是开发迭代编号；程序文件版本和首次 GitHub Release 统一使用 `1.0.0` / `v1.0.0`。

- [第二版需求确认稿](各版本需求确认稿件/第二版_需求确认稿.md)
- [第二版产品需求文档（PRD）](各版本产品需求文档_PRD/第二版_PRD.md)
- [第二版开发计划](各版本PRD对应的开发计划/第二版_开发计划.md)

## 使用程序

### 1. 创建工程

1. 运行 `dist\VideoProjectGenerator.exe` 或双击“视频工程创建器”快捷方式。
2. 在“创建工程”页填写“项目名字”（例如 `春节短片`）。
3. 工程名称自动显示为 `Video_yyyyMMdd_项目名字`，例如 `Video_20261230_春节短片`；项目名字为空时自动名称为 `Video_yyyyMMdd`。
4. 也可以直接修改或清空工程名称；一旦手动修改或删除，自动生成关闭，之后修改项目名字不会覆盖手动值。
5. 检查保存位置、目标路径和目录结构预览，点击“创建工程”。
6. 成功后可以打开工程文件夹；默认保存位置会记住上次成功使用的目录。

命名规则：

- 日期使用本机本地日期，格式为四位年、两位月、两位日。
- 项目名字用于默认名称时去掉首尾空白，非法文件名字符（`< > : " / \ | ? *`）和控制字符替换为 `_`，并去掉片段末尾的点或空格；不会改写项目名字输入框原文。
- 修改工程名称或清空后，自动生成勾选项会关闭，清空后保持为空。点击“恢复默认名称”重新开启自动生成并按当前日期和项目名字生成。
- 手动输入任何合法的 Windows 文件夹名仍可创建，不强制带 `Video_` 前缀；默认名称也不静默截断过长项目名字，超长由创建校验提示。
- 工程名称会去掉首尾空白，支持中文和空格；不能包含路径分隔符、非法文件名字符、控制字符、Windows 保留设备名，也不能以点或空格结尾。手动删空后直接创建会被拒绝并提示。
- 目标 `<保存位置>\<工程名>` 必须不存在，程序不覆盖、不合并已有目录。
- 保存位置不能是关联样板目录本身或其子目录。
- 只创建当前启用的文件夹和 `说明.md`；`Export`、`Audio`、`Docs` 等未来扩展不创建。
- 模板缺少描述或校验不通过时不能生成工程。
- 写入失败只回滚本次新建的目标根目录，不删除原有文件。
- 项目名字和自动/手动状态只在当前会话使用，不写入本地状态文件。

### 2. 模板编辑器

主窗口“模板设计与同步”页打开模板编辑器：

- “文件夹与未来扩展”页签维护当前启用文件夹（相对路径、用途）和未来扩展（目录名、用途、何时添加）。在表格最后一行直接输入即可新增；选中行后点击按钮删除。
- “标题、说明与规则”页签维护模板名称、文档标题、`说明.md` 自身用途、简介段落、补充约定、使用约定、维护约定，以及标记区块前后的手工正文。
- “预览说明.md”按当前编辑器内容渲染说明；有校验错误时先提示。
- “保存模板”只保存到程序侧，不写样板目录；保存后主窗口显示“程序侧有修改”，需要再到同步预览确认应用。
- “恢复内置模板”先替换编辑器内容，仍要点击保存才改动活动模板。

多级路径示例：`Img` 和 `Img/Thumbs` 两行都必须在当前文件夹表中；只有 `Img/Thumbs` 一行会校验失败。

### 3. 样板目录与同步

在“模板设计与同步”页选择样板目录。首次启动不会写死或扫描任何个人目录，需要用户自行选择；选择后以当前程序模板作为比较基线。

程序保存上次同步快照作为基线，按以下方式比较：

| 程序侧相对基线 | 样板目录相对基线 | 结果 |
| --- | --- | --- |
| 未变 | 未变 | 一致 |
| 有变化 | 未变 | 程序侧有修改，可预览后应用到样板目录 |
| 未变 | 有变化 | 样板目录有修改，可预览后导入程序模板 |
| 有变化 | 有变化且等价 | 两侧已一致，确认后只更新基线 |
| 有变化 | 有变化且不同 | 冲突，显示两份差异，选择以程序为准或以样板为准 |

点击“查看差异并应用…”后：

- 差异列出增加的、移除的、改名（表现为一删一增）的文件夹、用途变化、未来扩展变化、文字规则变化和手工正文变化。
- 只有你在预览窗口点击动作按钮后才会写入；程序没有后台自动监视，也不会不确认就覆盖。
- 应用到样板目录时：创建缺失的当前文件夹、移除模板已删除且为空的目录、写入生成的 `说明.md`。被删目录若非空会阻止写入并保持原样。
- 写入前把旧 `说明.md` 备份到本机 `%LOCALAPPDATA%\VideoProjectGenerator\backups\`；程序状态文件覆盖前也有时间戳备份。
- 样板目录中不相关文件不会被删除、移动或复制到新工程，只在界面提示。
- 样板目录新增了文件夹但说明表没有描述时，状态显示为“不一致”。可选择：
  - 以实际目录为准：打开编辑器草稿，新文件夹用途为空，必须补全后才能保存；保存后应用回样板目录修正说明。
  - 以说明表为准：按说明表补建缺失目录、移除多余空目录并重写 `说明.md`。
  - 用当前程序模板修正样板目录：用程序侧模板重写说明和目录，仍然不会删除非空目录。
- 无法读取 `说明.md`、没有受管区块标记或样板目录不存在时，不自动重写文档；修复目录或重新选择样板目录即可。程序侧模板仍可用于创建工程。

`说明.md` 约定：文件含 `<!-- video-project-generator:begin -->` 和 `<!-- video-project-generator:end -->` 两个 HTML 注释，渲染时不可见。标记内部是程序管理的标准章节；标记外的前置/后置正文会原样保留。手工修改标记内表格可被读回，但请保持标准章节标题、表格列和目录树一致；自由段落请放在标记外。

## 本机签名和发布者信任

当前本地交付的 exe 应使用当前 Windows 用户的自签名代码签名证书签名。证书主题为 `CN=Video Project Generator (Local)`，用途为 Code Signing，RSA 3072/SHA-256；公钥同时安装到当前用户的“受信任的根证书颁发机构”和“受信任的发布者”。私钥保留在当前用户证书存储中，不导出到仓库。

第一次在本机设置：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-local-signing.ps1
```

- 首次运行会创建代码签名证书、把公钥 `.cer` 和说明写到 `%LOCALAPPDATA%\VideoProjectGenerator\signing\`、安装当前用户信任。添加受信任根证书时若 Windows 弹出安全确认，需要用户允许一次。
- 重复运行会复用同一主题的有效证书，不会不断创建新证书；不会导出私钥或 PFX。
- 设置完成后构建并签名：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -RequireSignature
```

- 检查签名状态：

```powershell
Get-AuthenticodeSignature .\dist\VideoProjectGenerator.exe | Format-List Status,StatusMessage,SignerCertificate
```

- `build.ps1` 默认行为：本机存在签名证书/签名参数时自动签名；不存在时给出明确警告，仍构建未签名 exe 以兼容没有私钥的 CI。`-SkipSign` 明确跳过签名；`-RequireSignature` 要求签名有效，否则构建失败。
- 以后改用受公开信任的 CA 代码签名证书时：

```powershell
$env:VPG_SIGN_PFX_PASSWORD = "<通过安全方式设置的临时口令>"
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -RequireSignature -PfxPath "<证书.pfx>" -TimestampServer "<可信时间戳URL>"
Remove-Item Env:\VPG_SIGN_PFX_PASSWORD
```

  也可以把 CA 证书安装到当前用户证书存储后用 `-Thumbprint <指纹>`。不要把私钥、PFX 或口令写进仓库、README 或普通命令参数。`sign.ps1` 在未提供 PFX 口令时会安全提示输入。

签名限制：

- 自签名只对当前电脑/当前用户有效。其他电脑、其他 Windows 账户或 GitHub 下载者如果不导入这张证书的信任，仍可能看到未知发布者；公开分发需要向证书颁发机构取得受信任的代码签名证书并重新签名。
- Authenticode 证明发布者和文件完整性，但不保证消除所有 Windows 附件策略或 SmartScreen 提示；不能以关闭系统安全策略来规避提示。
- 本地签名不写时间戳，允许离线重复构建；CA 证书可通过 `-TimestampServer` 指定时间戳服务。

## 图标和快捷方式

- 图标源生成脚本：`tools\generate_icon.py`（开发时可选），产物为 `assets\app.ico`（16/20/24/32/40/48/64/128/256 像素）和 `assets\app-icon-256.png`。重新生成需要 Python + Pillow；构建只用已提交的 ICO。
- 构建把图标嵌入 exe 的 Win32 图标和托管资源，主窗口、模板编辑器、同步预览及说明预览均使用同一图标。
- 推荐先安装本机可执行副本到 `%LOCALAPPDATA%\Programs\VideoProjectGenerator\`，并创建/更新项目根目录与桌面快捷方式（需先完成签名构建）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install-local.ps1
```

  安装脚本复制已签名的 `dist\VideoProjectGenerator.exe` 和 `SHA256SUMS.txt`，核对哈希一致，并让快捷方式指向安装副本。若项目目录带有 Windows Low Integrity（低位）完整性标签（例如某些沙箱/代理工作区构建产物），从项目目录直接运行可能无法写入通知区域或用户数据目录；安装到普通 LocalAppData 目录后运行可避免该限制。
- 在没有完整性标签的普通目录中，也可以直接创建/更新指向 `dist\VideoProjectGenerator.exe` 的快捷方式：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\create-shortcut.ps1
```

  会在项目根目录和当前用户桌面各创建 `视频工程创建器.lnk`：目标为 `dist\VideoProjectGenerator.exe`，工作目录为 `dist`，图标为 exe，描述为“视频工程创建器”。脚本重复运行会安全更新指向本程序的同名快捷方式；若同名项指向其他程序则警告并保留原项。`.lnk` 不提交 Git；移动项目或在其他电脑克隆后需重新运行脚本。

## 托盘图标

- 主窗口显示后，通知区域立即出现“视频工程创建器”托盘图标；图标复用 `assets\app.ico`，不是单独的新图标。
- 主窗口标题显示程序版本号（例如“视频工程创建器 1.1.0”），可用于确认当前运行的确实是带托盘功能的新版；如果托盘初始化失败，程序会弹出明确错误信息而不是静默忽略。
- 左键单击或双击托盘图标，会显示、还原并激活主窗口。右键菜单提供“显示主窗口”“隐藏到托盘”“退出”。
- “隐藏到托盘”只隐藏主窗口，程序继续运行，任务栏按钮消失；托盘图标保留，可随时恢复。该命令在没有模态对话框时可用。
- 模板编辑器或同步预览等模态对话框打开时，“隐藏到托盘”和“退出”不可用，避免绕过未保存修改确认；此时“显示主窗口”只会激活当前对话框。
- 最小化按钮仍是普通最小化到任务栏；关闭主窗口仍是退出程序并清理托盘图标，不改为后台驻留。
- Windows 11 可能把新托盘图标收进右下角的 `^` 隐藏图标面板，可在面板中调整，或在“设置 → 个性化 → 任务栏 → 其他系统托盘图标”中开启显示。程序不会修改系统全局任务栏设置，也不会开机自启或弹出气泡通知。

## 数据与隐私

程序只使用本机目录：

- `%LOCALAPPDATA%\VideoProjectGenerator\state.json`：活动模板、关联样板目录、同步基线、上次保存位置。
- `%LOCALAPPDATA%\VideoProjectGenerator\backups\`：状态和样板 `说明.md` 的时间戳备份。
- `%LOCALAPPDATA%\VideoProjectGenerator\signing\`：本机签名证书的公钥 `.cer` 和签名信息（`local-signing-info.json`）；不包含私钥。
- 代码签名私钥位于当前用户的 `Cert:\CurrentUser\My` 证书存储；受信任公钥位于当前用户 `Root` 和 `TrustedPublisher`。这些是本机环境配置，不属于项目文件。

程序运行时仍不联网、不收集遥测、不请求管理员权限，也不包含自动提交、上传或云同步。用户确认应用到样板目录时才会写样板文件；创建工程只写用户选择的保存位置并更新本机状态。证书初始化和快捷方式脚本是本机维护动作，不在每次启动程序时执行。

## 已知限制

- 只维护一套活动模板，不做多套命名模板库。
- 模板只定义文件夹和生成的 `说明.md`，不把样板目录中的任意文件当作种子复制到新工程。
- 冲突解决以整侧为准，不做逐字段自动合并；预览会列出双方差异，便于手工调整。
- 不做后台实时监视；在启动、进入相关页面、点击刷新或操作完成后检测。
- 不做文件自动识别、自动分类或自动移动。
- 不做开机自启、托盘气泡、单实例限制、自动更新或安装器；关闭主窗口即退出，不驻留托盘。
- Windows 专用 .NET Framework WinForms 工具；未提供安装器或自动更新。本机自签名不使其他电脑信任该发布者。
- 项目名字为空的自动名称是 `Video_yyyyMMdd`；自动模式下跨本地午夜后会在重新激活窗口、修改项目名字或点击恢复默认时更新日期。
- 不修改、移动或删除任何已有视频素材、PR 工程等业务文件。

## 从源码构建

在项目根目录打开 PowerShell：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

输出：`dist\VideoProjectGenerator.exe`。构建脚本查找系统自带 `csc.exe`，编译 `src\**\*.cs`（含 `AssemblyInfo.cs` 的 1.0.0.0 版本信息），嵌入 `templates\default-template.json` 和 `assets\app.ico`，并把 `assets\app.ico` 作为 Win32 图标。若检测到本机签名证书/参数则自动签名；无证书的默认构建会警告并产出未签名 exe，供无私钥 CI 使用。

- 强制签名构建：`.\build.ps1 -RequireSignature`
- 明确生成未签名构建：`.\build.ps1 -SkipSign`
- CA 证书签名：`.\build.ps1 -RequireSignature -PfxPath "<pfx>" -TimestampServer "<url>"` 或 `-Thumbprint <指纹>`

## 自动测试

核心测试（不需要 E 盘样板，不访问桌面）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1
```

如要额外核对指定样板文件是否与程序生成正文一致（忽略新增的不可见标记）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1 -TemplateReadme "<样板目录>\说明.md"
```

核心测试覆盖模板生成/解析往返、默认工程名称格式与文件名安全处理、创建与校验、说明错误处理、状态损坏保护、双向同步、冲突、非空目录保护和不一致状态。

界面冒烟测试在本进程内创建真实 WinForms 窗体，验证主窗口、新增项目名字/工程名称字段的自动、手动修改、清空、恢复默认联动、窗口图标、托盘图标与菜单、隐藏/恢复、模态状态保护和退出清理，以及模板编辑器、同步预览可创建、可交互并保存，并在 `tests\bin\ui-screens\` 输出窗口截图（该目录被 Git 忽略）。Windows CI 会在核心测试之后运行该冒烟测试：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-ui-smoke.ps1
```

本机签名、信任、图标和快捷方式验收（只在本机环境执行，CI 不运行）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\verify-local-setup.ps1
```

该脚本检查证书在 `CurrentUser\My` 并有私钥/Code Signing 用途、公钥在 `Root` 和 `TrustedPublisher`、exe 签名为 `Valid` 且签名者指纹匹配、ICO 尺寸齐全、两处 `.lnk` 的目标/工作目录/图标/描述正确。

## 项目结构

```text
video-project-generator/
├─ src/
│  ├─ Program.cs / MainForm.cs / TemplateEditorForm.cs / SyncPreviewForm.cs
│  ├─ AppIcon.cs / TrayIconController.cs / AssemblyInfo.cs
│  └─ Core/
│     ├─ TemplateModel.cs / TemplateValidator.cs
│     ├─ MarkdownTemplateCodec.cs
│     ├─ DefaultTemplate.cs / ProjectCreator.cs / ProjectNameBuilder.cs
│     ├─ TemplateDirectoryInspector.cs / TemplateSyncService.cs
│     └─ AppStateStore.cs
├─ templates/default-template.json
├─ assets/app.ico / app-icon-256.png
├─ tools/generate_icon.py
├─ scripts/setup-local-signing.ps1 / sign.ps1 / create-shortcut.ps1 / install-local.ps1
├─ tests/
├─ 各版本需求确认稿件/第二版_需求确认稿.md
├─ 各版本产品需求文档_PRD/第二版_PRD.md
├─ 各版本PRD对应的开发计划/第二版_开发计划.md
├─ .github/workflows/windows-ci.yml
├─ build.ps1
└─ dist/（构建产物，Git 忽略）
```

## GitHub 与 CI

- 源码仓库只跟踪源码、模板/图标资源、测试、构建脚本和文档；`dist/`、`tests/bin/`、`*.exe`、`*.lnk`、证书/私钥/PFX 材料被 `.gitignore` 排除。
- 推送到 GitHub 后，`.github/workflows/windows-ci.yml` 会在 push、pull request 和手动触发时运行核心测试、界面冒烟测试、构建 exe，并上传 `VideoProjectGenerator` 构建产物；不会自动发布 Release。
- Actions 运行环境没有本机私钥，上传的产物是**未签名测试产物**；可直接下载用于功能测试。要公开分发并消除陌生电脑的未知发布者提示，需另行取得 CA 证书并在受控环境签名后再发布。
- 测试不依赖本机 E 盘样板、本机用户状态、证书或快捷方式；本机签名验收脚本不进入 CI 必需步骤。
- 仓库使用 `main` 分支；提交身份只配置在该仓库本地（作者名 `leopard1a1`，邮箱使用 GitHub noreply 地址），不修改全局 Git 配置。推送到 GitHub 时由 Git Credential Manager 完成当前用户的浏览器授权。

## 发布版本

- 首次 GitHub 发布：`v1.0.0`，程序文件版本为 `1.0.0.0`。
- 当前 GitHub 发布：`v1.1.0`，程序文件版本为 `1.1.0.0`，新增系统托盘图标和菜单；保留 `v1.0.0` 发布和附件不变。
- Release 附件包含本机有效自签名的 `VideoProjectGenerator.exe` 和 `SHA256SUMS.txt`；源码 zip/tar.gz 由 GitHub 自动提供。
- 附件使用本机自签名证书，只在当前构建者的电脑受信任；其他电脑下载后仍可能显示未知发布者，请用 SHA-256 校验文件完整性。
- Release 位于仓库的 Releases 页面；仓库当前为私有，只有有权限访问仓库的人可以下载。

## 许可证

本项目采用 [MIT License](LICENSE)。Copyright (c) 2026 leopard1a1。
