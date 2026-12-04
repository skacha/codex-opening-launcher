param([string]$Ffmpeg='D:\M3u8Downloader_H\ffmpeg.exe')
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'build-cinema-narration.ps1') -Ffmpeg $Ffmpeg
$media=Join-Path $PSScriptRoot 'assets\upstream-cinema'
$work=Join-Path $PSScriptRoot 'artifacts\cinema-narration'
$candidate=Join-Path $work 'startup-narrated.mp4'
# 只重新封装音轨，保持当前已修复视频的画面码流。
& $Ffmpeg -hide_banner -loglevel error -y -i (Join-Path $media 'startup.mp4') -i (Join-Path $work 'soundtrack.wav') -map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 192k -movflags +faststart -t 14.1 $candidate
if($LASTEXITCODE -ne 0) {throw '人声视频封装失败。'}
& $Ffmpeg -hide_banner -loglevel error -xerror -i $candidate -f null NUL
if($LASTEXITCODE -ne 0) {throw '混音版完整解码失败。'}
if(-not (Test-Path (Join-Path $work 'soundtrack-before-narration.wav'))) { Copy-Item (Join-Path $media 'soundtrack.wav') (Join-Path $work 'soundtrack-before-narration.wav') }
Copy-Item $candidate (Join-Path $media 'startup.mp4') -Force
Copy-Item (Join-Path $work 'soundtrack.wav') (Join-Path $media 'soundtrack.wav') -Force
Write-Output '原声加英文机械播报已接入，PCM 与 MP4 回退音轨同步。'
