# Skill Hub

**Windows 本地技能浏览器** · Windows 10 / 11 x64 · [下载 v1.9.3](https://github.com/CMFTman/SkillHub/releases/tag/v1.9.3)

> 💡 本项目由1%灵感+99%token完成

Skill Hub 把散落在不同工具和多层文件夹里的 `SKILL.md` 放在一个窗口里。你可以按安装来源逐层浏览，也可以直接搜索说明正文，找到需要的技能后就地阅读用法。

**全程离线可用**。浏览、搜索和图标匹配都在本机完成，无需账号、API Key 或本地模型。Skill Hub 只读扫描技能目录，不修改原文件，也不执行技能脚本。

## 界面预览

### 卡片视图

先看简介、来源和版本。单击星标收藏常用技能，打开「仅收藏」就能缩小浏览范围。左侧目录树按安装来源展开，选中文件夹后只显示当前层的技能和子文件夹。

![卡片视图，左侧按安装来源展开目录，右侧展示技能简介、来源和版本](docs/screenshots/cards.png)

### 三栏阅读

左侧选来源，中间切换技能，右侧直接阅读原始语言的 Markdown 说明。切换到「资源文件」可定位随技能附带的脚本或模板。长文滚动后，点击右下角的箭头即可回到顶部。

![三栏视图，右侧展示 literature-review 的适用场景、列表和代码示例](docs/screenshots/reader.png)

## 安装与上手

1. 从 [GitHub Releases](https://github.com/CMFTman/SkillHub/releases/tag/v1.9.3) 下载并运行 `SkillHub-Setup.exe`。安装包自带 .NET 桌面运行库，无需安装开发工具。当前版本未签名，Windows 可能提示发布者未知。
2. 首次启动会自动查找 Codex、Agents、Claude Code、Cursor 和 Gemini CLI 的常用技能目录。要添加其他位置，点击右上角齿轮，选择「添加文件夹」，选中最外层目录后点击「保存目录并重新扫描」。
3. 选择「全部技能」，按 `Ctrl + K` 搜索技能名称、简介或正文。例如，输入 `citation` 可以查找提到引用管理的技能。点击卡片查看用法，或从右上角切换到三栏视图。

| 想做什么 | 操作 |
| --- | --- |
| 返回上一级目录 | 按 `Alt + ↑` |
| 找回刚读过的技能 | 打开「最近浏览」 |
| 查看同一技能的不同副本 | 打开「同名与版本」，核对来源和版本 |
| 查看未排版的 Markdown | 在使用说明中点击「查看原文」 |
| 导出技能清单 | 打开设置，选择「导出技能清单 CSV」 |
| 从托盘恢复或退出 | 关闭窗口后，左键单击托盘图标恢复窗口，右键打开菜单退出 |

---

## 🛠️ 从源码构建与运行

### 环境要求

- Windows 10 / 11 (x64)
- .NET 10 SDK
- PowerShell 7

### 构建步骤

仓库已内置所需的 Markdown 渲染组件，**无需联网还原外部 NuGet 包**。在仓库根目录执行以下命令：

```powershell
dotnet restore tests/Tests.csproj --source . -p:NuGetAudit=false
dotnet build tests/Tests.csproj -c Release --no-restore
dotnet run --project SkillHub.csproj -c Release --no-restore
```

---

## 🧪 运行测试

```powershell
# 运行常规测试
dotnet tests/bin/Release/net10.0-windows/Tests.dll

# 运行性能基准测试（需要本机有足够的技能样本）
dotnet tests/bin/Release/net10.0-windows/Tests.dll --bench
```

> [!WARNING]
> **隐私提醒**：测试虽使用临时数据库，但仍会以只读方式扫描本机默认技能目录，并在仓库的上一级目录生成预览截图。这些截图可能包含你的本地路径和技能内容，**请勿直接上传或分享**。

---

## 📦 构建安装程序

### 前置依赖

- 安装 **Inno Setup 7** 及其**简体中文语言包**。
- 构建脚本默认捆绑 `.NET 10.0.13 x64` 的桌面运行时、核心运行时与 `host/fxr`。如需更换版本，请同步修改 `pack/build.ps1` 和 `pack/verify.ps1`。
- 建议将仓库克隆至独立工作目录下的 `work/SkillHub`。

### 执行打包

```powershell
./pack/build.ps1
```

脚本会自动编译安装程序、在独立目录试装测试版，并将最终成品输出至相对仓库根目录的 `../../outputs/SkillHub-Setup.exe`。

> [!NOTE]
> 生成的正式安装包已内置所需运行库，但**未进行代码签名**。

---

## 📂 项目结构与第三方依赖

### 核心模块

| 文件 / 路径 | 职责说明 |
| :--- | :--- |
| `Scanner.cs` / `Sources.cs` / `Search.cs` | 负责目录扫描、来源树构建与全文查询 |
| `Store.cs` / `IndexCodec.cs` | 管理 Windows SQLite 存储与可重建索引（用户数据位于 `%LOCALAPPDATA%\SkillHub`） |
| `Library.cs` / `Reader.cs` / `NativeMarkdown.cs` | 实现 WPF 界面交互与原生 Markdown 渲染 |

### 开源致谢

- [Markdig.Signed 1.3.2](https://github.com/xoofx/markdig) — 随源码提供，遵循 [BSD 许可](lib/Markdig-LICENSE.txt)。
- [FluentWpfCore 滚动组件](https://github.com/TwilightLemon/FluentWpfCore/tree/0ddac19b1033174bdf7d88d692038298b8c7032a) — 已针对本项目适配，遵循 [MIT 许可](lib/FluentWpfCore-LICENSE.txt)。
