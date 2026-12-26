using System;
using System.IO;
using System.Drawing;
using Steamworks;
using MM=Steamworks.SteamMatchmaking;
using Net=Steamworks.SteamNetworking;

public sealed partial class Session : IDisposable {
    const string Tag="night-2877170-a4-team1-rtt";
    public CSteamID room;
    public bool host,busy,approved;
    public string note="Steam 已就绪，请创建房间或输入好友的房间号。";

    readonly CallResult<LobbyCreated_t> created;
    readonly CallResult<LobbyEnter_t> joined;
    readonly Callback<P2PSessionRequest_t> request;
    readonly Callback<P2PSessionConnectFail_t> failed;
    public Session() {
        Net.AllowP2PPacketRelay(true);
        created=CallResult<LobbyCreated_t>.Create(OnCreated);
        joined=CallResult<LobbyEnter_t>.Create(OnJoined);
        request=Callback<P2PSessionRequest_t>.Create(OnRequest);
        failed=Callback<P2PSessionConnectFail_t>.Create(OnFail);
    }
    public void Create(bool test) {
        busy=true; host=true; started=Environment.TickCount; note="正在创建房间…";
        created.Set(MM.CreateLobby(test?ELobbyType.k_ELobbyTypePrivate:ELobbyType.k_ELobbyTypeFriendsOnly,4));
    }
    void OnCreated(LobbyCreated_t c,bool error) {
        busy=false;
        if(error || c.m_eResult!=EResult.k_EResultOK) { note="创建失败  "+c.m_eResult; return; }
        room=new CSteamID(c.m_ulSteamIDLobby);
        if(!MM.SetLobbyData(room,"spring",Tag)) { Leave("房间标记失败"); return; }
        note="房间已创建，请把房间号发给Steam 好友。";
    }
    public void Join(string code) {
        ulong id;
        if(!UInt64.TryParse(code.Trim(),out id) || !new CSteamID(id).IsLobby()) { note="请输入完整的数字房间号。"; return; }
        busy=true; host=false; started=Environment.TickCount; note="正在加入…";
        joined.Set(MM.JoinLobby(new CSteamID(id)));
    }
    void OnJoined(LobbyEnter_t c,bool error) {
        busy=false;
        if(error || c.m_EChatRoomEnterResponse!=1) { note="加入失败，请确认是好友、房间未满。代码 "+c.m_EChatRoomEnterResponse; return; }
        room=new CSteamID(c.m_ulSteamIDLobby);
        if(MM.GetLobbyData(room,"spring")!=Tag || !Friend(MM.GetLobbyOwner(room))) {
            Leave("房间版本不符，或房主不是 Steam 好友。"); return;
        }
        note="等待房主确认并启动游戏…";
    }
    static bool Friend(CSteamID id) {
        return SteamFriends.GetFriendRelationship(id)==EFriendRelationship.k_EFriendRelationshipFriend;
    }
    readonly CSteamID[] seats=new CSteamID[4];
    int count,role,started,lastCallback,lastScan,lastSend,sent,lastError,revision;
    string lastOptions="",written="",roster="";
    long nonce;
    const int Channel=24170;
    readonly byte[] rx=new byte[1024],tx=new byte[Link.MaxPacket];
    int Seat(CSteamID id){
        for(int i=0;i<count;i++)if(seats[i]==id)return i+1;
        return 0;
    }
    bool Route(int id){return host?id>1:id==1;}
    void OnRequest(P2PSessionRequest_t r){
        if((approved||testing)&&Route(Seat(r.m_steamIDRemote)))Net.AcceptP2PSessionWithUser(r.m_steamIDRemote);
    }
    void OnFail(P2PSessionConnectFail_t f){
        if(approved&&Route(Seat(f.m_steamIDRemote)))Leave("连接中断，请重新开房。");
    }
    public void Leave(string why){
        if(approved||testing)for(int i=0;i<count;i++)if(Route(i+1))Net.CloseP2PSessionWithUser(seats[i]);
        if(room!=CSteamID.Nil)MM.LeaveLobby(room);
        room=CSteamID.Nil;testing=false;meter=null;busy=approved=false;note=why;
    }
    public void Dispose(){Leave("");created.Dispose();joined.Dispose();request.Dispose();failed.Dispose();}
    static bool membersAreFriends(CSteamID[] next,int n){
        for(int j=1;j<n;j++)if(!Friend(next[j]))return false;
        return true;
    }
    void Scan(Link link){
        var owner=MM.GetLobbyOwner(room);var me=SteamUser.GetSteamID();
        if(owner==CSteamID.Nil || (host?owner!=me:owner!=seats[0]&&role!=0||owner==me)){
            Leave("房主已离开。");return;
        }
        int n=MM.GetNumLobbyMembers(room);
        if(n<1||n>4){Leave("房间人数异常。");return;}
        var members=new System.Collections.Generic.List<CSteamID>();
        for(int i=0;i<n;i++)members.Add(MM.GetLobbyMemberByIndex(room,i));
        if(approved){
            if(link.Mask==5){
               if(host&&link.Choice!=""&&MM.GetLobbyData(room,"stage")=="")MM.SetLobbyData(room,"stage",link.Choice);
               if(!host&&link.Choice==""){var launch=MM.GetLobbyData(room,"stage");if(launch.Length>0&&launch.Length<=320)link.Choice=launch;}
            }
            for(int i=0;i<count;i++)if(!members.Contains(seats[i])){Leave("队友已退出。");return;}
            return;
        }
        if(!members.Contains(me)||!members.Contains(owner))return;
        if(host){
            var order=new System.Collections.Generic.List<CSteamID>();order.Add(owner);
            for(int i=1;i<count;i++)if(members.Contains(seats[i]))order.Add(seats[i]);
            foreach(var id in members)if(!order.Contains(id))order.Add(id);
            var ids=order.ConvertAll(x=>x.m_SteamID.ToString());
            string current=String.Join(",",ids.ToArray());
            if(current!=roster){
                if(!MM.SetLobbyData(room,"seats",current))return;
                revision++;roster=current;
            }
        }else roster=MM.GetLobbyData(room,"seats");
        var names=roster.Split(',');
        if(names.Length!=n)return;
        var next=new CSteamID[4];
        for(int i=0;i<n;i++){
            ulong x;if(!UInt64.TryParse(names[i],out x))return;
            next[i]=new CSteamID(x);if(!members.Remove(next[i]))return;
        }
        if(next[0]!=owner)return;
        bool allowed=host?membersAreFriends(next,n):Friend(owner);
        UpdatePeers(link,next,n,allowed);
        Array.Copy(next,seats,4);count=n;role=Seat(me);
        link.Room=(long)room.m_SteamID;
        int mine=link.Select;
        if(mine>0&&written!=mine.ToString()){
            MM.SetLobbyMemberData(room,"pick",mine.ToString());written=mine.ToString();
        }
        bool ok=allowed;int picks=0;
        var nick=new string[n];
        for(int i=0;i<n;i++){
            int p=mine;
            if(seats[i]!=me)Int32.TryParse(MM.GetLobbyMemberData(room,seats[i],"pick"),out p);
            picks|=Link.SlotBits(p,i);
            string label=SteamFriends.GetFriendPersonaName(seats[i]).Replace("\r"," ").Replace("\n"," ").Replace("\t"," ").Trim();while(label.Contains("  "))label=label.Replace("  "," ");
            nick[i]=(i+1)+"P "+(seats[i]==me?"自己":label.Substring(0,Math.Min(8,label.Length)));
        }
        link.Count=n;link.Lineup=picks;link.Revision=revision;
        link.Note=!ok?"仅限房主的 Steam 好友":String.Join("  ",nick);
        link.Role=role;
        if(host){
            string settings=link.Mask+","+link.BufferFrames+","+link.Hp;
            if(settings!=lastOptions&&MM.SetLobbyData(room,"nightOptions",settings))lastOptions=settings;
            int start=link.Launch;
            if(start==0)return;
            link.Launch=0;
            int team=Link.Team(picks,n);
            if(!ok||team==0||start!=revision)return;
            nonce=BitConverter.ToInt64(Guid.NewGuid().ToByteArray(),0)&long.MaxValue;
            var spec=roster+";"+nonce+";"+link.BufferFrames+";"+team+";"+link.Mask+";"+link.Hp;
            if(!MM.SetLobbyJoinable(room,false)||!MM.SetLobbyData(room,"sync",spec)){
                Leave("房间信息写入失败，请重试。");return;
            }
            Start(link,team,link.BufferFrames);
        }else{
            var opts=MM.GetLobbyData(room,"nightOptions").Split(',');
            int a,b,c;
            if(opts.Length==3&&int.TryParse(opts[0],out a)&&a>=1&&a<=5&&int.TryParse(opts[1],out b)&&b>=1&&b<=8&&int.TryParse(opts[2],out c)&&c>=1&&c<=4){
              link.Mask=a;link.BufferFrames=b;link.Hp=c;
            }
            string sync=MM.GetLobbyData(room,"sync");
            if(String.IsNullOrEmpty(sync))return;
            int d,team,mask,hp;var fields=sync.Split(';');
            if(fields.Length!=6||!Int32.TryParse(fields[5],out hp)||hp<1||hp>4||fields[0]!=roster||!Int64.TryParse(fields[1],out nonce)||nonce<=0||
               !Int32.TryParse(fields[2],out d)||d<1||d>8||!Int32.TryParse(fields[3],out team)||
               !Int32.TryParse(fields[4],out mask)||mask<1||mask>5||!Link.Ready(mine)||Link.Loadout(team,role-1)!=mine-8){
                Leave("选机数据不一致，请重新开房。");return;
            }
            if(!Link.ValidTeam(team,count)){Leave("无效的机体或型号。");return;}
            link.Hp=hp;link.Mask=mask;Start(link,team,d);
        }
    }
    void Start(Link link,int team,int delay){
        link.Init(role,count,delay,(int)(nonce^(nonce>>32)));
        approved=true;
        for(int i=0;i<count;i++)if(Route(i+1))Net.AcceptP2PSessionWithUser(seats[i]);
        link.Running=team;
    }
    public void Pump(Link map){
        int now=Environment.TickCount;
        if((uint)(now-lastCallback)>=10){SteamAPI.RunCallbacks();lastCallback=now;}
        if(busy&&(uint)(now-started)>20000){created.Cancel();joined.Cancel();busy=false;note="Steam 请求超时。";}
        if(room==CSteamID.Nil)return;
        if((uint)(now-lastScan)>=(approved?500U:90U)){lastScan=now;Scan(map);}
        if(!approved){Measure(map,ProbeClock());return;}
        for(int i=0;i<64;i++){
            uint n;CSteamID from;
            if(!Net.IsP2PPacketAvailable(out n,Channel)||!Net.ReadP2PPacket(rx,(uint)rx.Length,out n,out from,Channel))break;
            int id=Seat(from);
            if(Route(id))map.Receive(rx,(int)n,room.m_SteamID,nonce,id);
        }
        if(host)map.Merge();
        int current=map.Outgoing;
        if(current!=sent||map.Error!=lastError||(uint)(now-lastSend)>=24){
            int n=map.WritePacket(tx,room.m_SteamID,nonce);
            for(int i=0;i<count;i++)if(Route(i+1))Net.SendP2PPacket(seats[i],tx,(uint)n,EP2PSend.k_EP2PSendUnreliable,Channel);
            sent=current;lastError=map.Error;lastSend=now;
        }
    }
}
