using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using THMHJ;
public static partial class Night {
 // The original lantern owns the partner, charges, mode, timers and live effects.
 // Keep one whole object per player. Never copy live spell effects between seats.
 static _xO[] lamps=new _xO[4];
 static void InitLamps(){
    var first=stage._ID;
    lamps[0]=first;
    if(first==null)return;
    var c=_tcA._cX;
    try{
       for(int i=1;i<count;i++){
          _tcA._cX=Pick(i);
          var x=new _xO(first._0b,_nK._5o._biA);
          x._wC=first._wC;x._RA=first._RA;x._KN=first._KN;x._iV=first._iV;
          x._4AA=first._4AA;x._6m=first._6m;x._sw=first._sw;
          lamps[i]=x;
       }
    }finally{_tcA._cX=c;}
 }
 // Damage callbacks also run outside the actor loop. The original code reads
 // Program.main._8M._ID and _87 even when given an explicit player argument.
 struct Owner:IDisposable {
    readonly _yz actor;readonly _xO lamp;readonly int previous;
    readonly Cname character;readonly EquipType equipment;
    public Owner(int i){
       actor=stage._87;lamp=stage._ID;previous=seat;
       character=_tcA._cX;equipment=_tcA._p4;
       seat=i;stage._87=players[i];stage._ID=lamps[i];
       _tcA._cX=players[i]._kk;_tcA._p4=players[i]._En;
    }
    public void Dispose(){
       if(actor==null)return;
       seat=previous;stage._87=actor;stage._ID=lamp;
       _tcA._cX=character;_tcA._p4=equipment;
    }
 }
 static bool Live(int i){return players[i]!=null&&!stocks[i].down&&lamps[i]!=null;}
 public static _HS PartnerSkin(_HS source){return InParty?BodyCopy(source):source;}
 public static void LanternTick(_xO x,_OL pool,_yz a){
    if(!sync||!InParty){x._eV(pool,a);return;}
    for(int i=0;i<count;i++)if(Live(i))using(new Owner(i))
       lamps[i]._eV(pool,players[i]);
 }
 public static void PartnerTick(_xO x,_yz a,Vector2? target){
    if(!sync||!InParty){x._XL(a,target);return;}
    for(int i=0;i<count;i++)if(Live(i))using(new Owner(i))
       lamps[i]._XL(players[i],target);
 }
 public static void LanternHud(_xO x,_UEA batch){
    if(InParty&&lamps[Me]!=null){
       // These two display flags describe the current boss card.
       lamps[Me]._4V=x._4V;lamps[Me]._OH=x._OH;
       x=lamps[Me];
    }
    x._eG(batch);
 }
 public static void Partners(_xO x,_UEA batch,Vector2 shift){
    if(!InParty){x._jU(batch,shift);return;}
    for(int j=1;j<=count;j++){
       int i=(Me+j)%count;
       if(!Live(i))continue;
       var buddy=lamps[i]._iK;if(buddy==null)continue;
       using(new Owner(i)){
          float alpha=buddy._pcA._r8._NfA;
          try{
             if(i!=Me)buddy._pcA._r8._NfA=alpha*.52f;
             lamps[i]._jU(batch,shift);
          }finally{buddy._pcA._r8._NfA=alpha;}
       }
    }
 }
 // Stage-wide commands must reach all lanterns. Actor-specific bomb and
 // damage calls stay on the current owner.
 static void StageEvent(_nK s,Action<_nK> action){
    if(!InParty||s!=stage){action(s);return;}
    for(int i=0;i<count;i++)if(lamps[i]!=null&&players[i]!=null)
        using(new Owner(i))action(s);
 }
 public static void ResetLamps(_nK s,bool keep){StageEvent(s,k=>k._Eb(keep));}
 public static void StageBonus(_nK s,int value){StageEvent(s,k=>k._4eA=value);}
 public static void CardLock(_nK s){
    // The stock card end has already closed the current lead's lantern.
    if(sync&&InParty)for(int i=0;i<count;i++)if(i!=lead&&Live(i))
       using(new Owner(i))if(s._4aA)s._t2(true,(_5eA)8,true,null);
    LockLamps(s);
 }
 public static void LockLamps(_nK s){StageEvent(s,k=>k._U3());}
 public static void UnlockLamps(_nK s){StageEvent(s,k=>k._Gy());}
 public static void EndLamps(_nK s){StageEvent(s,k=>k._ae());}
 public static void ScriptPartner(_nK s,Vector2 pos){StageEvent(s,k=>k._edA(pos));}
 public static void ScriptProtect(_nK s,string a,string b,string c,string d){StageEvent(s,k=>k._vx(a,b,c,d));}
 public static void EndProtect(_nK s,string name){StageEvent(s,k=>k._I4(name));}
 public static void ClampEnergy(_nK s,int value){
    s._lq=value;
    if(sync&&InParty)for(int i=0;i<count;i++)if(i!=lead&&lamps[i]!=null){
       var x=lamps[i];x._Fj=Math.Min(x._wC,(int)(x._LCA._Te*.99f));
    }
 }
 static void Hit(int i){using(new Owner(i))players[i]._gS(true,_5eA.Barrage);}
 // Run beam geometry even if the lead ship has protection. Line/Curve
 // still apply the original immunity test separately to the lead ship.
 public static bool BeamGuard(_yz a){return !InParty&&a._dG;}
 public static bool BeamRespawn(_yz a){return !InParty&&a._Fm;}
 static bool LeadCanHit(){return !sync||!InParty||Vulnerable(players[lead]);}
 sealed class Grazes {public int bits;public long shot;}
 static readonly ConditionalWeakTable<object,Grazes> grazes=new ConditionalWeakTable<object,Grazes>();
 static void AwardGraze(int i,long shot,object mark,Vector2 point){
    if(mark!=null){
       var g=grazes.GetOrCreateValue(mark);int bit=1<<i;
       // Pooled bullets and laser samples are reused by the game.
       if(g.shot!=shot){g.shot=shot;g.bits=0;}
       if((g.bits&bit)!=0)return;g.bits|=bit;
    }
    using(new Owner(i))stage._1w(point+_20._VCA);
 }
 public static void GrazeShot(_R9 b,float x,float y){
    if(!sync||!InParty)return;
    for(int i=0;i<count;i++){
       if(i==lead||!Live(i)||players[i]._hBA)continue;
       var v=players[i]._pcA._WF-_20._VCA;
       if(b._bl(x,y,v.X,v.Y,false))AwardGraze(i,b.id,b,new Vector2(b.x,b.y));
    }
 }
 public static void GrazeBeam(_R9 b){BeamGrazes(b,false);}
 public static void GrazeLong(_R9 b){if(b.time%5==0)BeamGrazes(b,true);}
 static void BeamGrazes(_R9 b,bool periodic){
    if(!sync||!InParty||b.grazeb==null)return;
    for(int i=0;i<count;i++){
       if(i==lead||!Live(i)||players[i]._hBA)continue;
       var v=players[i]._pcA._WF-_20._VCA;
       foreach(var dot in b.grazeb){
          var q=dot._x8;
          if(!b._bl(q.X,q.Y,v.X,v.Y,true))continue;
          AwardGraze(i,b.id,periodic?null:dot,q);
          if(periodic)break;
       }
    }
 }
 static int LampHash(int h,int i){
    var x=lamps[i];if(x==null)return h;
    h=((h*31+x._wC)*31+x._RA)*31+x._KN;
    h=((h*31+(int)x._ct)*31+x._E7)*31+(players[i]._Gv?1:0);
    return h*31+(x._iK==null?0:(int)x._iK._kk);
 }
}
