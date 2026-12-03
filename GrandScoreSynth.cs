using System;
using System.IO;
using System.Text;

// 原创短篇管弦与合唱合成配乐：开放五度、宽声场弦乐、铜管和低频打击乐。
public static class GrandScoreSynth
{
    private const int Rate=48000;
    private const double Duration=14.4;
    private static double Note(int midi){return 440*Math.Pow(2,(midi-69)/12.0);}
    private static double Sin(double f,double t){return Math.Sin(2*Math.PI*f*t);}
    private static double Smooth(double x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
    private static double Horn(double f,double t)
    {
        double sum=0;for(int h=1;h<=9;h++)sum+=Math.Sin(2*Math.PI*f*h*t+.012*Sin(5.1,t))/Math.Pow(h,1.65);
        return sum;
    }
    private static double Strings(double f,double t,double phase)
    {
        double sum=0;for(int h=1;h<=7;h++)sum+=(Sin(f*h*.998,t+phase)+Sin(f*h*1.002,t+phase*.7))/(2*Math.Pow(h,1.7));
        return sum;
    }
    private static double Choir(double f,double t,double phase)
    {
        double sum=0;for(int h=1;h<=14;h++){double hz=f*h;double formant=.6*Math.Exp(-Math.Pow((hz-650)/240,2))+.35*Math.Exp(-Math.Pow((hz-1150)/350,2))+.12/h;sum+=formant*Sin(hz,t+phase);}
        return sum;
    }
    public static void Main(string[] args)
    {
        int length=(int)(Duration*Rate);var left=new double[length];var right=new double[length];uint noise=127731;
        double[] chordTimes={0,3.6,7.2,10.8,12.8,14.4};int[] roots={38,34,41,36,38};
        int[][] chords={new[]{0,3,7,14},new[]{0,4,7,14},new[]{0,4,7,12},new[]{0,4,7,14},new[]{0,4,7,12}};
        double[] melodyTimes={.8,2.0,3.8,5.1,6.9,8.1,9.8,11.0,12.7,13.3};int[] melody={62,69,72,74,77,76,74,69,74,78};
        for(int i=0;i<length;i++)
        {
            double t=i/(double)Rate,l=0,r=0;
            for(int c=0;c<5;c++)
            {
                double attack=Smooth((t-chordTimes[c])/.7),release=1-Smooth((t-chordTimes[c+1])/.6),env=attack*release;
                if(env<.00001)continue;
                for(int n=0;n<4;n++)
                {
                    double f=Note(roots[c]+24+chords[c][n]),pan=n/3.0;
                    double ensemble=.024*Strings(f,t,n*.012)*env;
                    l+=ensemble*(1.2-.4*pan);r+=ensemble*(.8+.4*pan);
                    double choir=.012*Choir(Note(roots[c]+12+chords[c][n]),t,n*.007)*env*Smooth(t/3);
                    l+=choir;r+=choir*.96;
                }
                double bass=.055*(Sin(Note(roots[c]),t)+.2*Sin(Note(roots[c])*2,t))*env;l+=bass;r+=bass;
            }
            for(int n=0;n<melody.Length;n++)
            {
                double age=t-melodyTimes[n],dur=n+1<melody.Length?melodyTimes[n+1]-melodyTimes[n]+.2:1.15;
                if(age<0||age>dur)continue;double env=Smooth(age/.13)*(1-Smooth((age-dur+.32)/.32));
                double lead=.060*Horn(Note(melody[n]),t)*env*(.6+.4*Smooth(t/8));
                l+=lead;r+=lead*.95;
            }
            double beat=t%1.2,hit=Math.Exp(-beat*12)*(1-Math.Exp(-beat*150));
            double drum=.095*Math.Sin(2*Math.PI*(41*beat+4*(1-Math.Exp(-beat*22))))*hit;
            l+=drum;r+=drum;
            noise=1664525*noise+1013904223;double white=((noise>>8)/8388608.0)-1;
            double swell=0;foreach(double at in new[]{3.6,7.2,10.8,12.8})swell+=Math.Exp(-Math.Pow((t-at)/.36,2));
            double cymbal=white*.012*swell*(.5+.5*Sin(9300,t));l+=cymbal;r-=cymbal*.7;
            double edge=Smooth(t/.4)*(1-Smooth((t-13.7)/.7));left[i]=l*edge;right[i]=r*edge;
        }
        var wetL=new double[length];var wetR=new double[length];double peak=0;
        for(int i=0;i<length;i++)
        {
            double l=left[i],r=right[i];double[] delays={.037,.083,.149,.267,.431,.677,.947};
            for(int k=0;k<delays.Length;k++){int at=i-(int)(Rate*delays[k]);if(at<0)continue;double gain=.14*Math.Pow(.77,k);l+=(k%2==0?right[at]:left[at])*gain;r+=(k%2==0?left[at]:right[at])*gain;}
            wetL[i]=l;wetR[i]=r;peak=Math.Max(peak,Math.Max(Math.Abs(l),Math.Abs(r)));
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0])));
        using(var w=new BinaryWriter(File.Create(args[0])))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+length*4);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(Rate);w.Write(Rate*4);w.Write((short)4);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(length*4);
            double gain=.86/Math.Max(.001,peak);for(int i=0;i<length;i++){double fade=1-Smooth((i/(double)Rate-14.05)/.35);w.Write((short)(wetL[i]*gain*fade*32767));w.Write((short)(wetR[i]*gain*fade*32767));}
        }
    }
}
