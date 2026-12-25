using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using THMHJ;
using G=THMHJ.Main;
using LevelGame=THMHJ.Game;
public static partial class Pair {
    // The engine sees P1 outside of character updates. Both use the native cost/death code.
    static void ResetStock(LevelGame g){
        foreach(var p in crew){p.life=g.Life;p.bomb=g.Bomb;p.power=g.Point;p.down=false;}
    }
    static void Cap(ref int life,ref int bomb){
        if(life>50){bomb+=life-50;life=50;}
        if(bomb>50)bomb=50;
    }
    static void Tick(Character c,CSManager fx,EnemyManager enemies,Boss boss,ref bool down){
        if(down)return;
        var g=app.game;
        int life=g.Life,bomb=g.Bomb;
        bool pause=g.BanPause;
        c.Update(fx,enemies,boss);
        if(g.Life>=0)return;
        // The native last miss writes -5 and schedules a game over. Keep unspent fragments.
        down=true;g.Life=Math.Max(0,life%5);g.Bomb=10+bomb%5;g.BanPause=pause;
        c.dis=false;c.free=false;c.BWudi=false;c.BAuto=false;c.time=0;
        c.body.color.a=0;
        THMHJ.SelfBarrageManager.SBArray.Clear();
    }
    static void Return(Character c,int index){
        // Resume the original protected respawn, just after the cost has been charged.
        c.dis=true;c.free=false;c.time=31;c.body.color.a=1;
        c.SetPosition(new Vector2(StartX(index),510));
    }
    // Native SUpdate has just restored life, bombs and the retry counter once.
    // Do not wait for a second all-down check: pickups can revive P1 first.
    public static void ContinueTeam(LevelGame g){
        if(!started||!Active||app.game!=g||count<2)return;
        ResetStock(g);
        var character=G.Character;
        try{
            for(int i=0;i<count;i++){
                var p=crew[i];var c=p.ship;
                c.Ban=false;
                if(i==0){Return(c,i);continue;}
                g.Actor=c;G.Character=c.type;
                p.SwapGuns();
                try{
                    // The original syncInit will initialise P1's equipment and
                    // write the single shared action record after this callback.
                    c.Init();Return(c,i);
                }finally{p.SwapGuns();}
            }
        }finally{g.Actor=first;G.Character=character;}
    }
    static void Revive(){
        var g=app.game;
        if(crew[0].down&&g.Life>=5){g.Life-=5;crew[0].down=false;Return(first,0);}
        Cap(ref g.Life,ref g.Bomb);
        for(int i=1;i<count;i++){
            var p=crew[i];
            if(p.down&&p.life>=5){p.life-=5;p.down=false;Return(p.ship,i);}
            Cap(ref p.life,ref p.bomb);
        }
    }
    public static bool Missing(Character c){
        if(Active)for(int i=0;i<count;i++)if(crew[i].ship==c)return crew[i].down;
        return false;
    }
    public static void DrawPlayer(Character c,SpriteBatch sb,bool pause,Vector2 quake){
        if(Active && c==first && crew[0].down) SecondDraw(sb,quake);
        else{
            faded=Active&&View!=0;
            try{c.Draw(sb,pause,quake);}finally{faded=false;}
        }
    }
    static bool Auto(Character c){
        return c.BAuto || c.BEAuto || c.SAuto || c.FPAuto || c.Position().Y<=G.gn.Itemline[(int)c.type-1];
    }
    static int Target(Vector2 item,out bool all){
        all=false;int best=-1,rank=-1;float distance=float.MaxValue;
        for(int i=0;i<count;i++){
            var p=crew[i];if(p.down||p.ship.Dis)continue;
            float d=Vector2.DistanceSquared(item,p.ship.Position());
            bool auto=Auto(p.ship);all|=auto;
            bool focus=i>0?(p.input&64)!=0:G.keyboardstat.IsKeyDown(Keys.LeftShift)||G.keyboardstat.IsKeyDown(Keys.RightShift);
            int score=d<=900?3:auto?2:d<=3600&&focus?1:0;
            if(score>rank||score==rank&&d<distance){best=i;rank=score;distance=d;}
        }
        return best;
    }
    public static void Collect(Item item,ItemManager owner,ItemTipManager tips,Vector2 cached,bool ban,bool auto){
        if(!Active){item.Update(owner,tips,cached,ban,auto);return;}
        bool all;int id=Target(item.pos,out all);
        if(id<0){item.Update(owner,tips,Vector2.Zero,true,false);return;}
        var key=G.keyboardstat;var type=G.Character;
        var c=crew[id].ship;
        if(id>0)G.keyboardstat=cache[crew[id].input];
        G.Character=c.type;
        try{item.Update(owner,tips,c.Position(),false,all);}
        finally{G.Character=type;G.keyboardstat=key;}
    }
    public static int DropPower(LevelGame g){
        int min=g.Point;
        if(first!=null&&!G.Replay&&app.game==g)
            for(int i=1;i<count;i++)min=Math.Min(min,crew[i].power);
        return min;
    }
    public static void Reward(Item item){
        if(!Active)return;
        // Item.Update already awarded the native player and the shared score once.
        bool full=false;
        for(int i=1;i<count;i++){
            var p=crew[i];int before=p.power;
            switch(item.type){
                case ItemType.BigRed:p.power+=100;break;
                case ItemType.Red:p.power+=5;break;
                case ItemType.Full:p.power=400;break;
                case ItemType.BigUp:p.life+=5;break;
                case ItemType.Up:p.life++;break;
                case ItemType.BigBomb:p.bomb+=5;break;
                case ItemType.Bomb:p.bomb++;break;
                default:return;
            }
            if(p.power>=400){p.power=400;full|=before<400;}
        }
        if(full)app.game.FullPowerClear();
        Revive();
    }
}