using System;
using System.Collections.Generic;

// One aligned lobby-only word at offset 96. The host forwards the same
// snapshot to every client, independent of the game input and replay rings.
public sealed class RoomMeter {
    public const int Interval=400, Expiry=3000;
    public static int Advice(int word){return (word>>27)&15;}
    public static string Player(int word,int index){
        if(index==0)return "房主";
        int ms=(word>>(9*(index-1)))&511;
        return ms==0?"测量中":ms==511?"无响应":ms==510?"≥510 ms":ms+" ms";
    }
    public static string Suggest(int word,int count){
        if(count<2)return "等待队友";
        int n=Advice(word);
        if(n<1)return word<0?"等待响应":"测量中";
        return "建议 "+n+" 帧"+(word<0?" · 可能卡顿":"");
    }
    sealed class Peer {
        public readonly List<int> samples=new List<int>();
        public int last;
        public void Add(int now,int ms){
            if(samples.Count==12)samples.RemoveAt(0);
            if(Elapsed(now,last)>Expiry)samples.Clear();
            samples.Add(ms);last=now;
        }
        public int Read(int now,int start,ref int peak,ref bool ready,ref bool warn){
            if(samples.Count>0&&Elapsed(now,last)>Expiry)samples.Clear();
            if(samples.Count==0){
                ready=false;
                if(Elapsed(now,start)>Expiry){warn=true;return 511;}
                return 0;
            }
            int[] a=samples.ToArray();Array.Sort(a);
            if(a.Length<4)ready=false;
            peak=Math.Max(peak,a[(9*a.Length-1)/10]);
            return Math.Min(510,a[a.Length/2]);
        }
    }
    static uint Elapsed(int a,int b){return unchecked((uint)(a-b));}
    readonly Peer[] peers={null,new Peer(),new Peer(),new Peer()};
    readonly int[] sent=new int[8],pending=new int[8],number=new int[8];
    readonly int start;
    int seq;
    public RoomMeter(int now){start=now;}
    public int Sent(int now,int count){
        int id=++seq,i=id&7;
        number[i]=id;sent[i]=now;pending[i]=(1<<count)-2;return id;
    }
    public void Reply(int now,int index,int id){
        if(index<1||index>3||id<=0)return;
        int i=id&7,bit=1<<index;
        if(number[i]!=id||(pending[i]&bit)==0)return;
        pending[i]&=~bit;
        uint ms=Elapsed(now,sent[i]);
        if(ms<=Expiry)peers[index].Add(now,Math.Max(1,(int)ms));
    }
    public int Snapshot(int now,int count){
        int word=0,peak=0;bool ready=count>=2,warn=false;
        for(int i=1;i<count;i++)word|=peers[i].Read(now,start,ref peak,ref ready,ref warn)<<(9*(i-1));
        // A client sends to the host, which waits for all inputs and sends
        // the merged frame back. Budget one full RTT plus one simulation tick.
        if(ready){
            int frames=(peak*60+999)/1000+1;
            word|=Math.Min(8,frames)<<27;warn=frames>8;
        }
        return warn?word|int.MinValue:word;
    }
}
