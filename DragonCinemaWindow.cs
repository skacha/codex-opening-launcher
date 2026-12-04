using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CodexOpening
{
    // 龙娘原版视频与真实窗口交接；媒体和代码分别保留来源说明。
    public sealed class DragonCinemaWindow : Window
    {
        [StructLayout(LayoutKind.Sequential)] private struct PixelRect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct ThumbProps
        {
            public uint Flags; public PixelRect Destination, Source; public byte Opacity;
            [MarshalAs(UnmanagedType.Bool)] public bool Visible;
            [MarshalAs(UnmanagedType.Bool)] public bool ClientOnly;
        }
        [DllImport("dwmapi.dll")] private static extern int DwmRegisterThumbnail(IntPtr destination, IntPtr source, out IntPtr thumbnail);
        [DllImport("dwmapi.dll")] private static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
        [DllImport("dwmapi.dll")] private static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail, ref ThumbProps props);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out PixelRect rect);
        [StructLayout(LayoutKind.Sequential)] private struct PixelPoint { public int X,Y; }
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref PixelPoint point);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);

        private readonly Preferences preferences;
        private readonly DisplayHandoff display;
        private readonly CinemaVideo media;
        private readonly Grid gate;
        private readonly TextBlock status;
        private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        private readonly Stopwatch playback = new Stopwatch();
        private IntPtr handle, thumbnail;
        private bool opened, started, closing, holding, ready, skipping, fallback, finished;
        private double waitStarted = -1;
        private bool positioned;
        private bool firstFrameShown;
        private long firstFrameAtMs;
        private int decodedWidth, decodedHeight;
        private bool clientAligned;
        private bool appMaximized, clientWithinWorkArea;
        private bool splashFullscreen;
        private long videoEndedAtMs;
        private double handoffStarted=-1;
        private MediaPlayer soundtrack;
        private bool soundtrackOpened, soundtrackStarted, soundtrackProgressed, audioFallback, audioSessionChecked;
        private float audioPeak;
        private double lastAudioProbe=-10;
        private AudioSessionControl.Snapshot audioState;
        private Task<AudioSessionControl.Snapshot> audioProbe;
        private bool softwareComposition;
        private readonly bool legacyPlayer;
        private readonly bool deferReveal;
        private bool revealed;
        private long revealAtMs;
        private readonly Stopwatch cadenceClock=Stopwatch.StartNew();
        private readonly List<double> uiIntervals=new List<double>();
        private double lastUi=-1, lastRenderingTick;
        private int frames;
        private string result = "取消龙娘启动";

        public DragonCinemaWindow(Preferences p)
        {
            preferences = p; display = new DisplayHandoff(Program.RequestedScreen);
            legacyPlayer=Array.IndexOf(Environment.GetCommandLineArgs(),"--legacy-player")>=0;
            deferReveal=!Program.Windowed&&!legacyPlayer&&(!p.ConfirmRequired||Program.AutoConfirm);
            Title = "Codex · Dragon cinema"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
            Background = new SolidColorBrush(Color.FromRgb(248, 246, 252)); Topmost = true;
            ShowInTaskbar = Program.Preview && Array.IndexOf(Environment.GetCommandLineArgs(),"--visual-audit")>=0;
            Width = 1120; Height = 630; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            // 自动模式先在屏幕外完成解码，不让白色静态封面覆盖桌面等待浏览器启动。
            if(deferReveal){WindowStartupLocation=WindowStartupLocation.Manual;Left=-32000;Top=-32000;ShowActivated=false;}
            var grid = new Grid(); Content = grid;
            media = new CinemaVideo(legacyPlayer) {Opacity=0,Volume=p.Volume};
            grid.Children.Add(media);
            gate = new Grid { Background = new SolidColorBrush(Color.FromRgb(248, 246, 252)) };
            string poster=Path.Combine(Program.Root,"assets","upstream-cinema","poster.png");
            if(File.Exists(poster))gate.Background=new ImageBrush(new BitmapImage(new Uri(poster))) { Stretch=Stretch.Uniform };
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin=new Thickness(0,0,0,65) };
            var start = new Button { Content = "START CODEX", FontSize = 16, Padding = new Thickness(32, 14, 32, 14), Margin = new Thickness(0, 32, 0, 12), Background = new SolidColorBrush(Color.FromRgb(219, 210, 238)), HorizontalAlignment = HorizontalAlignment.Center };
            // 轻薄圆角确认控件与同源封面统一，避免系统默认按钮突兀地压在空间画面上。
            var buttonBorder=new FrameworkElementFactory(typeof(Border));
            buttonBorder.SetValue(Border.CornerRadiusProperty,new CornerRadius(28));
            buttonBorder.SetValue(Border.BackgroundProperty,new SolidColorBrush(Color.FromArgb(238,251,249,255)));
            buttonBorder.SetValue(Border.BorderBrushProperty,new SolidColorBrush(Color.FromRgb(190,171,212)));
            buttonBorder.SetValue(Border.BorderThicknessProperty,new Thickness(1));
            buttonBorder.SetValue(Border.PaddingProperty,new Thickness(34,13,34,13));
            var buttonContent=new FrameworkElementFactory(typeof(ContentPresenter));
            buttonContent.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);
            buttonBorder.AppendChild(buttonContent);
            start.Template=new ControlTemplate(typeof(Button)) { VisualTree=buttonBorder };
            start.FontFamily=new FontFamily("Consolas");start.FontSize=13;start.Foreground=new SolidColorBrush(Color.FromRgb(85,66,105));
            start.Click += delegate { Start(); }; stack.Children.Add(start);
            if(!p.ConfirmRequired || Program.AutoConfirm)start.Visibility=Visibility.Collapsed;
            gate.Children.Add(stack); grid.Children.Add(gate);
            status = new TextBlock { Text = "ENTER TO START · ESC TO SKIP", FontFamily = new FontFamily("Consolas"), FontSize = 12, Foreground = Brushes.SlateGray, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(20) };
            grid.Children.Add(status);
            SourceInitialized += delegate { PositionWindow(); };
            Loaded += delegate
            {
                PositionWindow();
                string path = Path.Combine(Program.Root, "assets", "upstream-cinema", "startup.mp4");
                if (!File.Exists(path)) { Fail("龙娘素材不存在"); return; }
                string wave=Path.Combine(Program.Root,"assets","upstream-cinema","soundtrack.wav");
                if(File.Exists(wave))
                {
                    soundtrack=new MediaPlayer { Volume=p.Volume, IsMuted=false };
                    soundtrack.MediaOpened+=delegate {soundtrackOpened=true;Program.BgmOpened=true;Program.BgmStatus="独立 PCM 音轨已打开";};
                    soundtrack.MediaFailed+=delegate {audioFallback=true;Program.BgmStatus="PCM 失败，回退视频原音轨";if(soundtrack!=null){soundtrack.Close();soundtrack=null;}media.Volume=p.Volume;};
                    soundtrack.Open(new Uri(wave));media.Volume=0;
                }
                else audioFallback=true;
                media.Source = new Uri(path);
                if (!p.ConfirmRequired || Program.AutoConfirm) Start();
                else { Program.AwaitedConfirmation = true; Program.Outcome = "等待龙娘启动确认"; Program.WriteReport(); }
            };
            media.MediaOpened += delegate { opened = true; decodedWidth=media.NaturalVideoWidth; decodedHeight=media.NaturalVideoHeight; if (started) {RevealPreparedWindow();media.Play();} };
            media.FirstFramePresented += delegate {if(opened&&started)RevealPreparedWindow();};
            media.MediaFailed += delegate { Program.Log("成片播放器",media.Failure);Fail("龙娘视频解码失败"); };
            media.MediaEnded += delegate { finished = true;videoEndedAtMs=Program.Elapsed.ElapsedMilliseconds; if (Program.Preview) Finish("龙娘动画播完"); else BeginHandoff(); };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; Start(); }
                if (e.Key == Key.Escape) { e.Handled = true; skipping = true; Program.UserConfirmed = true; if (Program.Preview) Finish("跳过龙娘预览"); else BeginHandoff(); }
            };
            CompositionTarget.Rendering+=RenderFrame;
            timer.Interval=TimeSpan.FromMilliseconds(200);
            timer.Tick+=delegate{if(cadenceClock.Elapsed.TotalSeconds-lastRenderingTick>.5)Tick(this,EventArgs.Empty);};
            Closed += delegate
            {
                timer.Stop();CompositionTarget.Rendering-=RenderFrame;media.Dispose();if(soundtrack!=null){soundtrack.Close();soundtrack=null;} if (thumbnail != IntPtr.Zero) DwmUnregisterThumbnail(thumbnail);
                display.Dispose(); Program.Outcome = result;
                Program.SequenceSeconds = playback.Elapsed.TotalSeconds;
                var sorted=new List<double>(uiIntervals);sorted.Sort();double uiDuration=0;int slowFrames=0;foreach(double delta in sorted){uiDuration+=delta;if(delta>50)slowFrames++;}
                Program.VisualStatistics = new { renderer = media.Backend,startupTimings=media.StartupTimings,deferredReveal=deferReveal,revealAtMs=revealAtMs,visiblePreparationMs=firstFrameShown?Math.Max(0,firstFrameAtMs-revealAtMs):-1,videoMetrics=media.Metrics,uiCadence=new{frames=sorted.Count,fps=uiDuration>0?sorted.Count*1000/uiDuration:0,p95FrameMs=sorted.Count>0?sorted[(int)(sorted.Count*.95)]:0,gapsOver50ms=slowFrames},softwareComposition = softwareComposition, frames = frames, liveThumbnail = thumbnail != IntPtr.Zero, fallback = fallback, firstFrameShown = firstFrameShown, firstFrameAtMs = firstFrameAtMs, videoWidth = decodedWidth, videoHeight = decodedHeight, windowed=Program.Windowed,splashFullscreen=splashFullscreen,monitorBounds=display.MonitorBounds,workArea=display.WorkArea,videoEndedAtMs=videoEndedAtMs,clientAligned = clientAligned, appMaximized = appMaximized, clientWithinWorkArea = clientWithinWorkArea, autoStarted = !p.ConfirmRequired, audioOpened = soundtrackOpened, audioProgressed = soundtrackProgressed, audioFallback = audioFallback, audioPeak = audioPeak, audioSession = audioState };
                Program.WriteReport();
            };
        }
        private void PositionWindow()
        {
            if (positioned) return; positioned = true;
            handle = new WindowInteropHelper(this).EnsureHandle();
            if (!Program.Windowed&&!deferReveal) display.PlaceSplash(this);
            // 软件合成只保留为旧控件的诊断选项；正式成片使用 Chromium 视频路径。
            // 不修改注册表、显卡驱动或 Codex 主窗口的渲染方式。
            if(legacyPlayer&&Array.IndexOf(Environment.GetCommandLineArgs(),"--video-hardware")<0)
            {
                var source=HwndSource.FromHwnd(handle);
                if(source!=null&&source.CompositionTarget!=null){source.CompositionTarget.RenderMode=RenderMode.SoftwareOnly;softwareComposition=true;}
            }
            Program.DisplayDevice = display.Device; Program.SplashDevice = display.WindowDevice(this);
            if(!deferReveal){revealed=true;if (!Program.Preview) display.BeginIntro();}
        }
        private void RevealPreparedWindow()
        {
            if(revealed||deferReveal&&!media.HasPresentedFrame)return;revealed=true;revealAtMs=playback.ElapsedMilliseconds;
            if(!Program.Windowed)display.PlaceSplash(this);
            Program.SplashDevice=display.WindowDevice(this);
            if(!Program.Preview)display.BeginIntro();
            Activate();Program.Log("首帧准备","解码就绪后显示全屏窗口");
        }
        private void Start()
        {
            if (started || closing) return;
            started = true; Program.UserConfirmed = true; gate.IsHitTestVisible=false;
            status.Text = "PREPARING FIRST FRAME…"; playback.Start(); timer.Start();if(opened)RevealPreparedWindow();media.Play();
        }
        private void RenderFrame(object sender,EventArgs e)
        {
            double now=cadenceClock.Elapsed.TotalSeconds;lastRenderingTick=now;
            double t=media.Position.TotalSeconds;
            if(started&&t>.5&&t<11){if(lastUi>=0&&now-lastUi>.001)uiIntervals.Add((now-lastUi)*1000);lastUi=now;}else lastUi=-1;
            if(started&&!closing)Tick(sender,e);
        }
        private void BeginHandoff()
        {
            if (waitStarted < 0)
            {
                waitStarted = playback.Elapsed.TotalSeconds;
                // 整段成片实际结束后才请求应用；跳过时按用户操作立即接入。
                Program.IntroFinishedAtMs = Program.Elapsed.ElapsedMilliseconds;
                Program.Launch(preferences); Program.Log("龙娘动画", "开始同屏接入");
            }
            if (!timer.IsEnabled) { playback.Start(); timer.Start(); }
        }
        private void Tick(object sender, EventArgs e)
        {
            if (closing) return; frames++;
            double t = media.Position.TotalSeconds;
            UpdateAudio(t);
            // 首帧推进后再交叉淡出封面，禁止在解码空档露出黑色表面。
            if (!firstFrameShown && revealed && opened && (legacyPlayer?t>.12:media.HasPresentedFrame))
            {
                splashFullscreen=CheckSplashFullscreen();
                firstFrameShown=true;firstFrameAtMs=playback.ElapsedMilliseconds;media.Opacity=1;
                var coverFade=new DoubleAnimation(1,0,TimeSpan.FromSeconds(.08));
                coverFade.Completed+=delegate { gate.Visibility=Visibility.Collapsed; };
                gate.BeginAnimation(OpacityProperty,coverFade);status.Text="ESC TO SKIP";
            }
            if (!opened && playback.Elapsed.TotalSeconds > 12) { Fail("龙娘视频加载超时"); return; }
            if(deferReveal&&!revealed&&playback.Elapsed.TotalSeconds>12){Fail("龙娘首帧呈现超时");return;}
            if (Program.Preview) { if (playback.Elapsed.TotalSeconds > 22) Fail("龙娘预览超时"); return; }
            if (skipping || finished)
            {
                BeginHandoff();
                if (!ready) ready = display.TryEnter(false);
                if (!ready)
                {
                    if (!holding) { media.Pause(); if(soundtrack!=null)soundtrack.Pause(); holding = true; }
                    status.Text = "CONNECTING TO CODEX…";
                    if (playback.Elapsed.TotalSeconds - waitStarted > 45) Fail("龙娘接入超时");
                    return;
                }
                // 视频已经结束，保持末帧等待，不再次调用 Play 造成重播。
                holding=false;
                if (!clientAligned) clientAligned = AlignLiveClient();
                if(!clientAligned)
                {
                    if(playback.Elapsed.TotalSeconds-waitStarted>45)Fail("Codex 最大化未就绪");
                    return;
                }
                status.Text = "";
            }
            if (ready && clientAligned && (skipping || finished))
            {
                if(handoffStarted<0)handoffStarted=playback.Elapsed.TotalSeconds;
                double progress = Math.Max(0, Math.Min(1, (playback.Elapsed.TotalSeconds-handoffStarted)/.3));
                if (thumbnail == IntPtr.Zero && !fallback)
                {
                    fallback = DwmRegisterThumbnail(handle, display.MainWindow, out thumbnail) != 0;
                    Program.Log("龙娘动画", fallback ? "实时画面不可用，淡出交接" : "实时窗口已连接");
                }
                if (thumbnail != IntPtr.Zero)
                {
                    var props = new ThumbProps { Flags = 1 | 4 | 8 | 16, Destination = LiveDestination(), Opacity = (byte)(255 * progress * progress * (3 - 2 * progress)), Visible = true, ClientOnly = true };
                    if (DwmUpdateThumbnailProperties(thumbnail, ref props) != 0) { fallback = true; DwmUnregisterThumbnail(thumbnail); thumbnail = IntPtr.Zero; }
                }
                if (fallback) Opacity = 1 - progress;
                if (progress >= 1) Finish("龙娘同屏接入完成");
            }
        }
        // 独立 PCM 与视频时钟同步，AAC 仍保留在视频中供导出预览和失败回退使用。
        private void UpdateAudio(double t)
        {
            if(soundtrack!=null&&soundtrackOpened&&started&&t>.025&&!holding)
            {
                if(!soundtrackStarted){soundtrack.Position=media.Position;soundtrack.Play();soundtrackStarted=true;}
                if(soundtrack.Position.TotalSeconds>.15){soundtrackProgressed=true;Program.BgmProgressed=true;}
                if(Math.Abs(soundtrack.Position.TotalSeconds-t)>.18)soundtrack.Position=media.Position;
            }
            // 音频设备诊断在后台线程执行，避免阻塞视频的渲染计时器。
            if(audioProbe!=null&&audioProbe.IsCompleted)
            {
                audioState=audioProbe.Result;audioProbe=null;
                if(audioState.SessionFound)audioSessionChecked=true;
                audioPeak=Math.Max(audioPeak,audioState.SessionPeak);
                if(!holding&&t<11.3&&audioState.DeviceVolume<.15f)status.Text="LOW SYSTEM VOLUME · ESC TO SKIP";
            }
            if(audioProbe==null&&preferences.Volume>0&&t>.7&&t-lastAudioProbe>2.5)
            {lastAudioProbe=t;audioProbe=AudioSessionControl.InspectAsync(Process.GetCurrentProcess().Id,!audioSessionChecked);}
        }
        // 视频使用整屏范围；应用使用工作区，分别验证两种窗口状态。
        private bool CheckSplashFullscreen()
        {
            PixelRect client;var origin=new PixelPoint();var bounds=display.MonitorBounds;
            return GetClientRect(handle,out client)&&ClientToScreen(handle,ref origin)&&
                Math.Abs(origin.X-bounds.Left)<=2&&Math.Abs(origin.Y-bounds.Top)<=2&&
                Math.Abs(client.Right-(bounds.Right-bounds.Left))<=2&&Math.Abs(client.Bottom-(bounds.Bottom-bounds.Top))<=2;
        }
        private bool AlignLiveClient()
        {
            IntPtr target=display.MainWindow;if(target==IntPtr.Zero)return false;
            PixelRect actual;var actualOrigin=new PixelPoint();
            if(!GetClientRect(target,out actual)||!ClientToScreen(target,ref actualOrigin))return false;
            appMaximized=IsZoomed(target);var work=display.WorkArea;
            clientWithinWorkArea=actualOrigin.X>=work.Left-2&&actualOrigin.Y>=work.Top-2&&actualOrigin.X+actual.Right<=work.Right+2&&actualOrigin.Y+actual.Bottom<=work.Bottom+2;
            return appMaximized&&clientWithinWorkArea&&Math.Abs(actualOrigin.X-work.Left)<=2&&Math.Abs(actualOrigin.Y-work.Top)<=2&&Math.Abs(actual.Right-(work.Right-work.Left))<=2&&Math.Abs(actual.Bottom-(work.Bottom-work.Top))<=2;
        }
        // 把工作区中的真实客户区按原尺寸映射到整屏遮罩，避免交接时拉伸。
        private PixelRect LiveDestination()
        {
            PixelRect source;var hostOrigin=new PixelPoint();var sourceOrigin=new PixelPoint();
            GetClientRect(display.MainWindow,out source);ClientToScreen(handle,ref hostOrigin);ClientToScreen(display.MainWindow,ref sourceOrigin);
            int left=sourceOrigin.X-hostOrigin.X,top=sourceOrigin.Y-hostOrigin.Y;
            return new PixelRect { Left=left,Top=top,Right=left+source.Right,Bottom=top+source.Bottom };
        }
        private void Finish(string outcome)
        {
            if (closing) return; closing = true; result = outcome;
            if (!Program.Preview) { Program.SameMonitor = display.SameMonitor && Program.SplashDevice == display.Device; display.TryEnter(); }
            Close();
        }
        private void Fail(string outcome) { Program.Log("龙娘动画失败", outcome); Finish(outcome); }
    }
}
