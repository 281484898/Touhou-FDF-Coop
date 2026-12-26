using System;
using System.Collections.Generic;
using Steamworks;
namespace Steamworks {
 public enum EP2PSend{k_EP2PSendUnreliable}
 public class CSteamID{
   public static CSteamID Nil=null;
   public ulong m_SteamID;
   public CSteamID(ulong n){m_SteamID=n;}
 }
 public static class SteamNetworking {
    public static CSteamID me;
    static Dictionary<CSteamID, Queue<Tuple<CSteamID,byte[]>>> ports=new Dictionary<CSteamID, Queue<Tuple<CSteamID,byte[]>>>();
    public static void AcceptP2PSessionWithUser(CSteamID id){}
    public static void CloseP2PSessionWithUser(CSteamID id){}
    public static void SendP2PPacket(CSteamID id,byte[] bytes,uint length, EP2PSend mode,int ch){
      if(!ports.ContainsKey(id))ports[id]=new Queue<Tuple<CSteamID,byte[]>>();
      var packet=new byte[length]; Array.Copy(bytes,packet,length);
      ports[id].Enqueue(Tuple.Create(me,packet));
    }
    public static bool IsP2PPacketAvailable(out uint size,int ch){
      size=32;return ports.ContainsKey(me)&&ports[me].Count>0;
    }
    public static bool ReadP2PPacket(byte[] dest,uint cap,out uint size,out CSteamID from,int ch){
       var p=ports[me].Dequeue();size=(uint)p.Item2.Length;from=p.Item1;Array.Copy(p.Item2,dest,size);return true;
    }
 }
}
public sealed partial class Session{
 const int Channel=24170;
 CSteamID room=new CSteamID(88);
 CSteamID[] seats=new CSteamID[4];
 int count,role;
 bool host;
 Link map=new Link(Guid.NewGuid().ToString("N"),true);
 bool Route(int id){return host?id>1:id==1;}
 int Seat(CSteamID id){return Array.IndexOf(seats,id)+1;}
 static CSteamID[] team={new CSteamID(1),new CSteamID(2),new CSteamID(3),new CSteamID(4)};
 void Join(int index,int n){
    role=index+1;host=index==0;
    var next=new CSteamID[4];Array.Copy(team,next,n);
    UpdatePeers(map,next,n,true);Array.Copy(next,seats,4);count=n;
    map.BufferFrames=host?5:1;
 }
 void Pump(int now){SteamNetworking.me=seats[role-1];Measure(map,now);}
 static void Check(bool pass,string what){if(!pass)throw new Exception(what);Console.WriteLine("OK "+what);}
 public static void Main(){
    Session[] party={new Session(),new Session(),new Session(),new Session()};
    for(int i=0;i<4;i++)party[i].Join(i,4);
    var h=party[0];int now=ProbeClock()+100;
    for(int j=0;j<7;j++,now+=400){
        h.Pump(now);
        int[] delay={0,25,45,95};
        for(int k=1;k<=3;k++){party[k].Pump(now+delay[k]/2);h.Pump(now+delay[k]);}
        if(j==3)Check(RoomMeter.Advice(h.map.Latency)==0,"4 samples per seat required");
    }
    foreach(var p in party)Check(RoomMeter.Advice(p.map.Latency)==7&&p.map.BufferFrames==5&&RoomMeter.Player(p.map.Latency,3)=="95 ms","all seats agree, no automatic change");
    party[1].Pump(now+3400);h.Pump(now+3400);
    Check(RoomMeter.Advice(party[1].map.Latency)==0&&RoomMeter.Player(h.map.Latency,2)=="无响应","timeout clears advice");
    for(int i=0;i<2;i++)party[i].Join(i,2);
    now+=4000;
    for(int i=0;i<6;i++,now+=400){h.Pump(now);party[1].Pump(now+12);h.Pump(now+25);}
    Check(RoomMeter.Advice(h.map.Latency)==3,"new roster excludes departed players");
    now=int.MaxValue-20;
    RoomMeter m=new RoomMeter(now);
    for(int j=0;j<12;j++,now+=400){
       int id=m.Sent(now,2);m.Reply(now+(j==2?290:50),1,id);m.Reply(now+310,1,id);
    }
    Check(RoomMeter.Advice(m.Snapshot(now,2))==4,"wraparound, duplicates and isolated outlier");
    int a=m.Sent(now,2);m.Reply(now+166,1,a);
    int word=m.Snapshot(now+200,2);
    Check(RoomMeter.Advice(word)==8&&word<0,"jitter cap and warning");
    foreach(var p in party)p.map.Dispose();
 }
}
