param(
    [string]$Source,
    [string]$Ffmpeg = 'D:\M3u8Downloader_H\ffmpeg.exe'
)
$ErrorActionPreference = 'Stop'
$revision = 'c63a203e5857e85fb3c8a9891eddb570e7a27b54'
$expectedHash = 'A322C9947E6486C887CDC0BA913BBE57476B230ABF45D85D95D86BCE3898CFCD'
$target = Join-Path $PSScriptRoot 'assets\upstream-cinema'
New-Item -ItemType Directory -Path $target -Force | Out-Null
if (-not $Source) {
    $Source = Join-Path $PSScriptRoot 'artifacts\dragon-codex-original.mp4'
    New-Item -ItemType Directory -Path (Split-Path $Source) -Force | Out-Null
    Invoke-WebRequest -UseBasicParsing -Uri "https://raw.githubusercontent.com/yushua0808-cpu/dragon-codex-boot/$revision/media/startup.mp4" -OutFile $Source
}
if ((Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash -ne $expectedHash) { throw '原视频哈希与固定版本不符，停止导入。' }
if (-not (Test-Path -LiteralPath $Ffmpeg)) { throw '找不到 FFmpeg，请传入 -Ffmpeg 的绝对路径。' }
# 仅处理原音轨的响度和首尾包络；完整保留原版画面、帧率及原有声音内容。
& $Ffmpeg -hide_banner -loglevel error -y -i $Source -map 0:a:0 -af 'loudnorm=I=-14:TP=-1:LRA=9,aresample=48000,afade=t=in:st=0:d=0.5:curve=qsin,afade=t=out:st=12.9:d=1.2:curve=qsin,apad,atrim=duration=14.1' -ac 2 -c:a pcm_s16le (Join-Path $target 'soundtrack.wav')
if ($LASTEXITCODE -ne 0) { throw '原音轨处理失败。' }
& $Ffmpeg -hide_banner -loglevel error -y -i $Source -i (Join-Path $target 'soundtrack.wav') -map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 192k -movflags +faststart -t 14.1 (Join-Path $target 'startup.mp4')
if ($LASTEXITCODE -ne 0) { throw '视频封装失败。' }
& $Ffmpeg -hide_banner -loglevel error -y -i $Source -frames:v 1 (Join-Path $target 'poster.png')
if ($LASTEXITCODE -ne 0) { throw '封面提取失败。' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'assets\cinema\UPSTREAM-MEDIA-NOTICE.md') -Destination (Join-Path $target 'MEDIA_NOTICE.md') -Force
Write-Output '已导入原版 1080p / 24 fps 动画和原音轨，已处理响度与渐入渐出。'
