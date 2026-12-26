using System;
using System.Collections.Generic;
using System.Threading;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using THMHJ;
using G=THMHJ.Main;
using Shots=THMHJ.SelfBarrageManager;
public static partial class Pair {
    static G app;
    sealed class Pilot {
        public Character ship;
        public int pick,input,previous,life,bomb,power,index;
        public bool down,ready;
        public float basic,support;
        public List<SelfBarrage> rounds;
        public SelfBarrage[] pool;
        public Pilot(int id){pick=id;}
        public bool Vulnerable{get{return !down&&!ship.Ban&&!ship.Dis&&!ship.free&&!ship.Wudi&&!ship.invincible;}}
        public void SwapGuns(){
            Swap(ref Shots.SBArray,ref rounds);Swap(ref Shots.SBPool,ref pool);
            Swap(ref Shots.instanceID,ref index);
            Swap(ref EquipShoot.btime,ref basic);Swap(ref EquipShoot.ctime,ref support);
        }
        public void SwapStock(THMHJ.Game g){
            Swap(ref g.Life,ref life);Swap(ref g.Bomb,ref bomb);Swap(ref g.Point,ref power);
        }
        public void Input(int bits){previous=input;input=bits&127;}
    }
    static Pilot[] crew={new Pilot(1),new Pilot(2),new Pilot(3),new Pilot(4)};
    static int count=2,localCount=2;
    static Character first;
    static bool drawing;
    static int pick1{get{return crew[0].pick;}}
    static void Swap<T>(ref T a,ref T b){T x=a;a=b;b=x;}
    static bool Active{get{return first!=null && app!=null && app.game!=null && app.game.Actor==first && !G.Replay;}}
    static float StartX(int i){return 224+(2*i-count+1)*30;}
    static void Spawn(Character leader){
        var r=app.game.gr;
        first=leader;crew[0].ship=leader;ResetStock(app.game);
        leader.SetPosition(new Vector2(StartX(0),420));
        for(int n=1;n<count;n++){
            var p=crew[n];
            p.rounds=new List<SelfBarrage>();p.pool=new SelfBarrage[Shots.SBPool.Length];
            for(int i=0;i<p.pool.Length;i++)p.pool[i]=new SelfBarrage();
            p.basic=p.support=p.index=0;
            p.SwapGuns();
            try{
                p.ship=new Character(r.characterset,new Sprite(r.actor.Texture),new Sprite(r.judge.Texture,r.judge.rect),r.selfbarrage,r.items,(Cname)p.pick);
                p.ship.body.color.a=1f;p.ship.SetPosition(new Vector2(StartX(n),420));p.ship.Init();
            }finally{p.SwapGuns();}
        }
    }
    static readonly Predicate<SelfBarrage> Expired=delegate(SelfBarrage b){return b.needDelete;};
    static int Survivor(){
        for(int i=0;i<count;i++)if(!crew[i].down)return i;
        return -1;
    }
    public static void Both(Character player,CSManager effects,EnemyManager enemies,Boss boss){
        if(G.Replay||!started){player.Update(effects,enemies,boss);return;}
        if(first!=player)Spawn(player);
        var game=app.game;
        if(game.GameOver||game.Pause||game.Finished)return;
        Shots.SBArray.RemoveAll(Expired);
        Tick(player,effects,enemies,boss,ref crew[0].down);
        var state=G.keyboardstat;var previous=G.prekeyboard;var type=G.Character;
        for(int i=1;i<count;i++){
            var p=crew[i];if(p.down)continue;
            p.rounds.RemoveAll(Expired);
            p.ship.Ban=player.Ban;
            G.keyboardstat=cache[p.input];G.prekeyboard=cache[p.previous];
            game.Actor=p.ship;G.Character=p.ship.type;
            p.SwapGuns();p.SwapStock(game);
            try{if(probe!=null)ticks++;Tick(p.ship,effects,enemies,boss,ref p.down);}
            finally{p.SwapStock(game);p.SwapGuns();game.Actor=player;G.Character=type;G.keyboardstat=state;G.prekeyboard=previous;}
        }
        int lead=Survivor();
        if(lead<0){game.DeathProcess();return;}
        if(lead!=0){first.Dis=false;first.SetPosition(crew[lead].ship.Position());}
    }
    public static bool Focus(Keys k,Character who){
        for(int i=1;i<count;i++)if(crew[i].ship==who)return (crew[i].input&64)!=0;
        return G.IsKeyDown(k);
    }
    public static void SecondDraw(SpriteBatch sb,Vector2 quake){
        if(drawing||!Active)return;
        drawing=true;faded=false;
        var old=G.keyboardstat;
        try{
            for(int i=1;i<count;i++){
                var p=crew[i];if(p.down)continue;
                if(probe!=null)drawn++;
                p.SwapGuns();G.keyboardstat=cache[p.input];
                faded=i!=View;
                try{p.ship.Draw(sb,false,quake);}finally{p.SwapGuns();faded=false;}
            }
        }finally{G.keyboardstat=old;drawing=false;}
        for(int i=0;i<count;i++)if(!crew[i].down)Marker(sb,crew[i].ship.Position()+quake,i);
    }
    static Texture2D white;
    static readonly Color[] colors={new Color(255,130,180),new Color(88,241,255),new Color(255,213,80),new Color(128,255,133)};
    static void Marker(SpriteBatch sb,Vector2 p,int id){
        if(white==null||white.IsDisposed||white.GraphicsDevice!=sb.GraphicsDevice){
            white=new Texture2D(sb.GraphicsDevice,1,1);white.SetData(new Color[]{Color.White});
        }
        int x=(int)p.X,y=(int)p.Y+22;
        sb.Draw(white,new Rectangle(x-8,y-1,17,4),Color.Black*.7f);
        for(int i=0;i<=id;i++)sb.Draw(white,new Rectangle(x-7+i*16/(id+1),y,16/(id+1)-1,2),colors[id]*(id==View?1f:.52f));
    }
    public static void EnemyHit(Enemy e,Character actor){
        if(!Missing(actor))e.Judge(actor);
        if(Active&&actor==first)for(int i=1;i<count;i++)if(crew[i].Vulnerable)e.Judge(crew[i].ship);
    }
    public static void BossHit(Boss e,Character actor){
        if(!Missing(actor))e.Judge(actor);
        if(Active&&actor==first)for(int i=1;i<count;i++)if(crew[i].Vulnerable)e.Judge(crew[i].ship);
    }
    // The engine only checks collisions for the primary actor. Keep testing the other
    // slots while 1P is invulnerable, respawning or out of lives.
    public static bool CheckDis(Character c){return c.Dis&&!Active;}
    public static bool CheckFree(Character c){return c.free&&!Active;}
    public static bool CheckBomb(Character c){return c.Wudi&&!Active;}
    static Link link;
    static System.Diagnostics.Process bridge;
    static int page,cursor,delay=4;
    static bool started,locked;
    static int mine=1,role=1;
    static void Unready(){locked=false;foreach(var p in crew)p.ready=false;}
    static bool AllReady(int begin){
        if(count<2)return false;
        for(int i=begin;i<count;i++)if(!crew[i].ready)return false;
        return true;
    }
    static string originalTitle;
    static string code="",notice="",name="",root;
    static KeyboardState prev;
    static int demoTicks,spawnTicks,drawn,ticks;
    static string probe=Environment.GetEnvironmentVariable("PAIR_PROBE");

