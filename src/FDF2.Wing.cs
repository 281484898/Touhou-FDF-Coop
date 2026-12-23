using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using THMHJ;

public static class Wing {
    static readonly Link link = Connect();
    static Link Connect() {
        var id=Environment.GetEnvironmentVariable("SPRING_LINK");
        if(String.IsNullOrEmpty(id)) return null;
        try { return new Link(id,false); } catch(Exception e) { Log(e); return null; }
    }
    static int logged;
    static void Log(Exception ex) {
        if(Interlocked.Increment(ref logged)>4) return;
        try { File.AppendAllText("SpringWing.log",ex.ToString()+Environment.NewLine); } catch {}
    }
    static Character actor;
    static bool active, focus;
    static Vector2 pos;
    static float reload,wait,shield,clock;
    struct Needle { public Vector2 p; public float vx; }
    static readonly List<Needle> shots=new List<Needle>();
    public static void Tick(Character player,EnemyManager enemies,Boss boss) {
        int keys=wingInput;
        if(keys<0 || THMHJ.Main.Replay || player==null) { active=false; shots.Clear(); return; }
        if(!active || actor!=player) {
            active=true; actor=player; pos=new Vector2(268,412);
            wait=reload=clock=0; shield=120; shots.Clear();
        }
        float dt=THMHJ.Time.Stop;
        if(dt<=0 || player.Ban) return;
        clock+=dt;
        if(wait>0) {
            wait-=dt;
            if(wait<=0) { pos=new Vector2(268,412); shield=120; }
            return;
        }
        shield-=dt;
        focus=(keys&32)!=0;
        var v=new Vector2(((keys>>1)&1)-(keys&1),((keys>>3)&1)-((keys>>2)&1));
        if(v.LengthSquared()>1) v.Normalize();
        pos+=v*(focus?1.85f:4.6f)*dt;
        pos=Vector2.Clamp(pos,new Vector2(42,43),new Vector2(406,453));
        reload-=dt;
        if((keys&16)!=0 && reload<=0 && !player.BanBEShoot && !player.Dis) {
            reload=4;
            player.shotInBoss=player.shotInStage=true;
            for(int side=-1;side<=1;side+=2)
                shots.Add(new Needle{p=pos+new Vector2(side*6,-4),vx=focus?0:side*1.45f});
        }
        for(int i=shots.Count-1;i>=0;i--) {
            var s=shots[i];
            bool remove=false;
            for(int j=0;j<2 && !remove;j++) {
                s.p+=new Vector2(s.vx*0.5f,-8)*dt;
                remove=s.p.Y<16 || s.p.X<32 || s.p.X>416 ||
                    (enemies!=null && enemies.Judge(s.p,8*dt,4)>0) ||
                    (boss!=null && boss.Judge(s.p,8*dt,4)>0);
            }
            if(remove) shots.RemoveAt(i); else shots[i]=s;
        }
    }
    // The original engine tests shots in pattern coordinates, offset from the playfield.
    public static bool HitTest(Barrage b,float bx,float by,float x,float y,float px0,float py0,float px,float py,float w,float h,float radius,float angle) {
        if(active && wait<=0 && shield<=0 && !actor.Ban && !THMHJ.Main.Replay &&
           b.Judge(bx,by,x,y,pos.X+93,pos.Y-13,pos.X+93,pos.Y-13,w,h,radius,angle)) {
            wait=150; shots.Clear();
        }
        return b.Judge(bx,by,x,y,px0,py0,px,py,w,h,radius,angle);
    }
    static Texture2D pixel;
    static void Bar(SpriteBatch sb,Vector2 p,int w,int h,Color c,float r) {
        sb.Draw(pixel,p,null,c,r,new Vector2(.5f,.5f),new Vector2(w,h),SpriteEffects.None,0);
    }
    public static void Draw(SpriteBatch sb,Vector2 quake) {
        if(!active || THMHJ.Main.Replay) return;
        if(pixel==null || pixel.IsDisposed || pixel.GraphicsDevice!=sb.GraphicsDevice) {
            pixel=new Texture2D(sb.GraphicsDevice,1,1);
            pixel.SetData(new Color[]{Color.White});
        }
        var p=pos+quake;
        var ice=new Color(37,227,255);
        var blue=new Color(16,52,118);
        if(wait>0) {
            Bar(sb,p,24,5,blue,0);
            Bar(sb,p,Math.Max(1,(int)(22*(1-wait/150))),3,ice,0);
            return;
        }
        foreach(var s in shots) {
            Bar(sb,s.p+quake,6,17,ice*.58f,s.vx/16);
            Bar(sb,s.p+quake,2,13,Color.White*.84f,s.vx/16);
        }
        float blink=shield>0 && (int)clock%10<5?.50f:1;
        for(int d=-1;d<=1;d+=2) {
            var wing=p+new Vector2(d*(focus?7:10),2+(float)Math.Sin(clock*.16f)*1.6f);
            Bar(sb,wing,8,18,blue*blink,d*.72f);
            Bar(sb,wing,5,15,ice*blink,d*.72f);
            Bar(sb,wing,2,11,Color.White*blink,d*.72f);
            Bar(sb,p+new Vector2(4*d,11),3,7,ice*.74f,-d*.32f);
        }
        Bar(sb,p,15,15,blue*blink,.7854f);
        Bar(sb,p,12,12,ice*blink,.7854f);
        Bar(sb,p,8,8,blue,.7854f);
        Bar(sb,p,4,4,Color.White,.7854f);
    }


