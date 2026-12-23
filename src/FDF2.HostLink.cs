using System;
using System.IO.MemoryMappedFiles;
using System.Threading;

// Single writer per ring. Publish the frame number last, after the payload.
// The transport window is smaller than the ring, so a stalled reader never
// has to guess whether an entry is still valid.
public sealed class Link : IDisposable {
    const int Slots=128, Local=128, Remote=Local+Slots*12;
    const int History=16, Header=28, Magic=0x32534653;
    public const int MaxPacket=Header+5*History;
    readonly MemoryMappedFile map;
    readonly MemoryMappedViewAccessor v;
    public Link(string id,bool owner) {
        string name=@"Local\SpringSync_"+id;
        map=owner?MemoryMappedFile.CreateNew(name,4096):MemoryMappedFile.OpenExisting(name);
        v=map.CreateViewAccessor();
    }
    public void Init(bool host,int delay,int seed) {
        if(delay<1 || delay>8) throw new ArgumentOutOfRangeException();
        v.Write(0,host?1:0); v.Write(4,delay); v.Write(8,seed);
    }
    public bool Host { get {return v.ReadInt32(0)==1;} }
    public int Delay { get {return v.ReadInt32(4);} }
    public int Seed { get {return v.ReadInt32(8);} }
    public int Latest { get {return v.ReadInt32(12);} }
    public int Error { get {return v.ReadInt32(16);} set {v.Write(16,value);} }
    public int State { get {return v.ReadInt32(20);} set {v.Write(20,value);} }
    public int Stalls { get {return v.ReadInt32(24);} set {v.Write(24,value);} }
    public int Other { get {return v.ReadInt32(28);} }
    static int Slot(int ring,int n) { return ring+12*(n&(Slots-1)); }
    void Store(int ring,int n,int keys,int check) {
        int i=Slot(ring,n);
        v.Write(i+4,keys); v.Write(i+8,check);
        Thread.MemoryBarrier(); v.Write(i,n);
    }
    public void Submit(int n,int keys,int check) {
        if(n!=Latest+1) throw new InvalidOperationException("Non-contiguous input");
        Store(Local,n,keys,check); Thread.MemoryBarrier(); v.Write(12,n);
    }
    public bool Pair(int n,out int p1,out int p2) {
        p1=p2=0;
        if(n<1 || Error!=0) return false;
        int i=Slot(Local,n),j=Slot(Remote,n);
        if(v.ReadInt32(i)!=n || v.ReadInt32(j)!=n) return false;
        Thread.MemoryBarrier();
        if(v.ReadInt32(i+8)!=v.ReadInt32(j+8)) { Error=n; return false; }
        p1=v.ReadInt32((Host?i:j)+4); p2=v.ReadInt32((Host?j:i)+4);
        return true;
    }
    static void Put(byte[] b,int p,int x) {
        b[p]=(byte)x; b[p+1]=(byte)(x>>8); b[p+2]=(byte)(x>>16); b[p+3]=(byte)(x>>24);
    }
    public int WritePacket(byte[] b,ulong room,long nonce) {
        int end=Latest, count=Math.Min(History,end);
        Put(b,0,Magic); Put(b,4,(int)room); Put(b,8,(int)(room>>32));
        Put(b,12,(int)nonce); Put(b,16,(int)(nonce>>32));
        Put(b,20,end); Put(b,24,Error);
        Thread.MemoryBarrier();
        for(int k=0;k<count;k++) {
            int i=Slot(Local,end-k);
            if(v.ReadInt32(i)!=end-k) return 0;
            int start=Header+k*5;
            b[start]=(byte)v.ReadInt32(i+4); Put(b,start+1,v.ReadInt32(i+8));
        }
        return Header+count*5;
    }
    public bool Receive(byte[] b,int size,ulong room,long nonce) {
        if(size<Header || size>MaxPacket || size>b.Length || BitConverter.ToInt32(b,0)!=Magic ||
           BitConverter.ToUInt64(b,4)!=room || BitConverter.ToInt64(b,12)!=nonce) return false;
        int end=BitConverter.ToInt32(b,20), here=Latest;
        if(end<0 || end>here+12 || end<here-24 || size!=Header+Math.Min(History,end)*5) return false;
        int err=BitConverter.ToInt32(b,24);
        if(err!=0 && Error==0) Error=err;
        for(int k=0;k<Math.Min(end,History);k++) {
            int n=end-k,i=Slot(Remote,n);
            if(v.ReadInt32(i)==n) continue;
            int start=Header+k*5;
            Store(Remote,n,b[start],BitConverter.ToInt32(b,start+1));
        }
        if(end>Other) v.Write(28,end);
        return true;
    }
    public void Dispose(){v.Dispose();map.Dispose();}
}