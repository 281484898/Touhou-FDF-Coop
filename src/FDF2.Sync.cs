using System;using System.Collections.Generic;using System.Threading;using Microsoft.Xna.Framework; public static partial class Pair {    static int step=1,seedIndex,warmup;
    static int blockedAt;
    static string title;
    static readonly Microsoft.Xna.Framework.Input.Keys[] mapping={
        Microsoft.Xna.Framework.Input.Keys.Up, Microsoft.Xna.Framework.Input.Keys.Down,
        Microsoft.Xna.Framework.Input.Keys.Left, Microsoft.Xna.Framework.Input.Keys.Right,
        Microsoft.Xna.Framework.Input.Keys.Z, Microsoft.Xna.Framework.Input.Keys.X,
        Microsoft.Xna.Framework.Input.Keys.LeftShift, Microsoft.Xna.Framework.Input.Keys.Escape
    };
    static readonly Microsoft.Xna.Framework.Input.KeyboardState[] cache=MakeKeys();
    static Microsoft.Xna.Framework.Input.KeyboardState[] MakeKeys() {
        var entries=new Microsoft.Xna.Framework.Input.KeyboardState[256];
        for(int n=0;n<256;n++) {
            var a=new List<Microsoft.Xna.Framework.Input.Keys>();
            for(int i=0;i<8;i++) if((n&(1<<i))!=0) a.Add(mapping[i]);
            entries[n]=new Microsoft.Xna.Framework.Input.KeyboardState(a.ToArray());
        }
        return entries;
    }
    static int Sample() {
        var k=THMHJ.Main.keyboardstat;
        int bits=0;
        for(int i=0;i<8;i++) if(k.IsKeyDown(keys[i])) bits|=1<<i;
        if(keys[6]==mapping[6] && k.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift)) bits|=64;
        if(k.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Enter)) bits|=16;
        return padActions==0?bits:Resolve(bits|padActions);
    }
    static int UnlockMask(THMHJ.Entrance e){
        int mask=(e.pdata.IsExtraOpened()||e.practicedata.IsExtraOpened()?1:0)|(e.pdata.IsPhantasmOpened()||e.practicedata.IsPhantasmOpened()?2:0);
        for(int i=0;i<4;i++){
            if(e.pdata.IsExtraOpened(i)||e.practicedata.IsExtraOpened(i))mask|=4<<(2*i);
            if(e.pdata.IsPhantasmOpened(i)||e.practicedata.IsPhantasmOpened(i))mask|=8<<(2*i);
        }
        return mask;
    }
    static bool Unlocked(int bit){return (link.Mask&(1<<bit))!=0;}
    public static bool PlayDataEx0(THMHJ.PlayData data){return link==null?data.IsExtraOpened():Unlocked(0);}
    public static bool PlayDataEx1(THMHJ.PlayData data,int id){return link==null?data.IsExtraOpened(id):Unlocked(2+id*2+0);}
    public static bool PlayDataPh0(THMHJ.PlayData data){return link==null?data.IsPhantasmOpened():Unlocked(1);}
    public static bool PlayDataPh1(THMHJ.PlayData data,int id){return link==null?data.IsPhantasmOpened(id):Unlocked(2+id*2+1);}
    public static bool PracticeDataEx0(THMHJ.PracticeData data){return link==null?data.IsExtraOpened():Unlocked(0);}
    public static bool PracticeDataEx1(THMHJ.PracticeData data,int id){return link==null?data.IsExtraOpened(id):Unlocked(2+id*2+0);}
    public static bool PracticeDataPh0(THMHJ.PracticeData data){return link==null?data.IsPhantasmOpened():Unlocked(1);}
    public static bool PracticeDataPh1(THMHJ.PracticeData data,int id){return link==null?data.IsPhantasmOpened(id):Unlocked(2+id*2+1);}
    static byte[] roomSpells;
    static int PracticeSlot(int stage,int difficulty){
        if(stage>=0&&stage<6&&difficulty>=0&&difficulty<4)return stage*4+difficulty;
        if(stage==6&&difficulty==4)return 24;
        if(stage==7&&difficulty==5)return 25;
        return -1;
    }
    // Read only the native list/permission fields. Menu constructors also load graphics
    // and saved stats which should never be required for computing room permissions.
    static byte[] PracticeSnapshot(THMHJ.PlayData records){
        var result=new byte[Link.SpellBytes];
        var menu=(THMHJ.SPELLPRACTICE)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(THMHJ.SPELLPRACTICE));
        menu.pdata=records;
        for(int stage=0;stage<8;stage++)for(int diff=0;diff<6;diff++){
            int slot=PracticeSlot(stage,diff);
            if(slot<0)continue;
            menu.difficultyselect=diff;menu.stageselect=stage;
            var rows=menu.scname=menu.LoadSpellCardList(diff,stage);
            if(rows.Length>64)throw new InvalidOperationException("符卡练习列表与当前版本不兼容");
            for(int i=0;i<rows.Length;i++){
                int sep=rows[i].IndexOf(' ');
                bool open=menu.IsSpellOpened(i,rows[i].Substring(0,sep),rows[i].Substring(sep+1));
                if(open)result[slot*8+(i>>3)]|=(byte)(1<<(i&7));
            }
        }
        return result;
    }
    public static bool PracticeAllowed(THMHJ.SPELLPRACTICE menu,int selection,string id,string name){
        if(!started||link==null)return menu.IsSpellOpened(selection,id,name);
        int slot=PracticeSlot(menu.stageselect,menu.difficultyselect);
        return slot>=0&&(uint)selection<64&&(roomSpells[slot*8+(selection>>3)]&(1<<(selection&7)))!=0;
    }
    static int Mix(int h,int x) {return unchecked((h^x)*16777619);}
    static int TextHash(int h,string s) {
        if(s!=null) foreach(char c in s) h=Mix(h,c);
        return Mix(h,-1);
    }
    static int Check(THMHJ.Main m) {
        if(step%30!=1) return 0;
        int h=TextHash(link.Seed,THMHJ.Main.stage);
        if(step==1)foreach(byte bits in roomSpells)h=Mix(h,bits);
        if(m.entrance!=null) {
            h=TextHash(h,m.entrance.stage);
            h=Mix(h,m.entrance.selection); h=Mix(h,m.entrance.selection2);
            var p=m.entrance.SPELLPRACTICE;
            if(m.entrance.stage=="SPELL PRACTICE"&&p!=null){
                h=Mix(h,p.stageselect);h=Mix(h,p.difficultyselect);h=Mix(h,p.cardselect);
                h=Mix(h,p.cardselectrange);h=Mix(h,p.characterselect);h=TextHash(h,p.scselection);
                h=Mix(h,(p.step?1:0)|(p.step2?2:0));
            }
        }
        var g=m.game;
        if(g==null) return h;
        h=Mix(h,(int)THMHJ.Main.Level); h=Mix(h,(int)THMHJ.Main.Character);
        h=Mix(h,(int)THMHJ.Main.GameMode); h=TextHash(h,g.Stage);
        h=Mix(h,g.StmStage); h=Mix(h,g.Rtime);
        h=Mix(h,THMHJ.Main.RandSeed); h=Mix(h,THMHJ.Main.randtime);
        h=Mix(h,g.Life); h=Mix(h,g.Bomb); h=Mix(h,g.Point);
        h=Mix(h,(int)g.Score); h=Mix(h,g.Pause?1:0);
        if(g.Actor!=null && g.Actor.body!=null) {
            var a=g.Actor.Position();
            h=Mix(h,(int)(a.X*16)); h=Mix(h,(int)(a.Y*16));
        }
        h=Mix(h,g.Graze);h=Mix(h,hpUnits);h=Mix(h,count);if(!Active)return h;
        for(int i=0;i<count;i++){
            var p=crew[i];var pos=p.ship.Position();
            h=Mix(h,p.pick);h=Mix(h,(int)(pos.X*16));h=Mix(h,(int)(pos.Y*16));
            if(i!=0){h=Mix(h,p.life);h=Mix(h,p.bomb);h=Mix(h,p.power);}
            h=Mix(h,(p.ship.bombedInBoss?1:0)|(p.ship.deadInBoss?2:0)|(p.ship.breakedInBoss?4:0));
            h=Mix(h,(p.down?1:0)|(p.ship.Dis?2:0)|(p.ship.BWudi?4:0));
        }
        return h;
    }
    public static int GameSeed() {
        if(link==null) return Guid.NewGuid().GetHashCode();
        return unchecked(link.Seed+Interlocked.Increment(ref seedIndex)*15485863);
    }
    static bool Hold(THMHJ.Main m,int state,string reason) {
        if(link.State!=state) {
            blockedAt=Environment.TickCount;
            if(state==2 && step>1) link.Stalls++;
            link.State=state;
        }
        if(state!=2 || (uint)(Environment.TickCount-blockedAt)>250)
            THMHJ.Main.WindowTitle=title+"   |   "+reason;
        m.SuppressDraw();
        Thread.Sleep(3);
        return false;
    }
    static bool Live(THMHJ.Main m) {
        if(link==null) return true;
        if((link.Error!=0||link.State==2)&&THMHJ.Main.keyboardstat.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.F10)){m.Exit();return false;}
        if(link.Error!=0) return Hold(m,4,link.Error>0?"不同步  F"+link.Error+"  F10 退出重开":"连接已结束，F10 退出");
        if((m.entrance!=null && m.entrance.thread!=null && m.entrance.thread.IsAlive) ||
           (m.game!=null && m.game.thread!=null && m.game.thread.IsAlive))
            return Hold(m,1,"载入中");
        // Allow the logo to render while the other machine is launching.
        // The non-interactive title sequence uses neutral inputs on both PCs.
        if(warmup<65) {
            warmup++;
            THMHJ.Main.keyboardstat=cache[0]; THMHJ.Main.padstat=0;
            THMHJ.Main.WindowTitle=title+"   |   正在启动"; link.State=5;
            return true;
        }
        bool intro=step<=40;
        if(link.Latest<step) link.Submit(step,(intro||!foreground)?0:Drive(Sample(),link.Delay),Check(m));
        int required=step-link.Delay;
        int bits;
        if(!link.Read(Math.Max(1,required),out bits)) return Hold(m,2,"等待队友  F"+step+"   F10 退出");
        if(required<=0)bits=0;
        int p1=bits&255;
        THMHJ.Main.keyboardstat=cache[p1];
        THMHJ.Main.padstat=0;
        THMHJ.Main.CurrentAnalogMove=Vector2.Zero;
        for(int i=1;i<count;i++)crew[i].Input(bits>>(8*i));
        var menu=m.entrance;
        if(menu!=null && menu.stage=="SINGLE" && (menu.selection==5||menu.selection==6)){
            bool ph=menu.selection==6;
            THMHJ.Main.WindowTitle=title+"   |   "+(ph?"PH":"EX")+
                (Unlocked(2*pick1+(ph?1:0))?"   1P 已解锁":"   房主的 1P 机体尚未解锁");
        }else THMHJ.Main.WindowTitle=title;
        link.State=0; step++;
        return true;
    }

}
