using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;

namespace CodexOpening
{
    // 导出实际网页画面；龙娘主题按固定时刻逐帧渲染无损源图。
    public static class MotionPreview
    {
        private static string N(double value) { return value.ToString("0.######", CultureInfo.InvariantCulture); }
        [STAThread]
        public static int Main(string[] args)
        {
            Program.Root = Path.GetFullPath(args[0]); Program.Preview = true;
            Program.ConfigPath = Path.Combine(Program.Root, "settings.json");
            var p = Program.Load(); p.Mode = args.Length > 7 && args[7] == "dragon" ? "dragon" : "eva";
            string output = Path.GetFullPath(args[2]);
            double start = args.Length > 3 ? Double.Parse(args[3], CultureInfo.InvariantCulture) : 0;
            double duration = args.Length > 4 ? Double.Parse(args[4], CultureInfo.InvariantCulture) : 6;
            int rate = args.Length > 5 ? Int32.Parse(args[5], CultureInfo.InvariantCulture) : 30;
            bool audio = args.Length > 6 && args[6] == "audio";
            string folder = Path.Combine(Path.GetDirectoryName(output), Path.GetFileNameWithoutExtension(output) + "-recording");
            Directory.CreateDirectory(folder);
            if (p.Mode == "dragon") return RenderCinema(p, args[1], output, folder, start, duration, rate, audio);
            int result = 0; var frames = new List<KeyValuePair<string, double>>();
            var app = new Application(); var window = new ReferenceBootWindow(p, true, true);
            window.FrameCaptured += delegate(byte[] bytes, double stamp)
            {
                string path = Path.Combine(folder, "frame-" + frames.Count.ToString("00000") + ".jpg");
                File.WriteAllBytes(path, bytes); frames.Add(new KeyValuePair<string, double>(path, stamp));
            };
            window.Loaded += async delegate
            {
                try
                {
                    if (await Task.WhenAny(window.RecordingCompleted.Task, Task.Delay(65000)) != window.RecordingCompleted.Task) throw new TimeoutException("原版运行时录制超时。");
                    await window.RecordingCompleted.Task;
                    await window.StopRecording();
                    if (frames.Count < 30) throw new InvalidOperationException("录制帧不足。");
                    var concat = new StringBuilder("ffconcat version 1.0\n");
                    for (int i = 0; i < frames.Count; i++)
                    {
                        concat.Append("file '").Append(frames[i].Key.Replace("\\", "/").Replace("'", "'\\''")).Append("'\n");
                        double hold = i + 1 < frames.Count ? Math.Max(0.001, frames[i+1].Value - frames[i].Value) : 0.04;
                        concat.Append("duration ").Append(N(hold)).Append('\n');
                    }
                    string listPath = Path.Combine(folder, "frames.ffconcat");File.WriteAllText(listPath, concat.ToString(), new UTF8Encoding(false));
                    string command = "-hide_banner -loglevel error -y -f concat -safe 0 -i \"" + listPath + "\"";
                    command += audio ? AudioArguments(p, window.RecordedVoiceStarts, folder) : " -an";
                    command += " -ss " + N(start) + " -t " + N(duration) + " -vf scale=trunc(iw/2)*2:trunc(ih/2)*2,tpad=stop_mode=clone:stop_duration=3 -r " + rate + " -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p -movflags +faststart \"" + output + "\"";
                    var process = new ProcessStartInfo(args[1], command) { UseShellExecute = false, CreateNoWindow = true };
                    using (var encoder = Process.Start(process)) { await Task.Run(delegate { encoder.WaitForExit(); }); if (encoder.ExitCode != 0) throw new InvalidOperationException("视频编码失败。"); }
                    File.WriteAllText(Path.Combine(folder,"recording.json"),new JavaScriptSerializer().Serialize(new { frames = frames.Count, seconds = frames[frames.Count-1].Value, voiceStarts = window.RecordedVoiceStarts, renderer = p.Mode == "dragon" ? "原创空间动效 / WebView2" : "upstream HTML/CSS / WebView2" }));
                    Console.WriteLine("动效运行时录制完成：" + frames.Count + " 帧；" + (audio ? p.Mode == "dragon" ? "包含三段英文语音和原创配乐。" : "包含六段英文语音和配乐。" : "无音轨。"));
                }
                catch (Exception e) { Console.Error.WriteLine("录制失败：" + e.GetType().Name + " / " + e.Message); result = 1; }
                finally { window.Close(); }
            };
            app.Run(window); return result;
        }
        private static int RenderCinema(Preferences p, string ffmpeg, string output, string folder, double start, double duration, int rate, bool audio)
        {
            int result = 0; var app = new Application(); var window = new ReferenceBootWindow(p, true);
            window.Loaded += async delegate
            {
                try
                {
                    int count = (int)Math.Ceiling(duration * rate);
                    for (int i = 0; i < count; i++)
                    {
                        string file = Path.Combine(folder, "lossless-" + i.ToString("00000") + ".png");
                        await window.CaptureCinemaFrame(file, start + (double)i / rate, i == 0);
                        using (var bitmap = System.Drawing.Image.FromFile(file))
                            if (bitmap.Width != 3840 || bitmap.Height != 2160) throw new InvalidOperationException("逐帧输出尺寸不符：" + bitmap.Width + "x" + bitmap.Height);
                        if (i % 60 == 0) Console.WriteLine("无损逐帧渲染：" + i + "/" + count);
                    }
                    string command = "-hide_banner -loglevel error -y -framerate " + rate + " -i \"" + Path.Combine(folder,"lossless-%05d.png") + "\"";
                    command += audio ? AudioArguments(p, new List<double> {1.2,5.2,9.6}, folder, start) : " -an";
                    command += " -t " + N(duration) + " -c:v libx264 -preset medium -crf 14 -pix_fmt yuv420p -color_primaries bt709 -color_trc bt709 -colorspace bt709 -movflags +faststart \""+output+"\"";
                    using (var process = Process.Start(new ProcessStartInfo(ffmpeg,command) { UseShellExecute=false,CreateNoWindow=true }))
                    { await Task.Run(delegate { process.WaitForExit(); }); if(process.ExitCode!=0)throw new InvalidOperationException("逐帧视频编码失败。"); }
                    if(audio)
                    {
                        string wave=Path.Combine(folder,"soundtrack.wav");
                        using(var decode=Process.Start(new ProcessStartInfo(ffmpeg,"-hide_banner -loglevel error -y -i \""+output+"\" -vn -ar 48000 -ac 2 -c:a pcm_s16le \""+wave+"\"") {UseShellExecute=false,CreateNoWindow=true}))
                        {await Task.Run(delegate {decode.WaitForExit();});if(decode.ExitCode!=0)throw new InvalidOperationException("独立 PCM 音轨导出失败。");}
                    }
                    File.WriteAllText(Path.Combine(folder,"recording.json"), new JavaScriptSerializer().Serialize(new {frames=count,width=3840,height=2160,rate=rate,seconds=duration,source="固定时刻无损 PNG，逐帧渲染",character="完整原画，仅平移与等比缩放",characterVerifiedFrames=count,voiceStarts=new double[]{1.2,5.2,9.6}}));
                    Console.WriteLine("4K 逐帧视频导出完成："+count+" 帧。");
                }
                catch(Exception e) { Console.Error.WriteLine("逐帧导出失败："+e.Message); result=1; }
                finally { window.Close(); }
            };
            app.Run(window);return result;
        }
        private static string AudioArguments(Preferences p, List<double> starts, string folder, double audioOffset = 0)
        {
            if (p.Mode == "dragon")
            {
                if (starts.Count != 3) throw new InvalidOperationException("原创动画的三段语音起点不完整。");
                string cmd = " -stream_loop -1 -i \"" + Path.Combine(Program.Root,"assets","eva-terminal.wav") + "\" -i \""+Path.Combine(Program.Root,"assets","cinema","grand-theme.wav")+"\"";
                string filter = "", cinemaDuck = "0"; int[] cues = { 1, 4, 5 }; double[] lengths = { 2.414, 4.085, 4.143 };
                for (int i=0;i<3;i++)
                {
                    cmd += " -i \"" + Path.Combine(Program.Root,"assets","reference-voice","cue-"+cues[i]+".wav") + "\"";
                    cinemaDuck += "+between(t,"+N(starts[i])+","+N(starts[i]+lengths[i])+")";
                    filter += "["+(i+3)+":a]volume=1.15,adelay="+(int)Math.Round(starts[i]*1000)+":all=1[v"+i+"];";
                }
                // 音乐单独淡入 1.6 秒、淡出 2.4 秒；末段语音保留完整，再淡出混响尾音。
                filter += "[1:a]volume='0.09*if(gt("+cinemaDuck+",0),0.18,1)':eval=frame,afade=t=in:st=0:d=1.6:curve=qsin,afade=t=out:st=12:d=2.4:curve=qsin[ambience];[2:a]equalizer=f=1800:t=o:w=1.5:g=-3,volume='0.8*if(gt("+cinemaDuck+",0),0.46,1)':eval=frame,afade=t=in:st=0:d=1.6:curve=qsin,afade=t=out:st=12:d=2.4:curve=qsin[score];[ambience][score][v0][v1][v2]amix=inputs=5:duration=longest:normalize=0,loudnorm=I=-12:TP=-1:LRA=8,aresample=48000,afade=t=in:st=0:d=0.45:curve=qsin,afade=t=out:st=13.8:d=0.6:curve=qsin,atrim=start="+N(audioOffset)+",asetpts=PTS-STARTPTS[audio]";
                string f = Path.Combine(folder,"cinema-audio-filter.txt"); File.WriteAllText(f,filter);
                return cmd+" -filter_complex_script \""+f+"\" -map 0:v -map [audio] -c:a aac -b:a 192k";
            }
            var json = new JavaScriptSerializer();
            IList metrics = (IList)json.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(Program.Root,"assets","reference-voice","台词.json")))["Metrics"];
            bool spoken = p.VoiceEnabled && p.VoiceVolume > 0 && p.EvaSeconds >= 15;
            if (spoken && starts.Count != 6) throw new InvalidOperationException("六段语音起点记录不完整。");
            string command = " -stream_loop -1 -i \"" + Path.Combine(Program.Root,"assets","eva-terminal.wav") + "\"";
            string filters = "", inputs = "[bgm]", duck = "0";
            if (spoken) for(int i=0;i<6;i++)
            {
                command += " -i \"" + Path.Combine(Program.Root,"assets","reference-voice","cue-"+i+".wav") + "\"";
                double length = Convert.ToDouble(((Dictionary<string, object>)metrics[i])["Seconds"]);
                duck += "+between(t," + N(starts[i]) + "," + N(starts[i]+length) + ")";
                filters += "["+(i+2)+":a]volume="+N(p.VoiceVolume)+",adelay="+(int)Math.Round(starts[i]*1000)+":all=1[v"+i+"];";inputs += "[v"+i+"]";
            }
            filters += "[1:a]volume='"+N(p.BgmEnabled?p.BgmVolume:0)+"*if(gt("+duck+",0),0.1,1)*min(1,t/0.65)':eval=frame[bgm];";
            filters += inputs+"amix=inputs="+(spoken?7:1)+":duration=longest:normalize=0[audio]";
            string path = Path.Combine(folder,"audio-filter.txt");File.WriteAllText(path,filters);
            return command + " -filter_complex_script \"" + path + "\" -map 0:v -map [audio] -c:a aac -b:a 192k";
        }
    }
}
