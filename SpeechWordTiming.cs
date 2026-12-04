using System;
using System.Collections.Generic;
using System.Speech.Synthesis;

// 在实际写入 WAV 的同一次合成中记录单词边界，避免凭估计平移整句。
public static class SpeechWordTiming
{
    public sealed class Word
    {
        public string Text {get;set;}
        public int CharacterPosition {get;set;}
        public double Seconds {get;set;}
    }
    public static Word[] Speak(SpeechSynthesizer synth,string text)
    {
        var words=new List<Word>();
        EventHandler<SpeakProgressEventArgs> handler=delegate(object sender,SpeakProgressEventArgs e)
        {
            string word=e.CharacterPosition>=0&&e.CharacterPosition+e.CharacterCount<=text.Length?text.Substring(e.CharacterPosition,e.CharacterCount):e.Text;
            lock(words)words.Add(new Word{Text=word,CharacterPosition=e.CharacterPosition,Seconds=e.AudioPosition.TotalSeconds});
        };
        synth.SpeakProgress+=handler;
        try{synth.Speak(text);}finally{synth.SpeakProgress-=handler;}
        lock(words)return words.ToArray();
    }
}
