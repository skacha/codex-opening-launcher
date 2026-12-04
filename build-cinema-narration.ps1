param([string]$Ffmpeg='D:\M3u8Downloader_H\ffmpeg.exe', [string]$Python='F:\Codex\Tools\blender-4.5.9-windows-x64\4.5\python\bin\python.exe')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
if (-not ('VoiceProcessor' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'VoiceProcessor.cs') }
if (-not ('SpeechWordTiming' -as [type])) {
    $speechReferences=@('System.Speech')
    if($PSVersionTable.PSVersion.Major -ge 6) { $speechReferences+=@('System.Collections','System.Threading') }
    Add-Type -Path (Join-Path $PSScriptRoot 'SpeechWordTiming.cs') -ReferencedAssemblies $speechReferences
}
$folder=Join-Path $PSScriptRoot 'artifacts\cinema-narration'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$texts=@('Welcome to Codex. Initializing systems.','Systems synchronized.','All systems are online and at your service.')
$starts=@(0.6,5.4,9.0)
$synth=[System.Speech.Synthesis.SpeechSynthesizer]::new()
$metrics=@()
try {
    $synth.SelectVoice('Microsoft Zira Desktop');$synth.Rate=0;$synth.Volume=100
    for($i=0;$i -lt 3;$i++) {
        $raw=Join-Path $folder "raw-$i.wav";$cue=Join-Path $folder "cue-$i.wav"
        $synth.SetOutputToWaveFile($raw);$words=[SpeechWordTiming]::Speak($synth,$texts[$i]);$synth.SetOutputToNull()
        $m=[VoiceProcessor]::Process($raw,$cue)
        if($i -eq 2) {
            # 第 296 帧出现第一束扩散光波；补偿机械处理的时长变化后对齐 and。
            $targetFrame=296;$targetSeconds=$targetFrame/24.0
            $phrasePosition=$texts[$i].IndexOf('and at your service',[StringComparison]::Ordinal)
            $mark=$words | Where-Object CharacterPosition -eq $phrasePosition | Select-Object -First 1
            if(-not $mark -or $m.SourceSeconds -le 0) { throw '没有找到末句 and 的有效语音边界。' }
            $scale=$m.Seconds/$m.SourceSeconds
            $andOffset=$mark.Seconds*$scale
            # 在单词边界插入 0.4 秒静音，只提前前半句，后半句继续对齐光波。
            $pauseSeconds=0.4
            $pauseAt=$andOffset
            $pauseEndFade=[Math]::Max(0,$pauseAt-0.005)
            $culture=[Globalization.CultureInfo]::InvariantCulture
            $cut=$pauseAt.ToString('0.000000000',$culture)
            $fade=$pauseEndFade.ToString('0.000000000',$culture)
            $paused=Join-Path $folder 'cue-2-paused.wav'
            $pauseFilter="[0:a]asplit=2[a][b];[a]atrim=end=$cut,asetpts=PTS-STARTPTS,afade=t=out:st=${fade}:d=0.005[first];anullsrc=r=48000:cl=stereo,atrim=duration=0.4,asetpts=PTS-STARTPTS[pause];[b]atrim=start=$cut,asetpts=PTS-STARTPTS,afade=t=in:d=0.005[last];[first][pause][last]concat=n=3:v=0:a=1[audio]"
            & $Ffmpeg -hide_banner -loglevel error -y -i $cue -filter_complex $pauseFilter -map '[audio]' -ar 48000 -ac 2 -c:a pcm_s16le $paused
            if($LASTEXITCODE -ne 0) {throw '末句停顿生成失败。'}
            Copy-Item -LiteralPath $paused -Destination $cue -Force
            $andOffset+=$pauseSeconds
            $m.Seconds+=$pauseSeconds
            $starts[$i]=[Math]::Round(($targetSeconds-$andOffset)*1000)/1000
            if($starts[$i] -lt $starts[1]+$metrics[1].Seconds+.2) {throw '末句对齐后与同步播报重叠。'}
            $actual=$starts[$i]+$andOffset
            if([Math]::Abs($actual-$targetSeconds) -gt 1/24.0) {throw 'and 与光波的对齐误差超过一帧。'}
            [pscustomobject]@{TargetFrame=$targetFrame;TargetSeconds=$targetSeconds;AndOffset=$andOffset;CueStart=$starts[$i];PauseSeconds=$pauseSeconds;PauseStart=($starts[$i]+$pauseAt);ActualAndSeconds=$actual;ErrorMilliseconds=($actual-$targetSeconds)*1000;CueEnd=($starts[$i]+$m.Seconds)} | ConvertTo-Json | Set-Content (Join-Path $folder 'lightwave-alignment.json') -Encoding UTF8
        }
        if($starts[$i]+$m.Seconds -gt 13.7) { throw '播报超出片尾渐出范围。' }
        $metrics+= [pscustomobject]@{Text=$texts[$i];Start=$starts[$i];Seconds=$m.Seconds;Peak=$m.OutputPeak}
        if($i -eq 2) { $words | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $folder 'last-cue-words-raw.json') -Encoding UTF8; [pscustomobject]@{SourceSeconds=$m.SourceSeconds;ProcessedSeconds=($m.Seconds-$pauseSeconds);PauseSeconds=$pauseSeconds;CueSeconds=$m.Seconds} | ConvertTo-Json | Set-Content (Join-Path $folder 'last-cue-duration.json') -Encoding UTF8 }
    }
} finally { $synth.Dispose() }
$original=Join-Path $PSScriptRoot 'artifacts\upstream-4k\original-with-audio.mp4'
# 原配乐不做侧链、归一化或额外淡出；只处理独立人声。
$backup=Join-Path $folder 'soundtrack-before-narration.wav'
if(Test-Path $backup) { $original=$backup }
& $Ffmpeg -hide_banner -loglevel error -y -i $original -map 0:a:0 -ar 48000 -ac 2 -c:a pcm_s16le (Join-Path $folder 'original-unity.wav')
if($LASTEXITCODE -ne 0) { throw '原声读取失败。' }
$delays=@($starts | ForEach-Object {[int][Math]::Round($_*1000)})
$filter='[0:a]afade=t=in:d=0.025,adelay={0}:all=1[v0];[1:a]afade=t=in:d=0.025,adelay={1}:all=1[v1];[2:a]afade=t=in:d=0.025,adelay={2}:all=1[v2];[v0][v1][v2]amix=inputs=3:duration=longest:normalize=0,apad,atrim=duration=14.1,aresample=48000,afade=t=out:st=13.7:d=0.4[audio]' -f $delays
& $Ffmpeg -hide_banner -loglevel error -y -i (Join-Path $folder 'cue-0.wav') -i (Join-Path $folder 'cue-1.wav') -i (Join-Path $folder 'cue-2.wav') -filter_complex $filter -map '[audio]' -c:a pcm_s16le -ac 2 (Join-Path $folder 'narration-only.wav')
if($LASTEXITCODE -ne 0) { throw '独立人声生成失败。' }
& $Python (Join-Path $PSScriptRoot 'mix-cinema-voice.py') $folder
if($LASTEXITCODE -ne 0) { throw '原声单位增益混音失败。' }
$metrics | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $folder '播报方案.json') -Encoding UTF8
Write-Output '三句英文机械人声和原声混音已生成。'
