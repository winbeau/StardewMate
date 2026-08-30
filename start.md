你正在 WSL 中运行，但要协作开发一个 Windows 原生的 Stardew Valley SMAPI Mod。



重要环境边界：

- Codex CLI 当前运行在 WSL。

- 源码项目位于 Windows 文件系统，并以 /mnt/c/... 路径从 WSL 访问。

- 不要在 ~/、/home 或 Linux 文件系统中新建副本。

- 不要用 Linux 的 dotnet 构建、部署或启动游戏。

- 需要构建、安装 NuGet、复制 Mod 文件时，使用 powershell.exe 调用 Windows PowerShell；游戏由 Windows Visual Studio 的 F5 / SMAPI 启动。

- 不要从 WSL 启动 Steam、Stardew Valley 或 StardewModdingAPI.exe。

- Git 可以在当前 WSL 项目目录中运行，但不要擅自创建 GitHub 远程仓库或推送，先征求我的确认。



项目：

- 名称：StardewMate

- 类型：C# SMAPI Mod

- 目标框架：net6.0

- Windows 游戏目录：D:\Steam\steamapps\common\Stardew Valley

- 未来方向：联机 AI 农场伙伴；当前只做最小 Hello World 骨架。

- 不使用 .NET Framework，也不使用 net8/net9/net10。

- 不接 LLM、数据库、Harmony、Content Patcher 或复杂 NPC 框架。



先执行的任务：

1. 确认当前目录或其上级目录中是否有 StardewMate.sln。

   - 若没有，询问我 Windows 项目的实际路径；不要自行在 WSL 家目录创建项目。

   2. 检查 StardewMate.csproj 是否为 net6.0。

   3. 添加 Pathoschild.Stardew.ModBuildConfig NuGet 包。

   4. 创建 manifest.json：

      - Name: StardewMate

         - Author: genev

            - UniqueID: genev.StardewMate

               - EntryDll 必须和实际 DLL 一致。

               5. 创建最小 ModEntry.cs：

                  - 游戏启动时输出 “StardewMate loaded.”

                     - 存档载入时区分房主与农场工，并记录日志。

                     6. 提供一个从 WSL 调用 Windows PowerShell 构建的命令，但不要部署或启动游戏，直到我确认 SMAPI 已安装。

                     7. 创建适合 C# Mod 的 .gitignore。

                     8. 每一步简短说明目的；先完成可编译、可加载的最小骨架，不要提前实现联机 NPC。
