using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace CodexOpening
{
    // 成品视频的独立播放层；组合控件保留封面、原生交接和 WPF 控件的层级。
    public sealed class CinemaVideo : Grid, IDisposable
    {
        private readonly bool legacy;
        private readonly MediaElement oldPlayer;
        private readonly WebView2CompositionControl browser;
        private readonly JavaScriptSerializer json=new JavaScriptSerializer();
        private readonly Stopwatch snapshotAge=Stopwatch.StartNew();
        private readonly Stopwatch startup=Stopwatch.StartNew();
        private Task<CoreWebView2Environment> environmentTask;
        private long environmentAtMs,controllerAtMs,decodedAtMs,presentedAtMs;
        public bool HasPresentedFrame {get;private set;}
        public object StartupTimings {get{return new{environmentAtMs,controllerAtMs,decodedAtMs,presentedAtMs};}}
        private Uri source;
        private bool initializing, ready, disposed, desiredPlay, running;
        private double volume=1, position, duration=14.4;
        public int NaturalVideoWidth {get;private set;}
        public int NaturalVideoHeight {get;private set;}
        public object Metrics {get;private set;}
        public string Failure {get;private set;}
        public string Backend {get{return legacy?"WPF MediaElement / 软件合成":"Chromium video / WebView2 组合呈现";}}
        public event EventHandler MediaOpened, MediaEnded, MediaFailed, FirstFramePresented;
        public CinemaVideo(bool useLegacy)
        {
            legacy=useLegacy;
            if(legacy)
            {
                oldPlayer=new MediaElement {LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Manual,Stretch=System.Windows.Media.Stretch.Uniform,ScrubbingEnabled=true};
                oldPlayer.MediaOpened+=delegate{NaturalVideoWidth=oldPlayer.NaturalVideoWidth;NaturalVideoHeight=oldPlayer.NaturalVideoHeight;if(MediaOpened!=null)MediaOpened(this,EventArgs.Empty);};
                oldPlayer.MediaEnded+=delegate{if(MediaEnded!=null)MediaEnded(this,EventArgs.Empty);};
                oldPlayer.MediaFailed+=delegate{Fail("旧播放控件解码失败");};Children.Add(oldPlayer);
            }
            else
            {
                browser=new WebView2CompositionControl {DefaultBackgroundColor=System.Drawing.Color.FromArgb(247,243,251)};
                // 窗口构造及封面解码期间并行启动浏览器环境，减少可见等待。
                environmentTask=CoreWebView2Environment.CreateAsync(null,Path.Combine(Program.Root,"artifacts","cinema-player-profile"),new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows"));
                Children.Add(browser);Loaded+=async delegate{await Initialize();};
            }
        }
        public Uri Source {get{return source;}set{source=value;if(legacy)oldPlayer.Source=value;else if(IsLoaded){var ignored=Initialize();}}}
        public double Volume {get{return volume;}set{volume=Math.Max(0,Math.Min(1,value));if(legacy)oldPlayer.Volume=volume;else Send("volume",volume);}}
        public TimeSpan Position
        {
            get{return legacy?oldPlayer.Position:TimeSpan.FromSeconds(Math.Min(duration,position+(running?snapshotAge.Elapsed.TotalSeconds:0)));}
            set{if(legacy)oldPlayer.Position=value;else{position=value.TotalSeconds;snapshotAge.Restart();Send("seek",position);}}
        }
        public void Play(){desiredPlay=true;if(legacy)oldPlayer.Play();else Send("play",0);}
        public void Pause(){desiredPlay=false;if(legacy)oldPlayer.Pause();else Send("pause",0);}
        public void Stop(){desiredPlay=false;if(legacy)oldPlayer.Stop();else Send("pause",0);}
        private async Task Initialize()
        {
            if(initializing||disposed||source==null)return;initializing=true;
            try
            {
                var environment=await environmentTask;environmentAtMs=startup.ElapsedMilliseconds;
                if(disposed)return;await browser.EnsureCoreWebView2Async(environment);controllerAtMs=startup.ElapsedMilliseconds;if(disposed)return;
                var core=browser.CoreWebView2;core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreHostObjectsAllowed=false;core.Settings.IsStatusBarEnabled=false;core.Settings.IsZoomControlEnabled=false;
                core.SetVirtualHostNameToFolderMapping("codex-video.local",Path.Combine(Program.Root,"assets"),CoreWebView2HostResourceAccessKind.DenyCors);
                core.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){if(!e.Uri.StartsWith("https://codex-video.local/",StringComparison.Ordinal))e.Cancel=true;};
                core.NewWindowRequested+=delegate(object sender,CoreWebView2NewWindowRequestedEventArgs e){e.Handled=true;};
                core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
                core.WebResourceRequested+=delegate(object sender,CoreWebView2WebResourceRequestedEventArgs e){if(!e.Request.Uri.StartsWith("https://codex-video.local/",StringComparison.Ordinal))e.Response=environment.CreateWebResourceResponse(new MemoryStream(),403,"Forbidden","Content-Type: text/plain");};
                core.WebMessageReceived+=Message;
                core.Navigate("https://codex-video.local/cinema-player/index.html");
            }
            catch(Exception e){if(!disposed)Fail(e.GetType().Name+": "+e.Message);}
        }
        private void Message(object sender,CoreWebView2WebMessageReceivedEventArgs e)
        {
            if(disposed||e.Source!="https://codex-video.local/cinema-player/index.html")return;
            try
            {
                var m=json.Deserialize<Dictionary<string,object>>(e.WebMessageAsJson);string name=Convert.ToString(m["event"]);
                if(m.ContainsKey("time")){position=Convert.ToDouble(m["time"]);snapshotAge.Restart();}
                if(m.ContainsKey("running"))running=Convert.ToBoolean(m["running"]);
                if(m.ContainsKey("metrics"))Metrics=m["metrics"];
                if(name=="ready")
                {
                    decodedAtMs=startup.ElapsedMilliseconds;ready=true;NaturalVideoWidth=Convert.ToInt32(m["width"]);NaturalVideoHeight=Convert.ToInt32(m["height"]);duration=Convert.ToDouble(m["duration"]);
                    Send("volume",volume);Send(desiredPlay?"play":"pause",0);if(MediaOpened!=null)MediaOpened(this,EventArgs.Empty);
                }
                else if(name=="presented"){HasPresentedFrame=true;presentedAtMs=startup.ElapsedMilliseconds;if(FirstFramePresented!=null)FirstFramePresented(this,EventArgs.Empty);}
                else if(name=="ended"){running=false;if(MediaEnded!=null)MediaEnded(this,EventArgs.Empty);}
                else if(name=="failure")Fail(Convert.ToString(m["message"]));
            }
            catch(Exception error){Fail("视频状态消息错误："+error.GetType().Name);}
        }
        private void Send(string command,double value)
        {
            if(!ready||disposed||browser==null||browser.CoreWebView2==null)return;
            browser.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{command=command,value=value}));
        }
        private void Fail(string detail){Failure=detail;if(MediaFailed!=null)MediaFailed(this,EventArgs.Empty);}
        public void Dispose(){disposed=true;try{if(oldPlayer!=null)oldPlayer.Close();if(browser!=null)browser.Dispose();}catch(Exception error){Program.Log("播放器关闭",error.ToString());}}
    }
}
