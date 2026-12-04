param([string]$Ffmpeg='D:\M3u8Downloader_H\ffmpeg.exe', [string]$Python='F:\Codex\Tools\blender-4.5.9-windows-x64\4.5\python\bin\python.exe')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
if (-not ('VoiceProcessor' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'VoiceProcessor.cs') }
$folder=Join-Path $PSScriptRoot 'artifacts\cinema-narration'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$texts=@('Codex. Initialization sequence engaged.','Neural link established.','Codex startup complete. Welcome to Codex.')
$starts=@(0.6,5.4,9.0)
$synth=[System.Speech.Synthesis.SpeechSynthesizer]::new()
$metrics=@()
try {
    $synth.SelectVoice('Microsoft Zira Desktop');$synth.Rate=0;$synth.Volume=100
    for($i=0;$i -lt 3;$i++) {
        $raw=Join-Path $folder "raw-$i.wav";$cue=Join-Path $folder "cue-$i.wav"
        $synth.SetOutputToWaveFile($raw);$synth.Speak($texts[$i]);$synth.SetOutputToNull()
        $m=[VoiceProcessor]::Process($raw,$cue)
        if($starts[$i]+$m.Seconds -gt 13.7) { throw '播报超出片尾渐出范围。' }
        $metrics+= [pscustomobject]@{Text=$texts[$i];Start=$starts[$i];Seconds=$m.Seconds;Peak=$m.OutputPeak}
    }
} finally { $synth.Dispose() }
$original=Join-Path $PSScriptRoot 'artifacts\upstream-4k\original-with-audio.mp4'
# 原配乐不做侧链、归一化或额外淡出；只处理独立人声。
$backup=Join-Path $folder 'soundtrack-before-narration.wav'
if(Test-Path $backup) { $original=$backup }
& $Ffmpeg -hide_banner -loglevel error -y -i $original -map 0:a:0 -ar 48000 -ac 2 -c:a pcm_s16le (Join-Path $folder 'original-unity.wav')
if($LASTEXITCODE -ne 0) { throw '原声读取失败。' }
$filter='[0:a]afade=t=in:d=0.025,adelay=600:all=1[v0];[1:a]afade=t=in:d=0.025,adelay=5400:all=1[v1];[2:a]afade=t=in:d=0.025,adelay=9000:all=1[v2];[v0][v1][v2]amix=inputs=3:duration=longest:normalize=0,apad,atrim=duration=14.1,aresample=48000,afade=t=out:st=13.7:d=0.4[audio]'
& $Ffmpeg -hide_banner -loglevel error -y -i (Join-Path $folder 'cue-0.wav') -i (Join-Path $folder 'cue-1.wav') -i (Join-Path $folder 'cue-2.wav') -filter_complex $filter -map '[audio]' -c:a pcm_s16le -ac 2 (Join-Path $folder 'narration-only.wav')
if($LASTEXITCODE -ne 0) { throw '独立人声生成失败。' }
& $Python (Join-Path $PSScriptRoot 'mix-cinema-voice.py') $folder
if($LASTEXITCODE -ne 0) { throw '原声单位增益混音失败。' }
$metrics | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $folder '播报方案.json') -Encoding UTF8
Write-Output '三句英文机械人声和原声混音已生成。'
