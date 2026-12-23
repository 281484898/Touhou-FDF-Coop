using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
public static partial class Night {
 struct Danger{public Vector2 p,v,span,extend;public float r,extendTime,turn,widen;public int wait,hold,ttl;public bool soft,beam;}
 static List<Danger> hazards=new List<Danger>(2048),nearby=new List<Danger>(256);
 static readonly int[] dirs={0,1,2,4,8,5,9,6,10};
 static readonly int[] pending=new int[16];
 static int last;
 static Dictionary<Vector2,int> marks=new Dictionary<Vector2,int>();
 static bool burstLock;
 static Vector2 lockPoint;
 static int linger;
 static void Mark(Vector2 p){
    int n;marks.TryGetValue(p,out n);marks[p]=n+1;
 }
 static void TrackBurst(Vector2 start){
    float best=75*75;bool found=false;var nextPoint=lockPoint;
    foreach(var pair in marks){
       if(pair.Value<3)continue;
       float d=Vector2.DistanceSquared(pair.Key,start);
       if(burstLock&&Vector2.DistanceSquared(pair.Key,lockPoint)<24*24)d=0;
       if(d>=best)continue;
       best=d;nextPoint=pair.Key;found=true;
    }
    if(found){lockPoint=nextPoint;burstLock=true;linger=10;}
    else if(linger>0)linger--;else burstLock=false;
    if(burstLock)nearby.Add(new Danger{p=lockPoint,r=128,soft=true,wait=4});
 }
 static bool[] pendingSlow=new bool[16];

