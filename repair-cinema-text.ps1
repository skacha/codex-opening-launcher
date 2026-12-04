param(
    [string]$Python = 'F:\Codex\Tools\blender-4.5.9-windows-x64\4.5\python\bin\python.exe',
    [string]$Ffmpeg = 'D:\M3u8Downloader_H\ffmpeg.exe',
    [switch]$ReuseTracking
)
$ErrorActionPreference = 'Stop'
$work = Join-Path $PSScriptRoot 'artifacts\upstream-4k'
$arguments = @((Join-Path $PSScriptRoot 'repair-cinema-text.py'))
if ($ReuseTracking) { $arguments += '--reuse-tracking' }
& $Python @arguments
if ($LASTEXITCODE -ne 0) { throw '文字跟踪或重绘失败，原播放文件未替换。' }
& $Python (Join-Path $PSScriptRoot 'repair-early-cinema.py')
if ($LASTEXITCODE -ne 0) { throw '倾斜段文字修复失败，停止安装。' }
& $Python (Join-Path $PSScriptRoot 'repair-cinema-footers.py')
if ($LASTEXITCODE -ne 0) { throw '页脚锚点跟随修复失败，停止安装。' }
& $Python (Join-Path $PSScriptRoot 'repair-final-transition.py') --refresh-baseline
if ($LASTEXITCODE -ne 0) { throw '末尾界面稳定修复失败，停止安装。' }
if (@(Get-ChildItem -LiteralPath (Join-Path $work 'text-repaired-frames') -Filter '*.png').Count -ne 338) { throw '文字修复帧数不完整。' }
$candidate = Join-Path $work 'startup-4k-text-fixed.mp4'
& $Ffmpeg -hide_banner -loglevel error -y -framerate 24 -i (Join-Path $work 'text-repaired-frames\%08d.png') -i (Join-Path $work 'startup-4k.mp4') -map 0:v:0 -map 1:a:0 -vf 'scale=3840:2160:out_color_matrix=bt709:out_range=tv,format=yuv420p' -c:v libx264 -preset medium -crf 16 -threads 8 -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv -c:a copy -movflags +faststart -t 14.1 $candidate
if ($LASTEXITCODE -ne 0) { throw '文字修复版编码失败。' }
& $Ffmpeg -hide_banner -loglevel error -xerror -i $candidate -f null NUL
if ($LASTEXITCODE -ne 0) { throw '完整解码失败，停止安装。' }
Copy-Item -LiteralPath $candidate -Destination (Join-Path $PSScriptRoot 'assets\upstream-cinema\startup.mp4') -Force
Write-Output '已安装 4K 文字重绘版，音轨和启动入口保留。'