    static bool Tap(Keys k){return ControllerTap(k)||(G.keyboardstat.IsKeyDown(k)&&prev.IsKeyUp(k));}
    static void Free() {
        if(link!=null){link.Cmd=-1;link.Dispose();link=null;}
        if(bridge!=null){bridge.Dispose();bridge=null;}
        name="";Unready();
    }
    static void Back(){Free();page=0;}
    static void Connect(int cmd){
        long number=0;
        if(cmd==2 && (!Int64.TryParse(code,out number)||number<=0)){notice="请输入完整数字房间号";return;}
        try {
            var id=Guid.NewGuid().ToString("N");
            link=new Link(id,true);link.Code=number;link.BufferFrames=delay;link.Hp=cmd==2?2:hpUnits;if(cmd!=2){
                var records=SPECIAL.LoadPlayData();
                link.Mask=RoomProgress(app.entrance.practicedata,records);
                link.Spells=PracticeSnapshot(records);
            }
            link.Cmd=cmd;mine=cmd==2?2:crew[0].pick;locked=false;
            string dir=Path.Combine(root,"FestivalPair");
            var psi=new System.Diagnostics.ProcessStartInfo(Path.Combine(dir,"Bridge.exe"),id+" "+System.Diagnostics.Process.GetCurrentProcess().Id);
            psi.WorkingDirectory=dir;psi.UseShellExecute=false;psi.CreateNoWindow=true;
            psi.EnvironmentVariables.Remove("SteamAppId");psi.EnvironmentVariables.Remove("SteamGameId");
            bridge=System.Diagnostics.Process.Start(psi);page=2;notice="";
        }catch(Exception e){if(probe!=null)File.WriteAllText(Path.Combine(root,"FestivalPair","connect.log"),e.ToString());Back();notice=e.Message;}
    }
    static void Go(){
        roomSpells=link==null?null:link.Spells;
        started=true;localView=0;page=4;title=originalTitle+"   |   "+(link==null?"同屏 "+count+"P":role+"P / "+count+"人");
        title+="    "+BossLabel;
        G.WindowTitle=title+(link==null?"    F2  重新选机":"");
        G.keyboardstat=G.prekeyboard=cache[0];
        if(link!=null){G.rand=new Random(link.Seed);G.Level=Difficulty.NORMAL;G.Character=(Cname)pick1;}
        foreach(var p in crew)p.ready=true;notice="";
    }
    static int Move(int p,int dir){return (p+3+dir)%4+1;}
    static bool ClipboardText(bool copy) {
        bool ok=false; string tmp=link!=null?link.Room.ToString():"";
        var t=new Thread(delegate(){
            try {
                if(copy)System.Windows.Forms.Clipboard.SetText(tmp);
                else tmp=System.Windows.Forms.Clipboard.GetText().Trim();
                ok=true;
            }catch{}
        });
        t.SetApartmentState(ApartmentState.STA);t.Start();t.Join(450);
        if(ok&&!copy) {long n;if(tmp.Length>19||!long.TryParse(tmp,out n)||n<=0)return false;code=tmp;}
        return ok;
    }
    // Integer half-steps are shared verbatim between the lobby and all peers.
    static int hpUnits=2;
    static string BossLabel {get{return "BOSS 血量  "+(hpUnits/2)+((hpUnits&1)==0?"":".5")+"×";}}
    static void AdjustBoss(){
        if(Tap(Keys.Up)||Tap(Keys.Down)){
            hpUnits=Math.Max(2,Math.Min(8,hpUnits+(Tap(Keys.Up)?1:-1)));
            notice="";
        }
    }
    public static int ScaleBoss(int original){
        if(original<=0||!started||G.Replay)return original;
        return (int)Math.Min(int.MaxValue,((long)original*hpUnits+1)/2);
    }
    static void Menu(){
        bool yes=Tap(Keys.Z)||Tap(Keys.Enter),no=Tap(Keys.X)||Tap(Keys.Escape);
        bool left=Tap(Keys.Left),right=Tap(Keys.Right);
        if(page==0) {
            if(Tap(Keys.Up)||Tap(Keys.Down)){cursor=(cursor+(Tap(Keys.Up)?2:1))%3;notice="";}
            if((left||right)&&cursor==0)localCount=2+(localCount-2+(left?2:1))%3;
            else if(left||right)delay=Math.Max(1,Math.Min(8,delay+(left?-1:1)));
            if(yes){
                notice="";
                if(cursor==0){count=localCount;role=1;page=3;Unready();}
                else if(cursor==1)Connect(1);
                else {number=0;page=1;}
            } else if(no)app.Exit();
            return;
        }
        if(page==1) {
            if(no){page=0;notice="";return;}
            for(int i=0;i<=9;i++)if((Tap((Keys)((int)Keys.D0+i))||Tap((Keys)((int)Keys.NumPad0+i)))&&code.Length<19)code+=i;
            if(Tap(Keys.Up)||Tap(Keys.Down)){number=(number+(Tap(Keys.Up)?1:9))%10;notice="";}
            if(right&&code.Length<19){code+=number;notice="";}
            if((left||Tap(Keys.Back))&&code.Length>0)code=code.Substring(0,code.Length-1);
            if(Tap(Keys.Delete))code="";
            if(Tap(Keys.V))notice=ClipboardText(false)?"":"剪贴板里没有有效的房间号";
            if(yes)Connect(2);
            return;
        }
        if(link!=null){
            int team=link.Running;
            if(team>0){
                count=link.Count;role=link.Role;hpUnits=team>>16;
                for(int i=0;i<count;i++)crew[i].pick=(team>>(i*4))&15;
                Go();return;
            }
            if(link.Role<0||bridge.HasExited){
                string msg=link.Note;Back();notice=msg.Length==0?"连接失败，请检查 Steam 登录状态":msg;return;
            }
            if(no&&locked){locked=false;link.Select=mine;notice="";return;}
            if(no){notice="";Back();return;}
            if(page==2){if(link.Role>0){page=3;link.Select=mine;}return;}
            if(Tap(Keys.C))notice=ClipboardText(true)?"房间号已复制":"复制失败，请手动输入";
            int seats=link.Count,seat=link.Role;
            if(seat<1||seat>seats||seats>4)return;
            role=seat;count=seats;name=link.Note;
            if(role==1){
                AdjustBoss();link.Hp=hpUnits;
                int proposed=RoomMeter.Advice(link.Latency);
                if(Tap(Keys.PageUp))delay=Math.Min(8,delay+1);
                if(Tap(Keys.PageDown))delay=Math.Max(1,delay-1);
                if(Tap(Keys.V)&&proposed>0)delay=proposed;
                link.BufferFrames=delay;
            }else hpUnits=link.Hp;
            int lineup=link.Lineup;
            for(int i=0;i<count;i++){
                int v=(lineup>>(i*4))&15;
                crew[i].ready=v>4;crew[i].pick=v==0?i+1:(v-1)%4+1;
            }
            if(!locked&&(left||right)){mine=Move(mine,left?-1:1);notice="";}
            crew[role-1].pick=mine;
            if(role==1){
                if(yes){
                    if(AllReady(1)){link.Select=mine;link.Launch=link.Revision;notice="";}
                    else notice="请等待所有队友就绪";
                }
                if(AllReady(1)&&notice.StartsWith("请等"))notice="";
            }else if(yes)locked=true;
            crew[role-1].ready=locked;link.Select=mine+(locked?4:0);
        }else{
            if(no){notice="";Back();return;}
            AdjustBoss();
            for(int i=0;i<count;i++){
                var k=localKeys[i];var p=crew[i];
                if(Tap(k[2])||Tap(k[3])){p.pick=Move(p.pick,Tap(k[2])?-1:1);p.ready=false;}
                if(Tap(k[4]))p.ready=!p.ready;
            }
            if(Tap(Keys.Enter)||AllReady(0))Go();
        }
    }
    static Keys[] keys;
    static void LoadKeys(){
        keys=(Keys[])mapping.Clone();
        string[] names={"KeyboardUp","KeyboardDown","KeyboardLeft","KeyboardRight","KeyboardConfirm","KeyboardSpecial","KeyboardSlow","KeyboardPause"};
        string cfg=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"custom.ini");
        if(!File.Exists(cfg))return;
        foreach(string line in File.ReadAllLines(cfg)){
            int sep=line.IndexOf('=');
            if(sep<0)continue;
            int i=Array.IndexOf(names,line.Substring(0,sep).Trim());
            Keys k;
            if(i>=0&&Enum.TryParse<Keys>(line.Substring(sep+1).Trim(),true,out k)&&k!=Keys.None&&Enum.IsDefined(typeof(Keys),k))
                keys[i]=assist!=null&&k==Keys.C?mapping[i]:k;
        }
    }
    static readonly Keys[][] localKeys={
        new[]{Keys.Up,Keys.Down,Keys.Left,Keys.Right,Keys.Z,Keys.X,Keys.LeftShift},
        new[]{Keys.W,Keys.S,Keys.A,Keys.D,Keys.J,Keys.L,Keys.K},
        new[]{Keys.T,Keys.G,Keys.F,Keys.H,Keys.R,Keys.U,Keys.Y},
        new[]{Keys.NumPad8,Keys.NumPad5,Keys.NumPad4,Keys.NumPad6,Keys.NumPad1,Keys.NumPad3,Keys.NumPad2}
    };
    static int LocalKeys(int index){
        var list=localKeys[index];int v=0;
        for(int i=0;i<7;i++)if(G.keyboardstat.IsKeyDown(list[i]))v|=1<<i;
        return v;
    }
    static string TestReport(){
        string report="life="+app.game.Life+" bomb="+app.game.Bomb+" ";
        for(int i=0;i<count;i++){
            var p=crew[i];report+=p.ship.type+" "+p.ship.Position()+" shots="+(i==0?Shots.SBArray:p.rounds).Count+" ";
        }
        return report;
    }
    static bool foreground;
    public static bool Advance(G m){
        bool previousFocus=foreground;
        foreground=m.IsActive && G.ApplicationIsActivated();
        if(previousFocus&&!foreground)LostFocus();
        if(!foreground){ G.keyboardstat=cache[0]; G.padstat=0; G.CurrentAnalogMove=Vector2.Zero; }
        if(app==null)m.InactiveSleepTime=TimeSpan.Zero;
        if(app==null) {
            app=m;root=Environment.GetEnvironmentVariable("FESTIVAL_PAIR_ROOT")??Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"."));
            InstallAssist();LoadKeys();InitController();THMHJ.KeyboardInput.ResetDefaults();
            G.keyboardstat=G.prekeyboard=cache[0];
            originalTitle=G.WindowTitle+="   |   FESTIVAL PAIR";
            return true; // create the original title scene and start its loading thread
        }
        if(m.entrance!=null && m.entrance.thread!=null && m.entrance.thread.IsAlive) return false;
        PollController();
        if(!started) {
            if(!m.IsActive || probe!=null)G.keyboardstat=cache[0];
            if(probe!=null) {
                demoTicks++;
                if(demoTicks==3){
                    foreach(Type type in new[]{typeof(Pair),typeof(THMHJ.Game),typeof(Character),typeof(Item),typeof(Barrage),typeof(Boss),typeof(Enemy)}) {
                        foreach(var mi in type.GetMethods((System.Reflection.BindingFlags)62)){
                            if(mi.ContainsGenericParameters || mi.IsAbstract || mi.GetMethodBody()==null)continue;
                            try{System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(mi.MethodHandle);}
                            catch(Exception ex){File.AppendAllText(Path.Combine(root,"FestivalPair","probe.txt"),mi.ToString()+ex+Environment.NewLine);}
                        }
                    }
                }
                if(demoTicks==16){m.entrance.PlaySound("select");page=3;count=probe=="spawn"||probe=="four"?4:2;int testCount;if(probe=="spawn"&&Int32.TryParse(Environment.GetEnvironmentVariable("PAIR_TEST_COUNT"),out testCount)&&testCount>=2&&testCount<=4)count=testCount;for(int i=0;i<count;i++)crew[i].pick=i+1;}
                if(demoTicks==42) {if(probe=="room") Connect(3); else Go();}
                if(probe=="room" && demoTicks>44 && (page==3 ||page==0||demoTicks>800)) {
                    File.AppendAllText(Path.Combine(root,"FestivalPair","probe.txt"),"room="+(link!=null&&link.Room>0)+" "+notice+Environment.NewLine);
                    Free();m.Exit();
                }
            }
            if(probe==null && m.entrance!=null){
                if(Tap(Keys.Escape)||Tap(Keys.X))m.entrance.PlaySound("cancel");
                else if(Tap(Keys.Enter)||Tap(Keys.Z)||(page==3&&link==null&&Tap(Keys.J)))m.entrance.PlaySound("ok");
                else if(Tap(Keys.Left)||Tap(Keys.Right)||Tap(Keys.Up)||Tap(Keys.Down)||(page==3&&link==null&&(Tap(Keys.A)||Tap(Keys.D))))m.entrance.PlaySound("select");
            }
            Menu();prev=G.keyboardstat;
            return false;
        }
        if(probe=="spawn") {
            ++demoTicks;
            if(demoTicks==95){
                m.entrance.Finished=true; G.stage="GAME";G.SpecialMode=SpecialMode.SINGLE;
                G.Character=(Cname)pick1;G.Level=Difficulty.HARD;G.Record=true;
            }
            if(Active && !crew[1].ship.Ban && !m.game.Pause)spawnTicks++;
            int end=92;
            if(spawnTicks==end || demoTicks==1200){
                File.AppendAllText(Path.Combine(root,"FestivalPair","probe.txt"),"spawn "+G.stage+" "+spawnTicks+" "+(Active?TestReport()+" focus="+m.IsActive+" active="+G.ApplicationIsActivated()+" paused="+m.game.Pause+" draw="+drawn+" tick="+ticks:"inactive")+Environment.NewLine);
                m.Exit();
            }
        } else if(probe!=null && ++demoTicks==145) {
            File.AppendAllText(Path.Combine(root,"FestivalPair","probe.txt"),"size="+typeof(G).GetField("WindowSizeType",(System.Reflection.BindingFlags)56).GetValue(null)+" display="+m.GraphicsDevice.PresentationParameters.BackBufferWidth+"x"+m.GraphicsDevice.PresentationParameters.BackBufferHeight+" title="+G.stage+" 1P="+pick1+" 2P="+crew[1].pick+Environment.NewLine);
            m.Exit();
        }
        if(m.game==null&&first!=null){
            first=null;foreach(var p in crew){p.ship=null;p.pool=null;p.rounds=null;}
        }
        if(m.entrance!=null && m.entrance.stage=="SINGLE")m.entrance.selection2=pick1;
        if(link==null){
            if(m.entrance!=null && !m.entrance.Finished && m.IsActive && Tap(Keys.F2)) {
                prev=G.keyboardstat;started=false;page=3;Unready();return false;
            }
            if(m.IsActive&&Active&&Tap(Keys.F3))localView=(localView+1)%count;
            prev=G.keyboardstat;
            int main=foreground?Sample():0;
            for(int i=1;i<count;i++){
                int bits=foreground?LocalKeys(i):0;
                crew[i].Input(foreground&&i==View?Drive(bits,0):bits);
            }
            if(foreground&&View==0)main=Drive(main,0);
            G.keyboardstat=cache[main];
            if(probe=="spawn") {
                for(int i=1;i<count;i++)crew[i].input=16|(spawnTicks<10?(i==1?1:i==2?5:8):0);
                G.keyboardstat=cache[spawnTicks<10?20:80];
            }
            return true;
        }
        if(bridge.HasExited || (uint)(Environment.TickCount-link.Alive)>10000)link.Error=-1;
        return Live(m);
    }
}
