# Skill Hub

**Windows 本地技能浏览器 · v1.9.3**

Skill Hub 递归查找本机的 `SKILL.md`，按安装来源展示目录树。支持卡片和三栏视图、全文搜索、收藏、版本对照、Markdown 阅读与资源文件浏览。软件只读取技能目录，不运行其中的脚本。日常浏览不需要账号、网络、API Key 或本地模型。

## 快速开始

在 Windows 10/11 x64 安装 .NET 10 SDK 和 PowerShell 7。在仓库根目录运行以下命令。源代码已包含构建所需的 Markdown 组件，无需在线还原外部 NuGet 包。

```powershell
dotnet restore tests/Tests.csproj --source . -p:NuGetAudit=false
dotnet build tests/Tests.csproj -c Release --no-restore
dotnet run --project SkillHub.csproj -c Release --no-restore
```

首次启动后，在右上角齿轮中添加本地文件夹。按 Ctrl + K 搜索，按 Alt + ↑ 返回上一级。窗口关闭后会收起到托盘，右键托盘图标即可退出。

## 测试

```powershell
dotnet tests/bin/Release/net10.0-windows/Tests.dll
dotnet tests/bin/Release/net10.0-windows/Tests.dll --bench
```

测试使用临时数据库，也会只读扫描本机默认技能目录，并在仓库的上一级生成预览图。性能测试需要本机有足够的技能样本。测试截图可能含本地路径和技能内容，请勿直接上传。

## 构建安装程序

安装 Inno Setup 7 和简体中文语言包。构建脚本默认使用 .NET 10.0.13 x64 的桌面运行时、核心运行时和 host/fxr。如需更换版本，请同步修改 `pack/build.ps1` 和 `pack/verify.ps1`。建议将仓库克隆到独立目录下的 `work/SkillHub`。

```powershell
./pack/build.ps1
```

脚本会编译安装程序、在独立目录试装测试版，并将正式安装程序写入相对仓库根目录的 `../../outputs/SkillHub-Setup.exe`。正式安装包自带运行库，未签名。

## 代码与依赖

- `Scanner.cs`、`Sources.cs`、`Search.cs` 管理目录、来源树和查询。
- `Store.cs`、`IndexCodec.cs` 管理 Windows SQLite 数据和可重建的索引。用户数据存放于 `%LOCALAPPDATA%\SkillHub`。
- `Library.cs`、`Reader.cs`、`NativeMarkdown.cs` 等实现 WPF 界面与原生 Markdown 渲染。
- [Markdig.Signed 1.3.2](https://github.com/xoofx/markdig) 随源码提供，见 [BSD 许可](lib/Markdig-LICENSE.txt)。
- [FluentWpfCore 滚动组件](https://github.com/TwilightLemon/FluentWpfCore/tree/0ddac19b1033174bdf7d88d692038298b8c7032a) 已适配本项目，见 [MIT 许可](lib/FluentWpfCore-LICENSE.txt)。
