using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using THMHJ;

public static partial class Night {
 enum Screen { Entry, Code, Connecting, Room }
 static bool inLobby=Environment.GetEnvironmentVariable("NIGHT_LOBBY")=="1"&&net==null;
 static bool menuVisible,locked,connectingHost,registered;
 static Screen page;
 static Link lobby;
 static Process helper;
 static bool typeB;
 static int MySelection{get{return Link.Selection(choice,typeB,locked);}}
 static int cursor,entry,choice=1,difficulty=2,buffer=4,multiplier=1;
 static int toastUntil,startedAt,launchUntil,menuTime,holdTime,heldMenu;
 static string roomCode="",toast="";
 static readonly string[] pilots={"博丽灵梦","雾雨魔理沙","东风谷早苗","藤原妹红"};
 static readonly string[] diffs={"Easy","Normal","Hard","Lunatic","房主选关"};
 static KeyboardState previous;
 static int oldPad,digit;
 static bool showPad;
 static readonly Buttons[] menuKeys={Buttons.DPadUp,Buttons.DPadDown,Buttons.DPadLeft,Buttons.DPadRight,
    Buttons.LeftThumbstickUp,Buttons.LeftThumbstickDown,Buttons.LeftThumbstickLeft,Buttons.LeftThumbstickRight,
    Buttons.A,Buttons.B,Buttons.X,Buttons.Y,Buttons.Start,Buttons.Back};
 static int RoomPad(){
    bool native=_yCA._p8();
    var fallback=native?default(GamePadState):GamePad.GetState(PlayerIndex.One);
    int p=0;
    foreach(var b in menuKeys)if(native?_yCA._vF(b):fallback.IsButtonDown(b))p|=(int)b;
    return p;
 }
 static KeyboardState KeyboardSample(){return Keyboard.GetState();}
 static bool Tap(KeyboardState k,Keys key){return k.IsKeyDown(key)&&previous.IsKeyUp(key);}
 static bool HeldPad(int p,Buttons b){return (p&(int)b)!=0;}
 static bool Pad(int p,Buttons b){return HeldPad(p&~oldPad,b);}
 static int Cycle(int value,int delta,int size){return (value+delta+size)%size;}
 static void Sound(_c8 m,string name){if(m._NE!=null)m._D1(name);}
 static void Toast(string msg){toast=msg;toastUntil=menuTime+180;}
 static void Change(Screen next){page=next;toast="";cursor=0;heldMenu=holdTime=0;launchUntil=0;}
 static void CopyNumber(bool write){
    bool ok=false;string text=write?lobby.Room.ToString():"";
    var worker=new Thread(new ThreadStart(delegate{
      try{
        if(write)System.Windows.Forms.Clipboard.SetText(text);
        else text=System.Windows.Forms.Clipboard.GetText().Trim();
        ok=true;
      }catch(Exception){}
    }));
    worker.IsBackground=true;worker.SetApartmentState(ApartmentState.STA);worker.Start();
    if(!worker.Join(600)||!ok){Toast(write?"复制失败，请手动记录房间号":"无法读取剪贴板，请手动输入");return;}
    if(write){Toast("已复制房间号");return;}
    long idValue;
    if(text.Length>19||!long.TryParse(text,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out idValue)||idValue<=0){Toast("请复制完整的数字房间号");return;}
    roomCode=text;toast="";
 }
 static void ReleaseRoom(){
    if(addon!=null){addon.Dispose();addon=null;}
    if(lobby!=null){lobby.Cmd=-1;lobby.Dispose();lobby=null;}
    if(helper!=null){helper.Dispose();helper=null;}
    locked=false;
 }
 static void SetOptions(){
    lobby.Mask=difficulty;lobby.Hp=multiplier;lobby.BufferFrames=buffer;
 }
 static void BeginRoom(bool host){
    long number=0;
    if(!host&&(!long.TryParse(roomCode,out number)||number<=0)){Toast("请输入房间号");return;}
    connectingHost=host;
    try{
       string token=Guid.NewGuid().ToString("N");
       roomToken=token;lobby=new Link(token,true);lobby.Select=MySelection;lobby.Cmd=host?1:2;lobby.Code=number;
       if(host)SetOptions();
       startedAt=lobby.Alive=Environment.TickCount;
       string dir=Path.GetFullPath(@"..\Peer");
       var start=new ProcessStartInfo(Path.Combine(dir,"Bridge.exe"),token+" "+Process.GetCurrentProcess().Id){
          WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
       // The independent room helper uses its own Steam app context in Peer.
       foreach(var key in new[]{"SteamAppId","SteamGameId","SteamOverlayGameId"})start.EnvironmentVariables.Remove(key);
       helper=Process.Start(start);
       if(!registered){AppDomain.CurrentDomain.ProcessExit+=delegate{try{ReleaseRoom();}catch{}};registered=true;}
       Change(Screen.Connecting);
    }catch(Exception){ReleaseRoom();Toast("无法打开联机组件，请检查 NightMod 下的 Peer 文件夹");}
 }
 static bool CheckRoom(){
    if(lobby==null)return false;
    if(lobby.Error!=0||helper.HasExited||unchecked((uint)(Environment.TickCount-lobby.Alive))>24000||
       page==Screen.Connecting&&unchecked((uint)(Environment.TickCount-startedAt))>26000){
       string message=lobby.Note;
       if(lobby.Error==0||String.IsNullOrWhiteSpace(message))message="连接中断，请重新建房或加入";
       ReleaseRoom();Change(connectingHost?Screen.Entry:Screen.Code);Toast(message);return false;
    }
    if(lobby.Running!=0){
       net=lobby;OptionalInput.Open();inLobby=false;menuVisible=false;
       DropMenu();
       return true;
    }
    if(page==Screen.Connecting&&lobby.Role>0&&lobby.Room!=0)Change(Screen.Room);
    return false;
 }
 static bool LobbyTick(_c8 m){
    menuTime++;
    if(CheckRoom())return true;
    KeyboardState k=KeyboardSample();
    var pad=RoomPad();
    if(!game.IsActive||game._ly!=0){previous=k;oldPad=pad;heldMenu=0;return false;}
    if((pad&~oldPad)!=0)showPad=true;
    else if(k!=previous&&k!=default(KeyboardState))showPad=false;
    bool ok=Tap(k,Keys.Z)||Tap(k,Keys.Enter)||Pad(pad,Buttons.A)||Pad(pad,Buttons.Start);
    bool cancel=Tap(k,Keys.X)||Tap(k,Keys.Escape)||Pad(pad,Buttons.B)||Pad(pad,Buttons.Back);
    bool copy=Tap(k,Keys.C)||Pad(pad,Buttons.Y);
    bool paste=Tap(k,Keys.V)||Pad(pad,Buttons.X);
    int direction=k.IsKeyDown(Keys.Up)||HeldPad(pad,Buttons.DPadUp)||HeldPad(pad,Buttons.LeftThumbstickUp)?1:
       k.IsKeyDown(Keys.Down)||HeldPad(pad,Buttons.DPadDown)||HeldPad(pad,Buttons.LeftThumbstickDown)?2:
       k.IsKeyDown(Keys.Left)||HeldPad(pad,Buttons.DPadLeft)||HeldPad(pad,Buttons.LeftThumbstickLeft)?3:
       k.IsKeyDown(Keys.Right)||HeldPad(pad,Buttons.DPadRight)||HeldPad(pad,Buttons.LeftThumbstickRight)?4:0;
    if(heldMenu!=direction)holdTime=0;
    heldMenu=direction;
    if(holdTime++>0&&(holdTime<21||holdTime%6!=0))direction=0;
    int dy=direction==1?-1:direction==2?1:0;
    int dx=direction==3?-1:direction==4?1:0;
    if(page==Screen.Code&&!cancel){
       if(paste)CopyNumber(false);
       if(dy!=0){digit=Cycle(digit,-dy,10);toast="";}
       if(dx>0&&holdTime==1&&roomCode.Length<19){roomCode+=digit;toast="";}
       if((dx<0||Tap(k,Keys.Back))&&roomCode.Length>0){roomCode=roomCode.Substring(0,roomCode.Length-1);toast="";}
       for(int j=0;j<=9;j++)if((Tap(k,(Keys)((int)Keys.D0+j))||Tap(k,(Keys)((int)Keys.NumPad0+j)))&&roomCode.Length<19){
          roomCode+=j;toast="";
       }
    }
    previous=k;oldPad=pad;
    if(cancel){
       Sound(m,"select");
       if(page==Screen.Entry){game.Exit();return false;}
       if(page==Screen.Room&&locked){locked=false;lobby.Select=MySelection;return false;}
       var back=page==Screen.Connecting&&!connectingHost?Screen.Code:Screen.Entry;
       ReleaseRoom();Change(back);return false;
    }
    if(page==Screen.Entry){
       if(dy!=0){entry=Cycle(entry,dy,3);toast="";Sound(m,"select");}
       if(ok){Sound(m,"ok");if(entry==0)BeginRoom(true);else if(entry==1){digit=0;Change(Screen.Code);}else game.Exit();}
    }else if(page==Screen.Code){
       if(ok){Sound(m,"ok");BeginRoom(false);}
    }else if(page==Screen.Room){
       if(copy)CopyNumber(true);
       if(launchUntil>menuTime)return false;
       if(lobby.Host&&paste){
          int recommended=RoomMeter.Advice(lobby.Latency);
          if(recommended>0){buffer=recommended;SetOptions();Toast("已采用建议缓冲 "+buffer+" 帧");}
          else Toast("请等待延迟测量完成");
          return false;
       }
       if(!locked&&dy!=0){cursor=Cycle(cursor,dy,lobby.Host?5:2);Sound(m,"select");}
       if(!locked&&dx!=0){
         Sound(m,"select");toast="";
         if(cursor==0){choice=Cycle(choice-1,dx,4)+1;lobby.Select=MySelection;}
         else if(cursor==1){typeB=!typeB;lobby.Select=MySelection;}
         else if(cursor==2)difficulty=Cycle(difficulty-1,dx,5)+1;
         else if(cursor==3)multiplier=Cycle(multiplier-1,dx,4)+1;
         else buffer=Cycle(buffer-1,dx,8)+1;
         if(lobby.Host)SetOptions();
       }
       if(ok){
          if(lobby.Host){
             if(Link.Team(lobby.Lineup,lobby.Count)==0)Toast(lobby.Count<2?"请等待至少一位好友加入":"请等待所有队友准备");
             else{Sound(m,"ok");SetOptions();lobby.Launch=lobby.Revision;launchUntil=menuTime+45;}
          }else{Sound(m,"ok");locked=!locked;lobby.Select=MySelection;}
       }
    }
    return false;
 }
}
