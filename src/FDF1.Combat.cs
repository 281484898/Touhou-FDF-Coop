using Microsoft.Xna.Framework;
using THMHJ;
using G=THMHJ.Main;
public static partial class Pair {
    // Multiple e2 effects may coexist in the same stage. The equipment that
    // started one is the only equipment allowed to move or release it.
    public static CrazyStorm OwnCharge(CrazyStorm fx,Equipment owner){
        owner.PairCharge=fx;
        return fx;
    }
    public static CrazyStorm FindCharge(THMHJ.Game game,string key,Equipment owner){
        if(!started||G.Replay)return game.FindEffect(key);
        var fx=owner.PairCharge;
        if(fx!=null&&!game.csm.esc.Contains(fx))owner.PairCharge=null;
        return owner.PairCharge;
    }
    public static Cname RecordCharacter(){return started&&!G.Replay&&first!=null?first.type:G.Character;}
    static bool PartyCard(Character c){
        // Actor is temporarily swapped while a guest shot damages a boss.
        return started&&!G.Replay&&first!=null&&c==first&&app!=null&&app.game!=null;
    }
    public static bool AnyBomb(Character c){
        if(c.bombed)return true;
        if(PartyCard(c))for(int i=1;i<count;i++)if(crew[i].ship.bombed)return true;
        return false;
    }
    public static void ResetBomb(Character c,bool value){
        c.bombed=value;
        if(!value&&PartyCard(c))for(int i=1;i<count;i++)crew[i].ship.bombed=false;
    }
    public static bool AnyMiss(Character c){
        if(c.dead)return true;
        if(PartyCard(c))for(int i=1;i<count;i++)if(crew[i].ship.dead)return true;
        return false;
    }
    public static void ResetMiss(Character c,bool value){
        c.dead=value;
        if(!value&&PartyCard(c))for(int i=1;i<count;i++)crew[i].ship.dead=false;
    }
    public static bool PrimaryGraze(Barrage b,float x,float y,float px,float py){
        return (!Active||(!crew[0].down&&!first.Dis&&!first.free))&&b.Graze(x,y,px,py);
    }
    static void Credit(Barrage b, Character c){
        var g=app.game;
        g.PlaySound("graze",true,b.x-93f);
        if(++g.Graze%10==0)g.MaxBlue+=100;
        c.Grazed();
    }
    static void GuestContacts(Barrage b,float bx,float by,float x,float y,float w,float h,float r,float a,bool laser,bool effect){
        bool ray=laser&&b.IsRay;
        for(int i=1;i<count;i++){
            var slot=crew[i];var c=slot.ship;
            if(slot.down||c.Dis||c.Ban||c.free)continue;
            Vector2 p=c.Position()+new Vector2(93,-13);
            if(slot.Vulnerable&&(!laser||b.wscale>=.5f)&&b.Judge(bx,by,x,y,p.X,p.Y,p.X,p.Y,w,h,r,a)){
                c.Dis=true;continue;
            }
            // Regular shots count once per pilot. Moving lasers use one bit per
            // segment per pilot. Rays award at most one graze per five ticks.
            int bit=1<<i;
            if(!laser){
                if((b.PairGrazes&bit)==0&&b.Graze(bx,by,p.X,p.Y)){
                    b.PairGrazes|=bit;Credit(b,c);
                }
            }else if(!effect&&b.grazeb!=null&&(!ray||b.time%5==0)){
                for(int j=0;j<b.grazeb.Count;j++){
                    var box=b.grazeb[j];
                    if((box.PairGrazes&bit)!=0||!b.Graze(box.pos.X,box.pos.Y,p.X,p.Y))continue;
                    if(!ray)box.PairGrazes|=bit;
                    Credit(b,c);
                    if(ray)break;
                }
            }
        }
    }
    static bool LeadCanHit(){
        return crew[0].Vulnerable;
    }
    public static bool Laser(Barrage b,float bx,float by,float x,float y,float sx,float sy,float px,float py,float w,float h,float r,float a,CrazyStorm storm){
        if(Active){
            GuestContacts(b,bx,by,x,y,w,h,r,a,true,storm.effect);
            if(!LeadCanHit())return false;
        }
        return b.Judge(bx,by,x,y,sx,sy,px,py,w,h,r,a);
    }
    public static bool Bullet(Barrage b,float bx,float by,float x,float y,float sx,float sy,float px,float py,float w,float h,float r,float a){
        if(Active){
            GuestContacts(b,bx,by,x,y,w,h,r,a,false,false);
            if(!LeadCanHit())return false;
        }
        return b.Judge(bx,by,x,y,sx,sy,px,py,w,h,r,a);
    }
}