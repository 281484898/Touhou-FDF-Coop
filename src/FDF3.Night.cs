using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using THMHJ;
public static partial class Night {
 static readonly string id=Environment.GetEnvironmentVariable("NIGHT_ROOM");
 static Link net=Connect();
 static readonly bool assist=File.Exists(@"..\Dodge.enabled");
 static int seat,count=1,frame,rand,seq,wait;
 static int[] keys=new int[4],prev=new int[4],held=new int[16];
 static bool sync,dead;
 static _nK stage;
 static _tcA game;
 static _yz[] players=new _yz[4];
 static int Me{get{return net==null?0:net.Role-1;}}
 static Cname Pick(int i){return (Cname)Link.Pilot(Link.Loadout(net.Running,i));}
 static EquipType Model(int i){return Link.TypeB(Link.Loadout(net.Running,i))?EquipType.B:EquipType.A;}
 static int ready;
 public static void Setup(){
   if(net==null||_tcA._SCA)return;
   _tcA._cX=Pick(0);_tcA._p4=Model(0);
 }
 static bool shown,driving;
 static string title;
 public static void Reset(_tcA g){
    sync=false;game=g;seat=0;
    if(title==null)title=g.Window.Title;
    if(!shown||driving!=was){
       g.Window.Title=title+(net!=null?"    |    "+net.Role+"P / "+net.Count+"P":"")+(driving?"    |    AUTO":"");
       shown=true;was=driving;
    }
    if(net==null||net.Latest==frame)driving=false;
 }
 static bool was;
 public static bool Override(){return sync||waiting;}
 static int InputSeat{get{return waiting||stage!=null&&stage._2k?0:seat;}}
 public static bool Down(InputKeys k){return !waiting&&(keys[InputSeat]&(1<<(int)k))!=0;}
 public static bool Pressed(InputKeys k){return Down(k)&&(prev[InputSeat]&(1<<(int)k))==0;}
 public static bool Released(InputKeys k){return !Down(k);}
 public static bool Repeat(InputKeys k,int n){return Down(k)&&(Pressed(k)||held[(int)k]>20&&held[(int)k]%Math.Max(1,n)==0);}
 public static bool Active(){return sync||_tcA._MQ();}
 public static int Overlay(_tcA g){return sync?0:g._ly;}
 public static void Circle(_R9 b,_xeA def,float x,float y){
    if(def._MdA<=0)return;

    if(sync)for(int i=0;i<count;i++){
      if(i==lead||stocks[i].down)continue;
      var a=players[i];if(!Vulnerable(a))continue;
      var v=a._pcA._WF-_20._VCA;
      if(b._VdA(x,y,b.x,b.y,v.X,v.Y,v.X,v.Y,b.wscale,b.hscale,def._MdA,b.head)){
        Hit(i);if(!b.Invincible){b.Dis=true;b.time=b.life+b.add+1;b.Blend=true;}
      }
    }
 }
 public static bool Focus(){return !sync&&_yCA._lo();}
 public static int Seed(){return sync?unchecked(net.Seed+7919*++rand):_tcA._GA();}
 static void Fail(string why){
    if(dead)return;
    dead=true;net.Error=-2;
    File.WriteAllText(@"..\联机记录.txt",why+"  frame="+frame+"  role="+net.Role);
    game.Exit();
 }
 static int Hash(_nK s){
    int h=(((int)_tcA._8eA*31+(int)_tcA._cX)*31+(int)_tcA._xbA)*31+s._0r._ObA;
    if(frame%30==0){
      h=(h*31+s._vi)*31+s._z0;
      for(int i=0;i<count;i++)if(players[i]!=null){
        Vector2 pos=players[i]._pcA._WF;
        h=(h*31+(int)(pos.X*16))*31+(int)(pos.Y*16);h=h*31+stocks[i].life;h=h*31+stocks[i].bomb;h=h*31+stocks[i].power;h=h*31+(stocks[i].down?1:0);h=LampHash(h,i);
      }
    }
    return h;
 }
 // Use the game's active SDL controller on this machine regardless of seat.
 // Fall back to the first XInput device only when SDL has no active pad.
 static int FallbackActions(GamePadState state){
    int bits=0;
    if(state.IsConnected)for(int i=0;i<16;i++){
       foreach(var b in _yCA._0I[(InputKeys)i]){
          if(state.IsButtonDown(b)){bits|=1<<i;break;}
       }
    }
    return bits;
 }
 static int LocalActions(){
    int bits=_yCA._p8()?0:FallbackActions(GamePad.GetState(PlayerIndex.One));
    for(int i=0;i<16;i++)if(_yCA._WQ((InputKeys)i))bits|=1<<i;
    return bits;
 }
 public static bool Gate(_nK s){
   if(net==null||_tcA._SCA)return true;
   if(!replay&&(net.Error!=0||unchecked((uint)(Environment.TickCount-net.Alive))>20000)){Fail("连接中断或战斗状态不一致。请全员使用相同版本重新开房。");return false;}
   if(stage!=s){
     stage=s;count=net.Count;lead=0;players=new _yz[4];players[0]=s._87;lamps=new _xO[4];
     Array.Clear(keys,0,4);Array.Clear(prev,0,4);ResetSensors();
   }
   int f=frame+1;
   if(!replay&&net.Latest<f){
     bool active=game.IsActive&&game._ly==0;
     int bits=active?LocalActions():0;
     var ship=players[Me];
     if(active&&ship!=null&&!stocks[Me].down&&!s._2k&&Auto(ship)) bits=(bits&~960)|(Plan(ship,s,(bits&8192)!=0,net.Delay)<<6);
     pending[f&15]=(bits>>6)&15;pendingSlow[f&15]=(bits&8192)!=0;net.Submit(f,bits,Hash(s));
   }
   long word=0;
   if(replay){
      if(input.BaseStream.Position+12>input.BaseStream.Length){game.Exit();return false;}
      word=input.ReadInt64();if(input.ReadInt32()!=Hash(s)){Fail("录像状态与当前游戏不一致");return false;}
   }else if(f>net.Delay&&!net.Read(f-net.Delay,out word)){
     if(++wait>7200)Fail("等待队友进入关卡超时。");
     return false;
   }
   Record(word,Hash(s));wait=0;frame=f;sync=true;seat=lead;
   for(int i=0;i<count;i++){
     prev[i]=keys[i];keys[i]=(int)(word>>(16*i))&65535;
   }
   for(int k=0;k<16;k++)held[k]=Down((InputKeys)k)?held[k]+1:0;
   return true;
 }
 static MovementRecordFrame Move(int d){
   var v=new MovementRecordFrame();
   v.DigitalDirections=(byte)d;v.DirectionPresses=(byte)(d&~(prev[seat]>>6));
   return v;
 }
 public static MovementRecordFrame Motion(){
   if(sync)return Move((keys[seat]>>6)&15);
   var s=game._8M;
   if(s!=null&&!s._2k&&s._87!=null&&Auto(s._87))return Move(Plan(s._87,s,_yCA._WQ(InputKeys.Slow),0));
   return _yCA._zg();
 }
 public static void Spawn(_yz p,bool intro){
   p._Ff(intro);ResetSensors();
   if(!sync)return;
   var data=_nK._5o;
   if(players[1]!=null&&players[lead]==p){
     for(int j=0;j<count;j++)if(j!=lead&&players[j]!=null&&!stocks[j].down){players[j]._VR(p._K2);players[j]._Ff(intro);}
     return;
   }
   BeginStocks();players[0]=p;InitLamps();
   for(int i=1;i<count;i++){
     var c=Pick(i);int k=(int)c-1;
     var a=new _yz(BodyCopy(data._Cp[k]),data._L5[k],Clone(data._tL),data._fA,data._vk,c,Model(i));
     a._VR(p._K2);players[i]=a;a._Ff(intro);a._pcA._r8._NfA=p._pcA._r8._NfA;
   }
 }
 static readonly System.Reflection.MethodInfo clone=typeof(object).GetMethod("MemberwiseClone",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
 static _BR Clone(_BR src){var result=(_BR)clone.Invoke(src,null);
    if(src._SbA!=null){
       result._SbA=new _Wp();
       foreach(var anim in src._SbA._QBA)result._SbA._hu(anim);
    }
    return result;}
 static _HS BodyCopy(_HS original){
   var copy=(_HS)clone.Invoke(original,null);
   copy._ZM=new Dictionary<string,_wiA>();
   foreach(var part in original._ZM){
     var p=(_wiA)clone.Invoke(part.Value,null);
     copy._ZM.Add(part.Key,p);p._eC=new Dictionary<_a1,_7z>();
     foreach(var anim in part.Value._eC){
        var frame=(_7z)clone.Invoke(anim.Value,null);
        frame._BV=Clone(frame._BV);p._eC.Add(anim.Key,frame);
     }
   }
   return copy;
 }
 public static void Tick(_yz p,_OL pool,_Fu bosses,_IC enemies){
   NextSensors();seq++;
   Actors(p,pool,bosses,enemies);
 }
 public static void FadeIn(_nK s){
   if(!InParty||s!=stage||s._87==null)return;
   for(int i=0;i<count;i++)if(i!=lead&&players[i]!=null&&!stocks[i].down)
      players[i]._pcA._r8._NfA=s._87._pcA._r8._NfA;
 }
 static void Paint(_yz p,_UEA sb,Vector2 v,int layer){
   for(int j=0;j<count;j++){
     int i=(j+Me+1)%count;
     var a=i==lead?p:players[i];if(InParty&&stocks[i].down)continue;
     if(a==null)continue;
     float alpha=a._pcA._r8._NfA;
     if(i!=Me)a._pcA._r8._NfA=MathHelper.Clamp(alpha,0,1)*.52f;
     try{
       using(var owner=InParty?new Owner(i):default(Owner))switch(layer){case 0:a._lH(sb,v);break;case 1:a._fCA(sb,v);break;case 2:a._b6(sb,v);break;case 3:a._85(sb,v);break;}
     }finally{a._pcA._r8._NfA=alpha;}
   }
 }
 public static void Draw(_yz p,_UEA s,Vector2 v){Paint(p,s,v,0);}
 public static void DrawA(_yz p,_UEA s,Vector2 v){Paint(p,s,v,1);}
 public static void DrawB(_yz p,_UEA s,Vector2 v){Paint(p,s,v,2);}
 public static void DrawC(_yz p,_UEA s,Vector2 v){Paint(p,s,v,3);}
 static bool nested;
 public static void Enemy(_ECA e,_yz a){
    if(!sync||nested)return;
    try{nested=true;for(int i=0;i<count;i++)if(i!=lead&&!stocks[i].down&&players[i]!=null)using(new Owner(i))e._gZ(players[i]);}finally{nested=false;}
 }
 public static void Boss(_po e,_yz a){
    if(!sync||nested)return;
    try{nested=true;for(int i=0;i<count;i++)if(i!=lead&&!stocks[i].down&&players[i]!=null)using(new Owner(i))e._AI(players[i]);}finally{nested=false;}
 }
 public static void Special(_f9 e,_yz a){
    if(assist&&!nested)SenseFamiliar(e);
    if(!sync||nested)return;
    var c=_tcA._cX;
    try{
       nested=true;
       for(int i=0;i<count;i++)if(i!=lead&&!stocks[i].down&&Vulnerable(players[i])){
          using(new Owner(i))e._Tc(players[i]);
       }
    }finally{nested=false;_tcA._cX=c;}
 }
 static bool Vulnerable(_yz a){return a!=null&&!a._hBA&&!a._dG&&!a._Fm;}
 public static bool Bullet(_R9 b,Vector2 last,Vector2 now,Vector2 from,Vector2 to,float angle,Vector2 origin,Vector2 scale,Rectangle rect,float r,bool skip,ref Vector2 hit){

   bool ok=b._sd(last,now,from,to,angle,origin,scale,rect,r,skip,out hit);
   if(sync)for(int i=0;i<count;i++){
      if(i==lead||stocks[i].down)continue;
     var a=players[i];Vector2 q=Vector2.Zero;
     if(Vulnerable(a)&&b._sd(a._DeA-_20._VCA,a._pcA._WF-_20._VCA,from,to,angle,origin,scale,rect,r,false,out q)){
       Hit(i);if(!b.Invincible){b.Dis=true;b.time=b.life+b.add+1;b.Blend=true;}
     }
   }
   return ok;
 }
 public static bool Curve(_5f c,Func<Vector2,Vector2,float,Vector2,Vector2,Vector2,float,float,bool> hit,Vector2 x,Vector2 y,Vector2 size,float r,float angle,float length){
    if(sync)for(int i=0;i<count;i++){
      if(i==lead||stocks[i].down)continue;
      var a=players[i];if(!Vulnerable(a))continue;
      var v=a._pcA._WF-_20._VCA;
      if(c._cU(hit,v,v,size,r,angle,length))Hit(i);
    }
    return LeadCanHit()&&c._cU(hit,x,y,size,r,angle,length);
 }
 public static bool Line(_R9 b,float x,float y,float X,float Y,float px,float py,float qx,float qy,float width,float length,float radius,float angle){
    if(sync&&b.wscale>=.5f)for(int i=0;i<count;i++){
       if(i==lead||stocks[i].down)continue;
       var a=players[i];if(!Vulnerable(a))continue;
       var v=a._pcA._WF-_20._VCA;
       if(b._VdA(x,y,X,Y,v.X,v.Y,v.X,v.Y,width,length,radius,angle))Hit(i);
    }
    return LeadCanHit()&&b._VdA(x,y,X,Y,px,py,qx,qy,width,length,radius,angle);
 }
}
