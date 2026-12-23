using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Steamworks;
using MM=Steamworks.SteamMatchmaking;
class Bridge {
    static void RoomLoop(Link link,Process game){
        using(var s=new Session()){
            int cmd=link.Cmd;
            if(cmd==2)s.Join(link.Code.ToString());else s.Create(cmd==3);
            while(!game.HasExited&&link.Cmd!=-1){
                link.Alive=Environment.TickCount;
                s.Pump(link);
                if(!s.busy&&s.room==CSteamID.Nil){
                    link.Note=s.note;link.Role=-1;link.Error=-1;return;
                }
                Thread.Sleep(s.approved?2:5);
            }
        }
    }
    static int Main(string[] args) {
        if(args.Length!=2)return 1;
        using(var map=new Link(args[0],false)) {
            bool init=false;
            try {
                if(!(init=SteamAPI.Init()) || SteamUtils.GetAppID().m_AppId!=480 || !SteamUser.BLoggedOn()) throw new Exception("请登录 Steam 并确认可以使用 Spacewar (480)");
                using(var game=Process.GetProcessById(Int32.Parse(args[1]))) RoomLoop(map,game);
                return 0;
            } catch(Exception e) {if(Environment.GetEnvironmentVariable("PAIR_PROBE")!=null)File.WriteAllText("bridge.log",e.ToString());map.Note=e.Message;map.Role=-1;map.Error=-1;return 1;}
            finally {if(init)SteamAPI.Shutdown();}
        }
    }
}