using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace CodexOpening
{
    // 原创龙娘空间视频与真实窗口交接；DWM 思路参考 Dragon Codex Boot，保留代码许可。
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

        private readonly Preferences preferences;
        private readonly DisplayHandoff display;
        private readonly MediaElement media;
        private readonly Grid gate;
        private readonly TextBlock status;
        private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        private readonly Stopwatch playback = new Stopwatch();
        private IntPtr handle, thumbnail;
        private bool opened, started, closing, holding, ready, skipping, fallback, finished;
        private double waitStarted = -1;
        private bool positioned;
        private int frames;
        private string result = "取消龙娘启动";

        public DragonCinemaWindow(Preferences p)
        {
            preferences = p; display = new DisplayHandoff(Program.RequestedScreen);
            Title = "Codex · Dragon cinema"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
            Background = Brushes.Black; Topmost = true; ShowInTaskbar = false;
            Width = 1120; Height = 630; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var grid = new Grid(); Content = grid;
            media = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.Uniform, Volume = p.Volume };
            grid.Children.Add(media);
            gate = new Grid { Background = new SolidColorBrush(Color.FromRgb(248, 246, 252)) };
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(new TextBlock { Text = ">_", FontFamily = new FontFamily("Consolas"), FontSize = 76, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Brushes.Black });
            stack.Children.Add(new TextBlock { Text = "CODEX", FontFamily = new FontFamily("Segoe UI"), FontWeight = FontWeights.Bold, FontSize = 38, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 8) });
            stack.Children.Add(new TextBlock { Text = "DRAGON CINEMA / PERSONAL EDITION", Foreground = Brushes.SlateGray, FontFamily = new FontFamily("Consolas"), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center });
            var start = new Button { Content = "START CODEX", FontSize = 16, Padding = new Thickness(32, 14, 32, 14), Margin = new Thickness(0, 32, 0, 12), Background = new SolidColorBrush(Color.FromRgb(219, 210, 238)), HorizontalAlignment = HorizontalAlignment.Center };
            start.Click += delegate { Start(); }; stack.Children.Add(start);
            gate.Children.Add(stack); grid.Children.Add(gate);
            status = new TextBlock { Text = "ENTER TO START · ESC TO SKIP", FontFamily = new FontFamily("Consolas"), FontSize = 12, Foreground = Brushes.SlateGray, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(20) };
            grid.Children.Add(status);
            SourceInitialized += delegate { PositionWindow(); };
            Loaded += delegate
            {
                PositionWindow();
                string path = Path.Combine(Program.Root, "assets", "cinema", "startup.mp4");
                if (!File.Exists(path)) { Fail("龙娘素材不存在"); return; }
                media.Source = new Uri(path); media.Play(); media.Pause();
                if (!p.ConfirmRequired || Program.AutoConfirm) Start();
                else { Program.AwaitedConfirmation = true; Program.Outcome = "等待龙娘启动确认"; Program.WriteReport(); }
            };
            media.MediaOpened += delegate { opened = true; if (started) media.Play(); };
            media.MediaFailed += delegate { Fail("龙娘视频解码失败"); };
            media.MediaEnded += delegate { finished = true; if (Program.Preview || ready) Finish("龙娘动画播完"); else BeginHandoff(); };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; Start(); }
                if (e.Key == Key.Escape) { e.Handled = true; skipping = true; Program.UserConfirmed = true; if (Program.Preview) Finish("跳过龙娘预览"); else BeginHandoff(); }
            };
            timer.Tick += Tick;
            Closed += delegate
            {
                timer.Stop(); media.Stop(); if (thumbnail != IntPtr.Zero) DwmUnregisterThumbnail(thumbnail);
                display.Dispose(); Program.Outcome = result;
                Program.SequenceSeconds = playback.Elapsed.TotalSeconds;
                Program.VisualStatistics = new { renderer = "WPF video / DWM live handoff", frames = frames, liveThumbnail = thumbnail != IntPtr.Zero, fallback = fallback };
                Program.WriteReport();
            };
        }
        private void PositionWindow()
        {
            if (positioned) return; positioned = true;
            handle = new WindowInteropHelper(this).EnsureHandle();
            if (!Program.Windowed) display.PlaceSplash(this);
            Program.DisplayDevice = display.Device; Program.SplashDevice = display.WindowDevice(this);
            if (!Program.Preview) display.BeginIntro();
        }
        private void Start()
        {
            if (started || closing) return;
            started = true; Program.UserConfirmed = true; gate.Visibility = Visibility.Collapsed;
            status.Text = "ESC TO SKIP"; playback.Start(); timer.Start(); if (opened) media.Play();
        }
        private void BeginHandoff()
        {
            if (waitStarted < 0)
            {
                waitStarted = playback.Elapsed.TotalSeconds;
                // 完整人物演出结束才请求应用；原窗口先被隐藏，再在同屏遮罩后恢复。
                Program.IntroFinishedAtMs = Program.Elapsed.ElapsedMilliseconds;
                Program.Launch(preferences); Program.Log("龙娘动画", "开始同屏接入");
            }
            if (!timer.IsEnabled) { playback.Start(); timer.Start(); }
        }
        private void Tick(object sender, EventArgs e)
        {
            if (closing) return; frames++;
            double t = media.Position.TotalSeconds;
            if (!opened && playback.Elapsed.TotalSeconds > 12) { Fail("龙娘视频加载超时"); return; }
            if (Program.Preview) { if (playback.Elapsed.TotalSeconds > 22) Fail("龙娘预览超时"); return; }
            if (t >= 11.3 || skipping || finished)
            {
                BeginHandoff();
                if (!ready) ready = display.TryEnter(false);
                if (!ready)
                {
                    if (!holding) { media.Pause(); holding = true; }
                    status.Text = "CONNECTING TO CODEX…";
                    if (playback.Elapsed.TotalSeconds - waitStarted > 45) Fail("龙娘接入超时");
                    return;
                }
                if (holding) { holding = false; media.Play(); }
                status.Text = "";
                if (skipping || finished) { Finish("龙娘同屏接入完成"); return; }
            }
            if (ready && t >= 12.7)
            {
                double progress = Math.Max(0, Math.Min(1, (t - 12.7) / 1.5));
                if (thumbnail == IntPtr.Zero && !fallback)
                {
                    fallback = DwmRegisterThumbnail(handle, display.MainWindow, out thumbnail) != 0;
                    Program.Log("龙娘动画", fallback ? "实时画面不可用，淡出交接" : "实时窗口已连接");
                }
                if (thumbnail != IntPtr.Zero)
                {
                    PixelRect client; GetClientRect(handle, out client);
                    var props = new ThumbProps { Flags = 1 | 4 | 8 | 16, Destination = Destination(t, client.Right, client.Bottom), Opacity = (byte)(255 * progress * progress * (3 - 2 * progress)), Visible = true, ClientOnly = true };
                    if (DwmUpdateThumbnailProperties(thumbnail, ref props) != 0) { fallback = true; DwmUnregisterThumbnail(thumbnail); thumbnail = IntPtr.Zero; }
                }
                if (fallback) Opacity = 1 - progress;
                if (t >= 14.35) Finish("龙娘同屏接入完成");
            }
        }
        // 随视频屏幕扩大的归一化关键帧，保留 16:9 比例与多屏物理坐标。
        private static PixelRect Destination(double t, int width, int height)
        {
            double[] times = { 12.65, 13, 13.5, 13.65 };
            double[,] boxes = { { .123, .094, .736, .725 }, { .074, .061, .845, .825 }, { 0, 0, 1, 1 }, { 0, 0, 1, 1 } };
            int i = 0; while (i < 2 && t > times[i + 1]) i++;
            double u = Math.Max(0, Math.Min(1, (t - times[i]) / (times[i + 1] - times[i])));
            double fit = Math.Min(width / 1920.0, height / 1080.0), vw = 1920 * fit, vh = 1080 * fit;
            double x = boxes[i, 0] + (boxes[i + 1, 0] - boxes[i, 0]) * u, y = boxes[i, 1] + (boxes[i + 1, 1] - boxes[i, 1]) * u;
            double w = boxes[i, 2] + (boxes[i + 1, 2] - boxes[i, 2]) * u, h = boxes[i, 3] + (boxes[i + 1, 3] - boxes[i, 3]) * u;
            return new PixelRect { Left = (int)Math.Round((width - vw) / 2 + x * vw), Top = (int)Math.Round((height - vh) / 2 + y * vh), Right = (int)Math.Round((width - vw) / 2 + (x + w) * vw), Bottom = (int)Math.Round((height - vh) / 2 + (y + h) * vh) };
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
