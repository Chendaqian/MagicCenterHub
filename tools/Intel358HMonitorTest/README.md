# 358H 硬件探针与 LibreHardwareMonitor 补丁

MagicCenterHub 和探针共同引用 `packages/MagicCenterHub.LibreHardwareMonitorLib.0.9.7-pre767.gt1.nupkg`。项目直接还原本地包即可。目标为 Windows x64 和 .NET 8，管理员权限下通过已安装的 [PawnIO 签名驱动](https://pawnio.eu/) 读取温度。

## 核显温度来源

[上游 PR #2332](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/pull/2332/files) 增加了 Panther Lake 的 CPU 支持。在本机，原版 pre767 和独立测试的 pre794 都能读取 B390 频率，但 Intel 图形遥测未报告温度支持，专用温度枚举返回 0 个传感器。

[源码补丁](LibreHardwareMonitor-pre767.patch) 以 [LibreHardwareMonitor e68a7ef](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/e68a7ef7326fa875210e89e1402d93a45ffe4d3e) 为基线，沿用 [MPL-2.0](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/e68a7ef7326fa875210e89e1402d93a45ffe4d3e/LICENSE)。补丁校正原生布尔字段宽度，优先使用图形遥测或专用 GPU 温度传感器。仅当 CPU 为 Panther Lake 且核显硬件 ID 为 `8086:B080` 时，才会尝试通过 [IntelMCHBAR 官方模块](https://github.com/namazso/PawnIO.Modules/blob/0.2.12/IntelMCHBAR.p) 读取 GT 热状态。模块只读。状态有效时，使用 TjMax 减去 GT 温差，向应用提供 `GpuIntel / Temperature / GPU Core`。无效读数不会使用 CPU 温度填充。

## 本机对照

2026-12-12，Core Ultra X7 358H，Intel Arc B390 驱动 `32.0.101.9034`，PawnIO `2.2.0.0`。HWiNFO 的 `CPU GT Cores (Graphics)` 是旧版悬浮窗首先匹配的读数。另有一条 `GPU Core Temperature` 位于核显设备组。

| 40 组同步采样 | 空闲和短时负载范围 |
|---|---|
| 修订版 LibreHardwareMonitor 的 GPU Core | 41–53 °C |
| HWiNFO 的 CPU GT Cores (Graphics) | 41–53 °C |
| HWiNFO 的 GPU Core Temperature | 41–52 °C |
| 核显频率 | 900–2500 MHz |

35 组 GT 读数相差不超过 1 °C。两个采集器的刷新时刻不同，负载切换期间可能短暂偏离。对照记录位于本机 `logs/LhmDebug/compare-lhm-gt.log`，应用和常规探针均通过 LibreHardwareMonitor 取数。

## 复测

在仓库根目录用管理员 PowerShell 7 运行。默认采样 20 轮，每轮间隔约 3 秒。探针会覆盖 `logs/358h-admin.csv`、`358h-admin.report.txt` 和对应控制台日志。检查 CPU Package 温度、同一核显的 GPU Core 温度与频率是否都持续有值。磁盘首次采样用于建立基线。

```powershell
$ErrorActionPreference = 'Stop'
dotnet build tools/Intel358HMonitorTest/Intel358HMonitorTest.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
pwsh -NoProfile -File tools/Intel358HMonitorTest/Run-Probe.ps1 -SampleCount 20
if ($LASTEXITCODE -ne 0) { throw 'Probe failed' }
```

## 从源码重建本地包

使用 PowerShell 7.4 或更高版本、Git 和 .NET 9 SDK 或更高版本。上游源码需要较新的 C# 编译器。以下命令在独立目录中获取固定提交，校验官方模块，并将重建的包输出到 `logs/LhmRebuild/packages`。修改补丁后应更新包版本以及两个项目中的引用，避免 NuGet 复用同版本缓存。

```powershell
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$revision = 'e68a7ef7326fa875210e89e1402d93a45ffe4d3e'
$patch = (Resolve-Path 'tools/Intel358HMonitorTest/LibreHardwareMonitor-pre767.patch').Path
$root = New-Item -ItemType Directory -Force -Path logs/LhmRebuild
$source = Join-Path $root.FullName 'source'
if (!(Test-Path $source)) {
    git clone --filter=blob:none --no-checkout https://github.com/LibreHardwareMonitor/LibreHardwareMonitor.git $source
    git -C $source checkout --detach $revision
    git -C $source apply $patch
}
if ((git -C $source rev-parse HEAD) -ne $revision) { throw 'Unexpected revision' }
git -C $source apply --reverse --check $patch
$archive = Join-Path $root.FullName 'modules.zip'
Invoke-WebRequest -Uri 'https://github.com/namazso/PawnIO.Modules/releases/download/0.2.12/release_0_2_12.zip' -OutFile $archive
if ((Get-FileHash -LiteralPath $archive).Hash -ne '09698897ce19b92f1043a2e322cfcf0b1fe823e0b576971b178a65244fb0af9d') {
    throw 'PawnIO module archive checksum mismatch'
}
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    $target = Join-Path $source 'LibreHardwareMonitorLib/Resources/PawnIo/IntelMCHBAR.bin'
    [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('IntelMCHBAR.bin'), $target, $true)
} finally {
    $zip.Dispose()
}
$project = Join-Path $source 'LibreHardwareMonitorLib/LibreHardwareMonitorLib.csproj'
dotnet pack $project -c Release -p:TargetFrameworks=net8.0 -p:RuntimeIdentifiers=win-x64 -p:RuntimeIdentifier=win-x64 -p:Platform=x64 -p:GeneratePackageOnBuild=false -p:Version=0.9.7-pre767.gt1 -p:PackageId=MagicCenterHub.LibreHardwareMonitorLib -p:LangVersion=preview -p:RestoreSources=https://api.nuget.org/v3/index.json -o logs/LhmRebuild/packages
```
