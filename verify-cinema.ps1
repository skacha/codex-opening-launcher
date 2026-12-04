param([Parameter(Mandatory=$true)][string]$Report)
$ErrorActionPreference = 'Stop'
$result = Get-Content -LiteralPath $Report -Raw | ConvertFrom-Json
$visual = $result.visualStatistics
if ($result.outcome -notin @('龙娘动画播完','龙娘同屏接入完成')) { throw ('成片未完整结束：' + $result.outcome) }
if ($visual.renderer -notlike 'Chromium video*' -or $visual.softwareComposition) { throw '没有使用新的成片播放路径。' }
if (-not $visual.autoStarted -or -not $visual.firstFrameShown -or $visual.videoWidth -ne 3840 -or $visual.videoHeight -ne 2160) { throw '自动播放、首帧或 4K 增强成片尺寸不符。' }
if (-not $visual.windowed -and -not $visual.splashFullscreen) { throw '启动视频没有覆盖整块显示器。' }
if ($visual.deferredReveal -and ($visual.visiblePreparationMs -lt 0 -or $visual.visiblePreparationMs -gt 500)) { throw '全屏显示后的首帧等待超过 500 毫秒。' }
if (-not $visual.audioOpened -or -not $visual.audioProgressed -or $visual.audioFallback) { throw '独立音轨没有正常推进。' }
if ($visual.videoMetrics.totalVideoFrames -lt 330 -or $visual.videoMetrics.callbackFps -lt 21) { throw '没有完成原版 24 fps 的足够视频帧，或视频呈现回调明显偏慢。' }
if ($visual.uiCadence.p95FrameMs -gt 50) { throw '界面合成存在持续停顿。' }
if ($result.preview) {
    if ($result.launchRequested) { throw '预览不应启动应用。' }
} else {
    if (-not $result.launchRequested -or -not $result.launchSucceeded -or -not $result.sameMonitor) { throw '正式启动或同屏交接失败。' }
    if ($result.launchAtMs -lt $result.introFinishedAtMs -or $result.introFinishedAtMs -le 0) { throw '应用早于人物演出结束启动。' }
    if ($visual.videoEndedAtMs -le 0 -or $result.launchAtMs -lt $visual.videoEndedAtMs) { throw '应用早于整段成片播放结束启动。' }
    if (-not $visual.liveThumbnail -or $visual.fallback -or -not $visual.appMaximized -or -not $visual.clientWithinWorkArea -or -not $visual.clientAligned) { throw '实时窗口交接、系统最大化或任务栏工作区对齐失败。' }
}
[pscustomobject]@{ 显示器=$result.splashDevice; 预览=$result.preview; 视频回调每秒=[Math]::Round($visual.videoMetrics.callbackFps,2); 解码掉帧=$visual.videoMetrics.droppedVideoFrames; 界面合成每秒=[Math]::Round($visual.uiCadence.fps,2); 界面P95毫秒=[Math]::Round($visual.uiCadence.p95FrameMs,2); 同屏=$result.sameMonitor } | Format-List
Write-Output '成片播放验证通过；帧回调计数并非显示器逐帧实测。'
