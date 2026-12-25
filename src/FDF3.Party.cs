using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using THMHJ;
public static partial class Night {
 struct Resources{public int life,bomb,power;public bool down;}
 static Resources[] stocks=new Resources[4];
 static int lead,collector;
 static bool top;
 static void Save(int i){
    stocks[i].life=stage._z0;stocks[i].bomb=stage._q0;
    stocks[i].power=stage._ao;
 }
 static void Load(int i){
    stage._z0=stocks[i].life;stage._q0=stocks[i].bomb;stage._ao=stocks[i].power;stage._ID=lamps[i];
    stage._87=players[i];seat=i;
 }
 static void BeginStocks(){
    lead=0;collector=0;
    for(int i=0;i<count;i++){stocks[i].down=false;Save(i);}
 }
 static int Survivor(int except){
    for(int i=0;i<count;i++)if(i!=except&&!stocks[i].down&&players[i]!=null)return i;
    return -1;
 }
 public static void Over(_nK s){
    if(sync&&Survivor(seat)>=0){stocks[seat].down=true;s._rA=false;return;}
    s._0U();
 }
 public static void ContinueTeam(_nK s){
    if(!sync||!InParty||s!=stage||count<2)return;
    // The last survivor can be any seat. Restore everyone from the single
    // accepted continue, including that seat, then hand the stage back to 1P.
    BeginStocks();
    for(int i=0;i<count;i++){
       var a=players[i];
       using(new Owner(i)){
          if(lamps[i]!=null)lamps[i]._S3(false);
          a._gS(false,_5eA.None);
          a._jH=true;a._nv=61;
          a._pcA._r8._NfA=1f;
          a._Fn(336+(i-(count-1)*.5f)*32);
       }
    }
    Load(0);
    _tcA._cX=players[0]._kk;_tcA._p4=players[0]._En;
 }
 static void Revive(int i){
    var a=players[i];stocks[i].down=false;stocks[i].life-=5;stocks[i].bomb=15;
    using(new Owner(i))a._gS(false,_5eA.None);a._nv=61;a._jH=true;a._Fn(336+(i-(count-1)*.5f)*32);
 }
 static void Actors(_yz p,_OL pool,_Fu mobs,_IC bosses){
    if(!sync||players[lead]==null){p._dJ(pool,mobs,bosses);return;}
    if(stage._87!=players[lead]){players[lead]=stage._87;}
    Save(lead);
    var motion=_tcA._XAA;var c=_tcA._cX;var eq=_tcA._p4;
    bool was=stage._rA;
    try{
      for(int i=0;i<count;i++){
         var a=players[i];if(a==null||stocks[i].down)continue;
         Load(i);_tcA._cX=a._kk;_tcA._p4=a._En;
         _tcA._XAA=i==lead?motion:Move((keys[i]>>6)&15);
         int life=stage._z0;
         a._dJ(pool,mobs,bosses);
         if(stage._z0<life)stage._ao=Math.Max(0,stage._ao-50);
         Save(i);
         if(stocks[i].life<0&&Survivor(i)>=0){
             stocks[i].down=true;stage._rA=was;
         }
         if(stocks[i].down){stocks[i].life=0;stocks[i].bomb=0;}
      }
    }finally{
      if(stocks[lead].down){int next=Survivor(-1);if(next>=0)lead=next;}
      Load(lead);_tcA._XAA=motion;_tcA._cX=c;_tcA._p4=eq;
    }
 }
 public static void Collect(_v9 item,_Y map,Vector2 pos,Vector2 alt,_yz familiar,bool force,bool block){
    if(!sync||players[lead]==null){item._JY(map,pos,alt,familiar,force,block);return;}
    int n=lead;float min=float.MaxValue;
    for(int k=0;k<count;k++){
       int i=(k+collector)%count;var a=players[i];
       if(a==null||stocks[i].down||a._hBA||a._XY)continue;
       var q=a._pcA._WF;
       float dist=Vector2.DistanceSquared(q,item._WbA);
       if(dist<2304)dist-=2000000;
       else if(a._PR||q.Y<=_tcA._ebA._Rg[(int)a._kk-1])dist-=1000000;
       if(dist<min){min=dist;n=i;}
    }
    if(min==float.MaxValue){item._JY(map,Vector2.Zero,Vector2.Zero,null,false,true);return;}
    if(item._Jx)return;
    var ship=players[n];
    int hp=stage._z0,b=stage._q0,p=stage._ao;
    using(new Owner(n)){
       item._JY(map,ship._pcA._WF,ship._iv,lamps[n]==null?null:lamps[n]._iK,false,ship._PR||stage._4N>1);
    }
    int dl=stage._z0-hp,db=stage._q0-b,dp=stage._ao-p;
    if(item._Jx){
       var type=item._ZC;
       if(type==_9.BigUp||type==_9.Up){dl=type==_9.Up?1:5;db=0;}
       if(type==_9.BigBomb||type==_9.Bomb)db=type==_9.Bomb?1:5;
       if(type==_9.Full)dp=400;
       if(type==_9.Red||type==_9.BigRed)dp=type==_9.Red?1:5;
       if(dp>0)stage._ao=Math.Min(400,p+dp);
    }
    if(item._Jx)collector=(n+1)%count;
    if(dl==0&&db==0&&dp==0)return;
    Save(lead);
    for(int i=0;i<count;i++){
       if(i==lead||players[i]==null)continue;
       int extended=stocks[i].life+Math.Max(0,dl);
       stocks[i].life=Math.Min(50,extended);
       stocks[i].bomb=Math.Min(50,stocks[i].bomb+Math.Max(0,db)+Math.Max(0,extended-50));
       stocks[i].power=Math.Min(400,stocks[i].power+Math.Max(0,dp));
       if(stocks[i].down&&stocks[i].life>=5)Revive(i);
    }
 }
 public static float PowerFactor(float factor,_20 source){
    if(!sync||source==null)return factor;
    for(int i=0;i<count;i++){
      var a=players[i];if(a==null)continue;
      var shots=a._lU==null?null:a._lU._kcA;
      if(a._5C==source||a._JU==source||a._RE==source||(shots!=null&&Array.IndexOf(shots,source)>=0))
          return factor*(.5f+.5f*MathHelper.Clamp(stocks[i].power,0,400)/400f);
    }
    return factor;
 }
 static bool InParty{get{return net!=null&&stage!=null&&!_tcA._SCA&&players[1]!=null;}}
 public static bool Visible(_yz a){return !InParty||top&&a==players[Me]&&!stocks[Me].down;}
 public static bool Slow(InputKeys k){return InParty?(keys[Me]&(1<<(int)k))!=0:_tcA._4k(k);}
 public static void Top(_nK s,_UEA sb){
    if(!InParty||s._2k||players[Me]==null||stocks[Me].down)return;
    top=true;
    try{players[Me]._3F(sb,false,s._9q);}finally{top=false;}
 }
 static Texture2D labels;
 static void PreparePanel(GraphicsDevice device){
    if(labels!=null&&!labels.IsDisposed&&labels.GraphicsDevice==device)return;
    if(labels!=null)labels.Dispose();
    labels=new Texture2D(device,512,256);
    using(var bmp=new System.Drawing.Bitmap(512,256,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
       using(var g=System.Drawing.Graphics.FromImage(bmp)){
          g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
          g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
          var inks=new[]{Ink(255,122,146),Ink(99,231,255),Ink(255,222,88),Ink(180,247,137)};
          for(int i=0;i<4;i++)Label(g,(i+1)+"P",32+i*64,23,29,inks[i],54,"script",true);
          Label(g,"退场",302,23,26,Ink(249,149,146),78,"KaiTi",true);
          Label(g,"火 力",407,23,37,Ink(152,211,255),100,"KaiTi",true);
          for(int j=0;j<10;j++)Label(g,j.ToString(),20+40*j,72,32,ivory,36,"script",true);
          using(var dot=new System.Drawing.SolidBrush(ivory))g.FillEllipse(dot,416,68,8,8);
          for(int q=1;q<=4;q++)Label(g,q+"/5",q*60-30,218,22,ivory,48,"Times New Roman",true);
          Label(g,"×",276,218,30,ivory,32,"Times New Roman",true);
          Label(g,"0",468,72,26,mist,30,"script",true);
          using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.Rectangle(1,101,510,86),Ink(7,3,16,0),Ink(7,3,16,216),0f)){
             brush.Blend=new System.Drawing.Drawing2D.Blend{Positions=new[]{0f,.10f,.75f,1f},Factors=new[]{0f,1f,.9f,0f}};
             g.FillPolygon(brush,new[]{new System.Drawing.Point(1,102),new System.Drawing.Point(367,102),
                new System.Drawing.Point(354,106),new System.Drawing.Point(499,103),new System.Drawing.Point(458,112),
                new System.Drawing.Point(510,115),new System.Drawing.Point(504,181),new System.Drawing.Point(432,183),
                new System.Drawing.Point(441,186),new System.Drawing.Point(79,184),new System.Drawing.Point(14,186)});
          }
       }
       var data=bmp.LockBits(new System.Drawing.Rectangle(0,0,512,256),System.Drawing.Imaging.ImageLockMode.ReadOnly,bmp.PixelFormat);
       byte[] buf=new byte[512*256*4];
       try{System.Runtime.InteropServices.Marshal.Copy(data.Scan0,buf,0,buf.Length);}finally{bmp.UnlockBits(data);}
       labels.SetData(buf);
    }
 }
 static void SeatMark(_UEA sb,int i,int x,int y,int height,Color tint){
    int w=height*4/3;
    sb.Draw(labels,new Rectangle(x,y-height/2,w,height),new Rectangle(i*64,0,64,46),tint);
 }
 static void Tokens(_UEA sb,int x,int y,int amount,int anim,int row,Color tint,bool compact){
    amount=Math.Max(0,Math.Min(50,amount));
    if(amount==0){sb.Draw(labels,new Rectangle(x,y-16,28,32),new Rectangle(448,48,40,48),tint);return;}
    int slots=(amount+4)/5;
    bool fraction=amount%5!=0;
    int stride=Math.Min(compact?18:21,(fraction?78:98)/Math.Max(1,slots-1));
    int size=Math.Min(compact?52:61,stride*4);
    var sheet=_nK._5o._68;
    var source=new Rectangle(anim*70,row,70,70);
    if(slots>6){
       // High stocks use one native icon and a count so two seats never overlap.
       size=compact?52:60;
       sb.Draw(sheet,new Rectangle(x+11-size/2,y-size/2,size,size),source,tint);
       sb.Draw(labels,new Rectangle(x+19,y-15,22,30),new Rectangle(256,194,40,48),tint);
       int full=amount/5;
       if(full==10)sb.Draw(labels,new Rectangle(x+33,y-15,24,30),new Rectangle(40,48,40,48),tint);
       sb.Draw(labels,new Rectangle(x+(full==10?47:33),y-15,24,30),new Rectangle((full%10)*40,48,40,48),tint);
       if(!fraction)return;
       x+=55;amount%=5;slots=1;
    }
    for(int j=0;j<slots;j++){
       int remaining=amount-5*j;
       var rect=new Rectangle(x+12+j*stride-size/2,y-size/2,size,size);
       if(remaining>=5)sb.Draw(sheet,rect,source,tint);
       else{
          var dim=tint;dim.A=(byte)(tint.A*.32f);
          sb.Draw(sheet,rect,source,dim);
          int cut=_nK._gY[remaining-1],drop=cut*size/70;
          sb.Draw(sheet,new Rectangle(rect.X,rect.Y+drop,size,size-drop),
             new Rectangle(source.X,row+cut,70,70-cut),tint);
          sb.Draw(labels,new Rectangle(x+22+j*stride,y-15,34,30),new Rectangle((remaining-1)*60,194,60,48),tint);
       }
    }
 }
 static void PowerDigits(_UEA sb,int x,int y,int amount,Color tint,bool compact){
    int h=compact?34:40;int p=Math.Max(0,Math.Min(400,amount));
    for(int j=0;j<4;j++){
       int glyph=j==0?p/100:j==1?10:j==2?p/10%10:p%10;
       sb.Draw(labels,new Rectangle(x,y-h/2+(j==1?7:0),h*5/6,h),new Rectangle(glyph*40,48,40,48),tint);
       x+=j==1?15:j==0?16:21;
    }
 }
 public static bool TeamPanel(_nK s,_UEA sb,Vector2 shift){
    if(!InParty||s!=stage||count<2)return false;
    PreparePanel(sb.GraphicsDevice);
    var tint=Color.White;tint.A=(byte)(255*MathHelper.Clamp(_nK._5o._Zg._r8._NfA,0,1));
    int origin=(int)shift.X;
    bool compact=count>2;
    int lifeAnim=s._ug/6%7,bombAnim=s._VF/6%7;
    sb.Draw(labels,new Rectangle(origin+948,431,486,compact?65:53),new Rectangle(2,103,508,80),tint);
    sb.Draw(labels,new Rectangle(origin+971,compact?440:434,118,46),new Rectangle(355,0,118,46),tint);
    for(int i=0;i<count;i++){
       int x=origin+1087+(i%2)*171;
       int dy=compact?i/2*26-13:0;
       int h=compact?32:37;
       SeatMark(sb,i,x,216+dy,h,tint);SeatMark(sb,i,x,272+dy,h,tint);
       int left=x+47;
       Tokens(sb,left,216+dy,stocks[i].life,lifeAnim,70,tint,compact);
       Tokens(sb,left,272+dy,stocks[i].bomb,bombAnim,140,tint,compact);
       int y=(compact?463:457)+dy;
       SeatMark(sb,i,x,y,h,tint);
       if(stocks[i].down)sb.Draw(labels,new Rectangle(left,y-19,76,38),new Rectangle(258,0,88,46),tint);
       else PowerDigits(sb,left,y,stocks[i].power,tint,compact);
    }
    return true;
 }
 public static void Hud(_tcA g){
    if((inLobby&&menuVisible)||waiting)LobbyPaint(g);
 }
}
