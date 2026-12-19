```markdown
> 💡 本项目由1%灵感+99%token完成  
> 📦 最新版本下载：[Skill Hub v1.9.3 Release](https://github.com/CMFTman/SkillHub/releases/tag/v1.9.3)

# Skill Hub

**Windows 本地技能浏览器 · v1.9.3**

Skill Hub 是一款轻量级的 Windows 本地工具，可递归查找本机中的 `SKILL.md` 文件，并按安装来源自动整理目录树。软件坚持**只读、离线、零依赖**原则：仅读取技能目录，绝不执行其中的任何脚本；日常使用无需账号、网络、API Key 或本地模型。

---

## ✨ 核心特性

- **来源目录树**：自动递归扫描本地 `SKILL.md`，按安装来源清晰归类。
- **双视图切换**：支持**卡片视图**与**三栏视图**，适配不同浏览习惯。
- **高效检索与管理**：内置全文搜索、收藏夹及版本对照功能。
- **原生阅读体验**：提供流畅的原生 Markdown 阅读与配套资源文件浏览。
- **安全与隐私**：纯本地只读访问，不运行技能脚本，不联网上报数据。

---

## 🚀 下载与使用

### 直接安装（推荐普通用户）

前往 [GitHub Releases (v1.9.3)](https://github.com/CMFTman/SkillHub/releases/tag/v1.9.3) 下载安装程序即可使用。

### 上手指南

1. 首次启动后，点击右上角 **齿轮图标** 添加需要扫描的本地文件夹。
2. 关闭主窗口后程序会最小化至系统托盘，**右键点击托盘图标**即可彻底退出。

### 常用快捷键

| 快捷键 | 功能说明 |
| :--- | :--- |
| `Ctrl + K` | 打开全局搜索 |
| `Alt + ↑` | 返回上一级目录 |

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
```
