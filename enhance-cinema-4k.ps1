param(
    [string]$Ffmpeg = 'D:\M3u8Downloader_H\ffmpeg.exe',
    [string]$Upscaler = 'F:\Codex\Tools\realesrgan-ncnn-vulkan-20220424\realesrgan-ncnn-vulkan.exe'
)
$ErrorActionPreference = 'Stop'
$media = Join-Path $PSScriptRoot 'assets\upstream-cinema'
$work = Join-Path $PSScriptRoot 'artifacts\upstream-4k'
$inputFrames = Join-Path $work 'source-frames'
$outputFrames = Join-Path $work 'enhanced-frames'
$source = Join-Path $work 'original-with-audio.mp4'
foreach ($tool in @($Ffmpeg,$Upscaler)) { if (-not (Test-Path -LiteralPath $tool)) { throw ('找不到工具：'+$tool) } }
foreach ($folder in @($work,$inputFrames,$outputFrames)) { New-Item -ItemType Directory -Path $folder -Force | Out-Null }
# 固定保存导入后的 1080p 原片；重复运行不拿已放大的版本再次增强。
if (-not (Test-Path -LiteralPath $source)) { Copy-Item -LiteralPath (Join-Path $media 'startup.mp4') -Destination $source }
& $Ffmpeg -hide_banner -loglevel error -y -i $source -map 0:v:0 -vsync 0 (Join-Path $inputFrames '%08d.png')
if ($LASTEXITCODE -ne 0) { throw '原片拆帧失败。' }
& $Upscaler -i $inputFrames -o $outputFrames -n realesr-animevideov3 -s 2 -m (Join-Path (Split-Path $Upscaler) 'models') -t 512 -j 1:2:2 2> (Join-Path $work 'upscale.log')
if ($LASTEXITCODE -ne 0) { throw '动画超分辨率处理失败，原播放文件未替换。' }
$count = @(Get-ChildItem -LiteralPath $inputFrames -Filter '*.png').Count
$enhancedCount = @(Get-ChildItem -LiteralPath $outputFrames -Filter '*.png').Count
if ($count -ne 338 -or $enhancedCount -ne $count) { throw '帧数量不匹配，停止安装。' }
# 超分辨率线条混合 20% 原始放大纹理；保留 24 fps 原时序，不插帧或改运镜。
$filter = '[0:v]format=gbrp[ai];[1:v]scale=3840:2160:flags=lanczos,format=gbrp[base];[ai][base]blend=all_expr=A*0.8+B*0.2,scale=3840:2160:out_color_matrix=bt709:out_range=tv,format=yuv420p[v]'
$candidate = Join-Path $work 'startup-4k.mp4'
& $Ffmpeg -hide_banner -loglevel error -y -framerate 24 -i (Join-Path $outputFrames '%08d.png') -i $source -filter_complex $filter -map '[v]' -map 1:a:0 -c:v libx264 -preset slow -crf 16 -threads 8 -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv -c:a copy -movflags +faststart -t 14.1 $candidate
if ($LASTEXITCODE -ne 0) { throw '4K 视频编码失败，原播放文件未替换。' }
& $Ffmpeg -hide_banner -loglevel error -xerror -i $candidate -f null NUL
if ($LASTEXITCODE -ne 0) { throw '4K 视频完整解码失败，停止安装。' }
& $Ffmpeg -hide_banner -loglevel error -y -i $candidate -frames:v 1 (Join-Path $work 'poster-4k.png')
if ($LASTEXITCODE -ne 0) { throw '4K 封面提取失败。' }
Copy-Item -LiteralPath $candidate -Destination (Join-Path $media 'startup.mp4') -Force
Copy-Item -LiteralPath (Join-Path $work 'poster-4k.png') -Destination (Join-Path $media 'poster.png') -Force
Write-Output '已安装 3840×2160 / 24 fps 增强版，保留原音轨及其渐入渐出。'