    static int step=1,wingInput=-1,seedIndex,warmup;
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
        for(int i=0;i<8;i++) if(k.IsKeyDown(mapping[i])) bits|=1<<i;
        if(k.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift)) bits|=64;
        if(k.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Enter)) bits|=16;
        return bits;
    }
    static int Mix(int h,int x) {return unchecked((h^x)*16777619);}
    static int TextHash(int h,string s) {
        if(s!=null) foreach(char c in s) h=Mix(h,c);
        return Mix(h,-1);
    }
    static int Check(THMHJ.Main m) {
        if(step%30!=1) return 0;
        int h=TextHash(link.Seed,THMHJ.Main.stage);
        if(m.entrance!=null) {
            h=TextHash(h,m.entrance.stage);
            h=Mix(h,m.entrance.selection); h=Mix(h,m.entrance.selection2);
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
        h=Mix(h,(int)(pos.X*16)); h=Mix(h,(int)(pos.Y*16));
        h=Mix(h,(int)wait); return Mix(h,shots.Count);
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
    public static bool Advance(THMHJ.Main m) {
        if(link==null) return true;
        if(title==null) {
            title=THMHJ.Main.WindowTitle+(link.Host?"   [1P]":"   [2P]");
            THMHJ.Main.rand=new Random(link.Seed);
            THMHJ.Main.ControllerEnabled=false;
            THMHJ.Main.AnalogMovement=false;
            THMHJ.KeyboardInput.ResetDefaults();
        }
        if(link.Error!=0) return Hold(m,4,link.Error>0?"不同步  F"+link.Error+"  请重新开房":"连接已结束，请关闭游戏");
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
        if(!intro && (!m.IsActive || m.steamOverlayActive!=0 || !THMHJ.Main.ApplicationIsActivated()))
            return Hold(m,3,"请切回游戏窗口");
        if(link.Latest<step) link.Submit(step,intro?0:Sample(),Check(m));
        int required=step-link.Delay;
        int p1,p2;
        if(!link.Pair(Math.Max(1,required),out p1,out p2)) return Hold(m,2,"等待队友  F"+step);
        if(required<=0) p1=p2=0;
        THMHJ.Main.keyboardstat=cache[p1];
        THMHJ.Main.padstat=0;
        THMHJ.Main.CurrentAnalogMove=Vector2.Zero;
        wingInput=((p2>>2)&3)|((p2&3)<<2)|(p2&16)|((p2&64)>>1);
        THMHJ.Main.WindowTitle=title;
        link.State=0; step++;
        return true;
    }

}