using System;
using Steamworks;
using Net=Steamworks.SteamNetworking;

public sealed partial class Session {
    // TickCount can quantize short trips by nearly a whole frame on Windows.
    static int ProbeClock(){
        return unchecked((int)(long)(System.Diagnostics.Stopwatch.GetTimestamp()*
            (1000.0/System.Diagnostics.Stopwatch.Frequency)));
    }
    const int ProbeChannel=Channel+300;
    const int Size=32,Magic=0x31545452;
    readonly byte[] probeTx=new byte[Size],probeRx=new byte[1024];
    RoomMeter meter;
    int lastProbe,lastReport,group,lastId;
    bool testing;
    static void Put(byte[] b,int i,int x){Buffer.BlockCopy(BitConverter.GetBytes(x),0,b,i,4);}
    void UpdatePeers(Link link,CSteamID[] next,int n,bool allowed){
        if(meter!=null&&testing==allowed&&count==n){
            bool same=true;
            for(int i=0;i<n;i++)same&=seats[i]==next[i];
            if(same)return;
        }
        if(testing)for(int i=0;i<count;i++)
            if(Route(i+1)&&(!allowed||Array.IndexOf(next,seats[i])<0))Net.CloseP2PSessionWithUser(seats[i]);
        int now=ProbeClock();
        testing=allowed;lastId=0;lastProbe=now-RoomMeter.Interval;lastReport=now;
        meter=new RoomMeter(now);link.Latency=0;
        group=17;
        for(int i=0;i<n;i++)group=unchecked(group*31+next[i].m_SteamID.GetHashCode());
        if(allowed)for(int i=0;i<n;i++)if(Route(i+1))Net.AcceptP2PSessionWithUser(next[i]);
    }
    void Measure(Link map,int now){
        if(!testing||count<2||room==CSteamID.Nil)return;
        uint len;CSteamID from;
        for(int i=0;i<24;i++){
            if(!Net.IsP2PPacketAvailable(out len,ProbeChannel)||
               !Net.ReadP2PPacket(probeRx,(uint)probeRx.Length,out len,out from,ProbeChannel))break;
            int seat=Seat(from);
            if(len!=Size||!Route(seat)||BitConverter.ToInt32(probeRx,0)!=Magic||
               BitConverter.ToUInt64(probeRx,4)!=room.m_SteamID||BitConverter.ToInt32(probeRx,12)!=group)continue;
            int id=BitConverter.ToInt32(probeRx,16),kind=BitConverter.ToInt32(probeRx,20);
            if(host){
                if(kind==2)meter.Reply(now,seat-1,id);
            }else if(kind==1){
                Put(probeRx,20,2);
                Net.SendP2PPacket(from,probeRx,Size,EP2PSend.k_EP2PSendUnreliable,ProbeChannel);
                if(id<=0||(id<=lastId&&unchecked((uint)(now-lastReport))<=RoomMeter.Expiry))continue;
                int word=BitConverter.ToInt32(probeRx,24),delay=BitConverter.ToInt32(probeRx,28);
                if(delay<1||delay>8||RoomMeter.Advice(word)>8)continue;
                lastReport=now;lastId=id;map.Latency=word;map.BufferFrames=delay;
            }
        }
        if(!host){
            if(unchecked((uint)(now-lastReport))>RoomMeter.Expiry)map.Latency=int.MinValue|(511<<(9*(role-2)));
            return;
        }
        if(unchecked((uint)(now-lastProbe))<RoomMeter.Interval)return;
        lastProbe=now;
        Put(probeTx,0,Magic);Buffer.BlockCopy(BitConverter.GetBytes(room.m_SteamID),0,probeTx,4,8);
        Put(probeTx,12,group);Put(probeTx,16,meter.Sent(now,count));Put(probeTx,20,1);
        int snapshot=meter.Snapshot(now,count);
        map.Latency=snapshot;Put(probeTx,24,snapshot);Put(probeTx,28,map.BufferFrames);
        for(int j=1;j<count;j++)Net.SendP2PPacket(seats[j],probeTx,Size,EP2PSend.k_EP2PSendUnreliable,ProbeChannel);
    }
}