 static bool Auto(_yz a){
    bool active=assist&&!_tcA._SCA&&!a._hBA&&!a._XY&&game.IsActive&&_yCA._tD(DodgeBinding.Hold);
    driving=active;if(!active){tracking=null;old.Clear();last=0;burstLock=false;linger=0;}
    return active;
 }
 static float Bound(float x,float min,float max){return x<min?min:x>max?max:x;}
 static Vector2 Axis(int key){
    var v=new Vector2(((key&8)!=0?1:0)-((key&4)!=0?1:0),((key&2)!=0?1:0)-((key&1)!=0?1:0));
    if(v.X!=0&&v.Y!=0)v*=.70710678f;return v;
 }
 struct BeamSample{public long id;public int age;public float angle,width,alpha,x,y;}
 static Dictionary<_R9,BeamSample> past=new Dictionary<_R9,BeamSample>(),current=new Dictionary<_R9,BeamSample>();
 static Dictionary<_f9,Vector2> lastFam=new Dictionary<_f9,Vector2>(),thisFam=new Dictionary<_f9,Vector2>();
 static void SenseFamiliar(_f9 e){
    if(e._ov+Horizon+8<=Math.Max(60,e._Wd))return;
    var p=new Vector2(e._uFA,e._oQ)+e._iw;
    Vector2 prev;var v=lastFam.TryGetValue(e,out prev)?p-prev:Vector2.Zero;
    thisFam[e]=p;
    if(v.LengthSquared()>48*48)v=Vector2.Zero;
    int wait=Math.Max(0,Math.Max(61,e._Wd+1)-e._ov);
    if(e._ybA<e._Ud)wait=Math.Max(wait,1);
    float r=Math.Max(Math.Abs(e._0Z.X),Math.Abs(e._0Z.Y))/7;
    if(r>0)hazards.Add(new Danger{p=p,v=v,r=r+3,wait=wait});
 }
 static void NextSensors(){
    var fs=lastFam;lastFam=thisFam;thisFam=fs;thisFam.Clear();
    marks.Clear();hazards.Clear();var temp=past;past=current;current=temp;current.Clear();
 }
 static void ResetSensors(){
    lastFam.Clear();thisFam.Clear();tracking=null;lanes.Clear();marks.Clear();burstLock=false;linger=0;hazards.Clear();past.Clear();current.Clear();old.Clear();fresh.Clear();
    Array.Clear(pending,0,pending.Length);Array.Clear(pendingSlow,0,pendingSlow.Length);last=0;
 }
 static Vector2 Velocity(_R9 b,float x,float y){
    var v=new Vector2(b.x-x,b.y-y);
    return v.LengthSquared()<=48*48?v:Vector2.Zero;
 }
 static void Stripe(Vector2 p,Vector2 v,float degrees,float length,float radius,bool soft,int ttl){
    float angle=MathHelper.ToRadians(degrees);
    var half=new Vector2((float)Math.Cos(angle),(float)Math.Sin(angle))*length;
    hazards.Add(new Danger{p=p-half,span=half*2,v=v,r=radius,soft=soft,wait=soft?5:0,ttl=ttl});
 }
 static bool Telegraph(_R9 b,float x,float y){
    float h=Math.Abs(b.hscale);
    var p=new Vector2(b.x,b.y)+_20._VCA;
    if(b.type==143&&h>=18&&b.alpha>0){
       if(b.life==128){
          Stripe(p,Vector2.Zero,b.head,1100,11.8f,b.time<113,0);
       }else if(b.time==1||b.life>1)Stripe(p,Vector2.Zero,b.head,1100,h>100?19:10,true,0);
       return true;
    }
    if(b.type==95&&h>180&&b.alpha<100&&b.life==128)return true;
    if(b.type==73&&h>100&&b.alpha<=99){
       if(b.time>=35&&b.wscale>.3f)Stripe(p,Vector2.Zero,b.head,780,9,true,0);
       return true;
    }
    if(b.type==151&&b.life>70&&b.alpha>0&&b.time>28&&b.time<82){
       Stripe(p,Vector2.Zero,b.head,180,10,true,0);return true;
    }
    if(b.type==157&&b.life==210&&b.time>=180&&b.time<=211&&b.alpha>=90){
       float dx=Math.Abs(b.x-x),dy=Math.Abs(b.y-y);
       if(dx+dy>.001f&&dx+dy<.04f)
          Stripe(p,Vector2.Zero,dx>dy?90:0,800,24,b.time<197,8);
    }
    if(b.type==9&&b.life==180&&b.alpha<=2&&b.time<=55){
       Stripe(p,Vector2.Zero,b.head,540,24,true,0);return true;
    }
    if((b.type==94&&b.life==260&&h>=30&&b.alpha<=2)||
       (b.type==93&&b.life==260&&b.alpha>0&&b.time>85)){
       hazards.Add(new Danger{p=p,r=110,soft=true,wait=10});
       if(b.alpha<=2)return true;
    }
    if(b.type==166&&b.alpha>99&&b.life==30&&b.time==1){
       Stripe(p,Vector2.Zero,b.head,570,23,false,5);
    }
    return false;
 }
 public static void SenseShot(_R9 b,_20 owner,_xeA def,float x,float y){
    if(!assist||b.IsLase||b.Dis||b.type<0||def==null||owner._yD||b.NeedDelete!=0||
       owner._tr!=null&&owner._tr.Count!=0)return;
    if(Telegraph(b,x,y)||b.time>b.life+b.add)return;
    bool mist=b.Mist&&b.time<=15;
    if(!mist&&b.alpha<=0&&b.time>3)return;
    float sx=Math.Abs(b.wscale),sy=Math.Abs(b.hscale);
    bool warning=mist||b.alpha<=99||sx*sy<.001f;
    if(!mist&&b.alpha<2&&b.time>8)return;
    int wait=mist?16-b.time:warning?4:0;
    if(mist){sx=Math.Max(.65f,sx);sy=Math.Max(.65f,sy);}
    Vector2 speed=mist?new Vector2(b.speedx,b.speedy):Velocity(b,x,y);
    if(speed.LengthSquared()>2304)speed=Vector2.Zero;
    Danger h=new Danger{p=new Vector2(b.x,b.y)+_20._VCA,v=speed,
       wait=wait,hold=mist?wait-1:0,soft=warning&&!mist,ttl=b.life+b.add-b.time};
    if(b.type==65&&b.life==200&&b.time>=75&&b.time<95&&b.alpha>0){
       h.wait=Math.Max(0,94-b.time);h.soft=false;
    }
    if(b.type==157&&b.life==120&&b.time>=80&&b.alpha>16){
       h.wait=b.alpha>99?0:4;h.soft=false;h.ttl=60;
       sx=sy=Math.Max(sx+.45f,4.1f);
    }
    if(h.soft&&b.life==1&&speed.LengthSquared()<.1f)Mark(h.p);
    if(def._MdA>0){
       float major=(def._MdA+1)*Math.Max(sx,sy),minor=(def._MdA+1)*Math.Min(sx,sy);
       if(major>minor*1.6f&&major>9){
          if(!warning){
             if(b.type==98&&b.life==13)major=Math.Max(major,600);
             if(b.type==9&&b.life==18)major=Math.Max(major,780);
             if(b.type==9&&b.life==48)minor+=1.4f;
             if(b.type==17&&b.life==26)major=Math.Max(major,176);
             if(b.type==95&&(b.life==60||b.life==90))major=Math.Max(major,1100);
          }
          Stripe(h.p,h.v,b.head+(sx>sy?90:0),major-minor*.5f,minor+1.65f,h.soft,h.ttl);
       }else{
          h.r=Bound(major,1.4f,105)+1.2f;
          hazards.Add(h);
       }
    }
    var box=def._Ts;
    if(box.Width<=0||box.Height<=0)return;
    float t=MathHelper.ToRadians(b.head+90);var u=new Vector2((float)Math.Cos(t),(float)Math.Sin(t));
    var v=new Vector2(-u.Y,u.X);
    float w=box.Width*sx*.5f,z=box.Height*sy*.5f;
    if(w<.1f||z<.1f)return;
    var half=w>z?u*(w-z):v*(z-w);
    h.p+=u*((box.Center.X-def._yV.X)*b.wscale)+v*((box.Center.Y-def._yV.Y)*b.hscale)-half;
    h.span=half*2;h.r=Math.Min(w,z)+2;hazards.Add(h);
 }
 public static void SenseBeam(_R9 b,_20 owner,float x,float y){
    if(!assist||!b.IsLase||b.Dis||owner._yD||b.type<0||b.NeedDelete!=0||b.time>b.life)return;
    float width=Math.Abs(b.wscale);
    BeamSample prev;bool known=past.TryGetValue(b,out prev)&&prev.id==b.id&&prev.age+1==b.time;
    current[b]=new BeamSample{id=b.id,age=b.time,x=b.x,y=b.y,angle=b.speedd,width=width,alpha=b.alpha};
    float growth=known?Bound(width-prev.width,0,4):0;
    float rotation=known?MathHelper.WrapAngle(MathHelper.ToRadians(b.speedd-prev.angle)):0;
    if(Math.Abs(rotation)>.25f)rotation=0;
    bool warning=width<.5f||b.alpha<=99;
    if(warning&&known&&b.alpha<=0&&prev.alpha<=0&&b.time>10&&growth==0&&width==0)return;
    float ramp=known?b.alpha-prev.alpha:0;
    int eta=warning?(int)Bound(ramp>0?(100-b.alpha)/ramp:4,1,14):0;
    float radius=Bound(1.5f*width+1.8f,2,120);
    if(warning)radius=Math.Max(radius,14);
    int shape=(int)b.laseShape;
    var h=new Danger{p=new Vector2(b.x,b.y)+_20._VCA,v=known?Velocity(b,prev.x,prev.y):Vector2.Zero,r=radius,beam=true,
       wait=eta,soft=warning,ttl=b.life-b.time,widen=1.5f*growth};
    if(shape==2&&b.laseCurve!=null&&b.laseCurve._Kb!=null&&b.laseCurve._Kb.Length>1){
       var c=b.laseCurve;float left=Math.Min(c._1W,b.longs);
       int n=c._Kb.Length,i=(c._6EA+n-1)%n;
       if(left>0){
          var head=h;
          for(int j=1;j<n&&left>0;j++){
             var p=c._Kb[i];i=(i+n-1)%n;var span=c._Kb[i]-p;float l=span.Length();
             if(l<.01f)continue;
             h.p=p+_20._VCA;h.v=Vector2.Zero;h.span=span*Math.Min(1,left/l);left-=l;hazards.Add(h);
          }
          head.span=head.v*2;hazards.Add(head);return;
       }
    }
    float rad=MathHelper.ToRadians(b.speedd);
    var dir=new Vector2((float)Math.Cos(rad),(float)Math.Sin(rad));
    float length=shape==1?792:Math.Max(0,b.rlongs);
    h.span=dir*length;h.turn=rotation;
    if(shape==0&&!b.Alreadylong&&b.longs>length){
       h.extend=dir*Math.Max(0,b.speed);h.extendTime=(b.longs-length)/Math.Max(.01f,b.speed);
       h.v=Vector2.Zero;
    }
    if(length<1&&warning&&b.longs>0&&h.extend==Vector2.Zero)h.span=dir*b.longs;
    hazards.Add(h);
 }
 static float Distance(Vector2 delta,Vector2 line){
    float n=line.LengthSquared();if(n>.01f)delta-=line*Bound(Vector2.Dot(delta,line)/n,0,1);
    return delta.LengthSquared();
 }
 static Vector2 Advance(Vector2 v,Vector2 d,_yz a){
    return new Vector2(Bound(v.X+d.X,a._J1.X,a._J1.Y),Bound(v.Y+d.Y,a._yhA.X,a._yhA.Y));
 }
 static Dictionary<object,Vector2> old=new Dictionary<object,Vector2>(),fresh=new Dictionary<object,Vector2>();
 static void Body(object obj,Vector2 p,float radius){
    Vector2 before;var v=old.TryGetValue(obj,out before)?p-before:Vector2.Zero;
    fresh[obj]=p;if(v.LengthSquared()>40*40)v=Vector2.Zero;
    nearby.Add(new Danger{p=p,v=v,r=radius+5});
 }
 const int Horizon=20;
 struct Sample{public Vector2 p,v,line;public float radius,weight;public bool solid;}
 static List<Sample>[] slices=MakeSlices();
 static List<Sample>[] MakeSlices(){
    var result=new List<Sample>[Horizon+1];
    for(int i=1;i<=Horizon;i++)result[i]=new List<Sample>(192);
    return result;
 }
 static void Forecast(Vector2 start,float speed,int delay){
    for(int t=1;t<=Horizon;t++)slices[t].Clear();
    for(int i=0;i<nearby.Count;i++){
       Danger h=nearby[i];
       for(int t=1;t<=Horizon;t++){
          int at=t+delay;
          if(h.ttl>0&&at>h.ttl+1)break;
          var p=h.p+h.v*Math.Max(0,at-h.hold);
          var line=h.span;
          float r=h.r;
          if(h.beam){
             line+=h.extend*Math.Min(at,h.extendTime);
             if(h.turn!=0){
                float ang=h.turn*Math.Min(at,12),c=(float)Math.Cos(ang),s=(float)Math.Sin(ang);
                line=new Vector2(c*line.X-s*line.Y,s*line.X+c*line.Y);
             }
             r+=Math.Min(28,h.widen*Math.Min(8,at));
          }
          float reach=r+16+speed*t+Math.Abs(h.v.X)+Math.Abs(h.v.Y);
          if(Distance(start-p,line)>reach*reach)continue;
          bool solid=!h.soft&&at>=h.wait;
          float weight=solid?1:h.soft?(h.beam?.84f:h.span.LengthSquared()>400?.88f:.19f):.4f+.5f*at/h.wait;
          slices[t].Add(new Sample{p=p,v=at<=h.hold?Vector2.Zero:h.v,line=line,radius=r,weight=weight,solid=solid});
       }
    }
 }
 static float Speed(_yz a,bool slow){
    return Bound(_6cA._Kj,0,2)*Bound(slow?.5f*a._AM._seA*a._pY.X:1+.5f*a._AM._C9*a._pY.Y,.5f,16);
 }
 static float PathCost(Vector2 start,_yz a,int key,int stop,float speed,float goal,float best){
    var step=Axis(key)*speed;var pos=start;
    float cost=(key==last?0:1.3f)+(key==0?0:2.1f);
    for(int t=1;t<=Horizon;t++){
       var before=pos;
       if(t<=stop)pos=Advance(pos,step,a);
       float max=0,sum=0;
       var slice=slices[t];
       for(int i=0;i<slice.Count;i++){
          var h=slice[i];var d=pos-h.p;
          float rr=h.radius+15;
          float dd=h.line.LengthSquared()>.001f?Distance(d,h.line):Math.Min(Distance(d,pos-before-h.v),Distance(d,h.v));
          if(dd>=rr*rr)continue;
          float gap=(float)Math.Sqrt(dd)-h.radius;
          float risk=gap<0?(h.solid?4000-140*gap:55-6*gap):115/((gap+1)*(gap+1));
          if(!h.solid&&gap>=0)risk=115/((gap+1.5f)*(gap+1.5f));
          if(h.solid&&gap<0){
             if(t==1)risk+=2000000;
             else if(t<=4)risk+=80000f/(t-1);
          }
          risk*=h.weight;
          sum+=risk;if(risk>max)max=risk;
       }
       cost+=(max+sum*.2f)*(Horizon+1-t)/Horizon;
       if(cost>=best)return cost;
    }
    float edge=Math.Min(Math.Min(pos.X-a._J1.X,a._J1.Y-pos.X),a._yhA.Y-pos.Y);
    return cost+(tracking==null?.38f:.72f)*Math.Abs(pos.X-goal)+.58f*Math.Abs(pos.Y-561)+1.25f*Math.Max(0,40-edge);
 }
 struct AimLane{public _po enemy;public float x,score,half;}
 static readonly List<AimLane> lanes=new List<AimLane>(48);
 static _po tracking;
 static float SelectAim(_nK s,Vector2 start,float speed,int delay){
    lanes.Clear();
    float bossX=336,bestBoss=float.MaxValue;
    bool damageable=false;
    if(s._0r!=null&&s._0r._8k!=null&&s._0r._8k._tN!=null){
       var group=s._0r._8k;
       if(group._OX!=null&&group._OX.Count>0){
          var phase=group._OX[0];
          damageable=!phase._NcA&&!phase._aZ&&phase._MB>0&&
             phase._mc>60+phase._QP+phase._A3+phase._ML;
       }
       foreach(var b in group._tN){
          var p=b._zG;
          if(p.X<0||p.X>680||p.Y<0||p.Y>750)continue;
          Body(b,p,Bound(b._xT.Length()*.5f,20,125));
          float d=Math.Abs(p.X-start.X);
          if(p.Y<start.Y-40&&d<bestBoss){bossX=p.X;bestBoss=d;}
       }
    }
    if(s._kbA!=null&&s._kbA._XV!=null)
    foreach(var e in s._kbA._XV){
       if(e._QG||e._5U<=0)continue;
       var p=e._Ao;if(p.Y<0||p.Y>735||p.X<10||p.X>665)continue;
       Vector2 prev;var v=old.TryGetValue(e,out prev)?p-prev:Vector2.Zero;
       if(v.LengthSquared()>144)v=Vector2.Zero;
       fresh[e]=p;
       int wait=Math.Max(0,Math.Max(e._aW+1,e._et)-e._Ne);
       if(e._Xw<e._rgA)wait=Math.Max(wait,Math.Max(1,20-e._Ne));
       if(!e._6U&&wait<=Horizon+delay)
          nearby.Add(new Danger{p=p,v=v,r=Bound(e._2.Length()/8,9,42)+5,wait=Math.Max(wait,31-e._Ne)});
       float dy=start.Y-p.Y;
       if(dy<42||wait>12+delay)continue;
       float lead=delay+Bound(dy/27,3,15);
       float x=p.X+Bound(v.X*lead,-65,65);
       float half=Bound(e._2.X*.5f,8,36);
       float travel=Math.Max(0,Math.Abs(x-start.X)-half)/speed;
       float arrival=lead+Math.Min(travel,16);
       if(e._aJ>0&&e._Ne+arrival>=e._aJ||x<20||x>650||p.Y+v.Y*arrival>start.Y-24)continue;
       float score=travel*4.4f+wait*3+Math.Abs(v.X)*1.4f;
       score-=Bound((450-dy)*.105f,0,36);
       if(v.Y>0)score-=Bound(v.Y*3,0,10);
       if(e._lfA>0&&e._5U<e._lfA*.32f)score-=13;
       if(e==tracking)score-=24;
       lanes.Add(new AimLane{enemy=e,x=x,score=score,half=half});
    }
    float goal=bossX,best=damageable&&bestBoss<float.MaxValue?84+bestBoss*.34f:float.MaxValue;
    tracking=null;
    for(int i=0;i<lanes.Count;i++){
       var lane=lanes[i];float score=lane.score;
       int extra=0;
       for(int j=0;j<lanes.Count&&extra<3;j++){
          if(i!=j&&Math.Abs(lanes[j].x-lane.x)<=lanes[j].half+5)extra++;
       }
       score-=extra*12;
       if(score<best){best=score;tracking=lane.enemy;goal=lane.x;}
    }
    return goal;
 }
 static int Plan(_yz a,_nK s,bool slow,int delay){
    var start=a._pcA._WF;
    float speed=Speed(a,slow);
    for(int i=delay;i>0;i--){
        int slot=(frame+1-i)&15;
        start=Advance(start,Axis(pending[slot])*Speed(a,pendingSlow[slot]),a);
    }
    nearby.Clear();fresh.Clear();
    float goal=SelectAim(s,start,Math.Max(.2f,speed),delay);
    var tmp=old;old=fresh;fresh=tmp;
    for(int i=0;i<hazards.Count;i++){
       Danger h=hazards[i];float reach=22+h.r+speed*Horizon;
       if(h.beam||h.span.LengthSquared()>0||Distance(start-h.p,h.v*(Horizon+delay))<reach*reach)nearby.Add(h);
    }
    TrackBurst(start);
    Forecast(start,speed,delay);
    float best=float.MaxValue;int choice=0;
    foreach(int key in dirs){
       for(int stop=key==0?Horizon:1;stop<=Horizon;stop+=stop==1?1:stop==2?2:stop==4?5:11){
          float cost=PathCost(start,a,key,stop,speed,goal,best);
          if(cost<best){best=cost;choice=key;}
       }
    }
    last=choice;return choice;
 }
}