using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;
using X=Microsoft.Xna.Framework.Color;
using Rect=Microsoft.Xna.Framework.Rectangle;
using C=System.Drawing.Color;
public static partial class Night{
 static Texture2D overlay,glint;
 static byte[] pixels;
 static string signature;
 // MonoGame Color uses RGBA; draw with R and B interchanged on the GDI bitmap.
 static C Ink(int r,int g,int b,int a=255){return C.FromArgb(a,b,g,r);}
 static readonly C ivory=Ink(255,249,231),gold=Ink(255,213,123),mist=Ink(214,211,222),peach=Ink(255,170,155),jade=Ink(167,239,210);
 static readonly string hand=Face("Segoe Print","Comic Sans MS","Segoe Script","Arial");
 static readonly string scriptCN=Face("KaiTi","STKaiti","SimSun","Microsoft YaHei");
 static string Face(params string[] names){
    foreach(string face in names)try{using(var fam=new FontFamily(face)){return fam.Name;}}catch(ArgumentException){}
    return FontFamily.GenericSerif.Name;
 }
 static void Label(Graphics g,string value,float x,float y,float size,C color,float width=0,string font="KaiTi",bool bold=false){
    if(String.IsNullOrEmpty(value))return;
    bool english=font=="script";
    bool latin=english||font=="Times New Roman"||font=="Consolas";
    string face=english?hand:latin?"Times New Roman":scriptCN;
    using(var f=new Font(face,size,english||bold||!latin&&size<23?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
    using(var fmt=new StringFormat(StringFormat.GenericTypographic))
    using(var path=new GraphicsPath())
    using(var brush=new SolidBrush(color)){
       fmt.Alignment=StringAlignment.Center;fmt.LineAlignment=StringAlignment.Center;
       fmt.FormatFlags|=StringFormatFlags.NoWrap;fmt.Trimming=StringTrimming.EllipsisCharacter;
       if(width==0)width=1100;
       if(!latin||value.Length>20){
          var box=new RectangleF(x-width/2,y-size,width,size*2);
          path.AddString(value,f.FontFamily,(int)f.Style,size,box,fmt);
       }else path.AddString(value,f.FontFamily,(int)f.Style,size,new PointF(0,0),fmt);
       var b=path.GetBounds();
       if(b.Width<.02f)return;
       using(var mtx=new Matrix()){
          mtx.Translate(x,y);
          if(english)mtx.Shear(-.18f,0);
          mtx.Scale(Math.Min(english?1.09f:1,width/b.Width),1);
          mtx.Translate(-b.X-b.Width*.5f,-b.Y-b.Height*.5f);
          path.Transform(mtx);
       }
       float line=english?size*.16f:size*.085f;
       for(int i=english?4:2;i>0;i--){
          using(var p=new Pen(Ink(8,4,14,i==1?238:english?85:52),line*i)){
             p.LineJoin=LineJoin.Round;g.DrawPath(p,path);
          }
       }
       g.FillPath(brush,path);
       if(!latin||english)using(var w=new Pen(color,english?.55f:.34f)){w.LineJoin=LineJoin.Round;g.DrawPath(w,path);}
    }
 }
 static void Divider(Graphics g,float x,float y,float w){
    using(var b=new LinearGradientBrush(new RectangleF(x,y,w,2),Ink(234,174,86,0),Ink(252,224,154,200),0f)){
       b.SetBlendTriangularShape(.5f);g.FillRectangle(b,x,y,w,1);
    }
 }
 static void Shade(Graphics g,int x,int y,int w,int h,C a,C b,float angle=0){
    using(var brush=new LinearGradientBrush(new Rectangle(x-1,y-1,w+3,h+3),a,b,angle)){brush.WrapMode=WrapMode.TileFlipXY;g.FillRectangle(brush,x,y,w,h);}
 }
 static void Diamond(Graphics g,float x,float y,float r,C c){
    using(var brush=new SolidBrush(c))g.FillPolygon(brush,new[]{new PointF(x-r,y),new PointF(x,y-r),new PointF(x+r,y),new PointF(x,y+r)});
 }
 static void Band(Graphics g,int x,int y,int w){
    using(var b=new LinearGradientBrush(new Rectangle(x,y-24,w,48),Ink(43,10,19,0),Ink(160,36,36,220),0f)){
       b.SetBlendTriangularShape(.48f);g.FillRectangle(b,x,y-24,w,48);
    }
    Divider(g,x,y-24,w);Divider(g,x,y+24,w);
    Diamond(g,x+28,y,7,gold);Diamond(g,x+w-28,y,7,gold);
 }
 static void Header(Graphics g,string text,string latin,int x,int y){
    Label(g,text,x,y,38,ivory,540,"KaiTi",true);
    Divider(g,x-232,y+28,464);Label(g,latin,x,y+51,21,ivory,500,"script",true);
 }
 static void Footer(Graphics g,string hint,string keysText){
    Shade(g,0,581,1280,139,Ink(8,6,19,0),Ink(8,6,19,243),90);
    bool msg=!String.IsNullOrEmpty(toast)&&menuTime<toastUntil;
    Label(g,msg?toast:hint,640,633,22,msg?gold:ivory,1210,"KaiTi");
    Divider(g,58,658,1164);
    Label(g,keysText,640,687,19,mist,1210,"KaiTi");
 }
 static string DisplayName(string[] names,int i){
    string s=i<names.Length?names[i]:"";
    return s.StartsWith((i+1)+"P ")?s.Substring(3):"";
 }
 static void Layout(Graphics g){
    g.ScaleTransform(1.5f,1.5f);
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    g.SmoothingMode=SmoothingMode.AntiAlias;
    if(waiting){
       Shade(g,0,0,1280,720,Ink(9,6,24,130),Ink(9,6,24,170),90);
       Header(g,"等待房主选关","Stage Select",640,302);
       Footer(g,"房主正在原版菜单中选择难度、关卡或符卡","选择完成后将自动进入战斗");return;
    }
    if(page!=Screen.Room){
       Shade(g,0,0,660,720,Ink(11,6,26,126),Ink(11,6,26,0));
       Shade(g,0,446,1280,99,Ink(9,6,21,0),Ink(9,6,21,251),90);
       Shade(g,0,545,1280,175,Ink(9,6,21,251),Ink(9,6,21,105),90);
       if(page==Screen.Entry){
          Header(g,"月 下 共 斗","Multiplayer",300,260);
          string[] titles={"创建好友房","加入好友房","退出游戏"};
          string[] phrases={"Create Room","Join Room","Exit"};
          for(int i=0;i<3;i++){
             bool on=entry==i;int y=385+75*i;
             Label(g,phrases[i],245,y,on?34:29,on?C.White:Ink(182,177,182),334,"script",true);
             Label(g,titles[i],475,y+2,on?23:21,on?ivory:mist,153,"KaiTi",true);
          }
          Footer(g,new[]{"邀请最多三位 Steam 好友，一起出击","输入好友发来的房间号","关闭游戏并返回桌面"}[entry],
             showPad?"↑ ↓  选择          A  确定          B  退出":"↑ ↓  选择          Z / Enter  确定          X / Esc  退出");
       }else if(page==Screen.Code){
          Header(g,"输入房间号","Join Room",300,288);
          Divider(g,12,389,576);Divider(g,12,461,576);
          Label(g,roomCode.Length==0?showPad?"按 X 粘贴房间号":"按 V 粘贴房间号":roomCode,300,424,roomCode.Length==0?26:35,gold,565,roomCode.Length==0?"KaiTi":"Consolas",true);
          Label(g,showPad?"↑ ↓ 选数字   [ "+digit+" ]    → 输入    ← 删除":"数字键输入    Backspace 删除",300,506,19,ivory,540,"KaiTi");
          Footer(g,"请确认你与房主互为 Steam 好友",showPad?"X  粘贴          A  加入          B  返回":"V  粘贴          Z / Enter  加入          X / Esc  返回");
       }else{
          Header(g,connectingHost?"正在创建房间":"正在加入房间","Connecting",300,342);
          Footer(g,"正在连接 Steam 好友房间",showPad?"B  取消":"X / Esc  取消");
       }
       return;
    }
    bool host=lobby.Host;
    int n=lobby.Count,lineup=lobby.Lineup;
    int lv=host?difficulty:lobby.Mask,hp=host?multiplier:lobby.Hp,buf=host?buffer:lobby.BufferFrames;
    Shade(g,0,0,650,720,Ink(12,5,25,237),Ink(10,6,17,0));
    Shade(g,0,0,1280,170,Ink(9,5,21,245),Ink(9,5,21,0),90);
    Header(g,"月 下 共 斗","Character Select",243,65);
    Label(g,"房间号   "+lobby.Room,817,55,28,ivory,550,"KaiTi",true);
    Label(g,showPad?"Y  复制":"C  复制",1168,56,21,gold,150,"KaiTi");
    Divider(g,528,92,712);
    string[] captions={"我的自机","自机型号","出击模式","首领血量","输入缓冲"};
    string[] values={pilots[choice-1],typeB?"B 型":"A 型",lv>=1&&lv<=5?diffs[lv-1]:"等待房主",hp>0?hp+" 倍":"—",buf>0?buf+" 帧":"—"};
    for(int i=0;i<captions.Length;i++){
       bool on=cursor==i&&!locked;
       int y=163+63*i;
       if(on)Band(g,18,y,450);
       Label(g,captions[i],131,y,25,on?ivory:mist,158);
       Label(g,values[i],312,y,i==2&&lv>=1&&lv<=4?23:on?31:27,on?gold:!host&&i>=2?mist:ivory,210,i==2&&lv>=1&&lv<=4?"script":"KaiTi",true);
       if(on){Label(g,"‹",205,y-2,32,gold,40,"Times New Roman");Label(g,"›",420,y-2,32,gold,40,"Times New Roman");}
    }
    string note=locked?showPad?"按 B 取消准备后可重新选机":"按 X 取消准备后可重新选机":new[]{"允许多人选择同一角色","左右切换 A 型和 B 型","房主选关可进入额外难度和练习","按原版血量的 1 至 4 倍调整","网络波动较大时可增加帧数"}[cursor];
    Label(g,note,243,466,18,gold,470,"KaiTi");
    Shade(g,0,441,1280,100,Ink(9,6,21,0),Ink(9,6,21,252),90);
    Shade(g,0,541,1280,179,Ink(9,6,21,252),Ink(9,6,21,225),90);
    int ping=lobby.Latency;
    Label(g,RoomMeter.Suggest(ping,n)+(host?(showPad?"     X 采用":"     V 采用"):""),248,500,21,gold,480,"KaiTi",true);
    var names=lobby.Note.Split(new[]{"  "},StringSplitOptions.None);
    for(int i=0;i<4;i++){
       int x=166+316*i;
       bool mine=lobby.Role==i+1;
       int p=mine?MySelection:Link.SlotValue(lineup,i);
       bool present=i<n&&p>0&&p<=16;
       if(i>0&&i<n)Label(g,RoomMeter.Player(ping,i),x,517,19,ivory,220,"KaiTi",true);
       if(mine)Band(g,x-154,554,308);else Divider(g,x-141,578,282);
       string status=i>=n?"等待加入":i==0?"房主":Link.Ready(p)?"已准备":"选机中";
       string name=mine?"自己":DisplayName(names,i);
       Label(g,(i+1)+"P   "+(present?pilots[Link.Pilot(p)-1]+(Link.TypeB(p)?" B":" A"):"空席"),x,554,25,mine?gold:present?ivory:mist,254,"KaiTi",true);
       Label(g,(name.Length>0?name+"  ·  ":"")+status,x,600,18,Link.Ready(p)?jade:present?gold:mist,296,"KaiTi");
    }
    string hint=host?(launchUntil>menuTime?"正在出击…":lobby.Note.StartsWith("仅限")?lobby.Note:Link.Team(lineup,n)!=0?"全员准备完毕":"等待好友加入并准备"):locked?"等待房主出击":showPad?"确认自机后按 A 准备":"确认自机后按 Z 准备";
    if(!String.IsNullOrEmpty(toast)&&menuTime<toastUntil)hint=toast;
    Divider(g,50,623,1180);Label(g,hint,640,646,20,ivory,1200,"KaiTi");
    Label(g,showPad?(host?"↑ ↓  选择项目       ← →  调整       A  出击       B  离开":locked?"A / B  取消准备         Y  复制房间号":"↑ ↓  角色 / 型号       ← →  调整       A  准备       B  离开"):host?"↑ ↓  选择项目       ← →  调整       Z / Enter  出击       X / Esc  离开":locked?"Z / X  取消准备         C  复制房间号":"↑ ↓  角色 / 型号       ← →  调整       Z / Enter  准备       X / Esc  离开",640,688,19,mist,1220,"KaiTi");
 }
 static void DropMenu(){
    if(overlay!=null)overlay.Dispose();if(glint!=null)glint.Dispose();
    overlay=glint=null;pixels=null;signature=null;
 }
 static void UpdateSheet(GraphicsDevice d){
    if(overlay==null||overlay.IsDisposed||overlay.GraphicsDevice!=d){
       DropMenu();overlay=new Texture2D(d,1920,1080);
       pixels=new byte[1920*1080*4];glint=new Texture2D(d,1,1);glint.SetData(new[]{X.White});
    }
    var state=String.Join("/",new object[]{page,entry,cursor,showPad,digit,choice,typeB,locked,roomCode,connectingHost,difficulty,multiplier,buffer,waiting,launchUntil>menuTime,menuTime<toastUntil?toast:""});
    if(lobby!=null&&!waiting)state+=String.Join("/",new object[]{lobby.Role,lobby.Room,lobby.Lineup,lobby.Count,lobby.Note,lobby.Mask,lobby.BufferFrames,lobby.Hp,lobby.Latency});
    if(state==signature)return;
    using(var bmp=new Bitmap(1920,1080,PixelFormat.Format32bppPArgb)){
       using(var ctx=Graphics.FromImage(bmp))Layout(ctx);
       var data=bmp.LockBits(new Rectangle(0,0,1920,1080),ImageLockMode.ReadOnly,bmp.PixelFormat);
       try{Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{bmp.UnlockBits(data);}
    }
    overlay.SetData(pixels);signature=state;
 }
 static float TitleFade(float phase){return Microsoft.Xna.Framework.MathHelper.SmoothStep(0,1,Math.Max(0,(phase-.73f)/.27f));}
 static void LobbyPaint(_tcA g){
    var sb=g._78;var a=_c8._rd;
    if(a==null||a._Lj==null||a._Lj._VS==null)return;
    if(sb._ZI)sb._EQ();
    UpdateSheet(g.GraphicsDevice);sb._Ks();
    double time=Environment.TickCount*.001;
    var whole=new Rect(0,0,1920,1080);
    var src=new Rect(122+(int)(Math.Sin(time*.11)*17),80,1920,1080);
    sb.Draw(a._Lj._VS,whole,src,X.White);
    sb.Draw(a._7l._VS,whole,new Rect(src.X+(int)(Math.Sin(time*.17)*16),85,1920,1080),X.White);
    bool room=page==Screen.Room&&!waiting;
    if(!waiting){
       var pose=new Rect(690,126+(int)(4*Math.Sin(time*1.1)),1230,692);
       if(room)sb.Draw(a._If[choice-1]._VS,pose,X.White);
       else{
          double t=Math.Abs(time)*.22;int first=(int)t%4;
          sb.Draw(a._If[first]._VS,pose,X.White);
          float fade=TitleFade((float)(t-Math.Floor(t)));
          if(fade>0)sb.Draw(a._If[(first+1)%4]._VS,pose,X.White*fade);
       }
    }
    
    sb.Draw(a._9s._VS,new Rect(0,676,1920,404),X.White);
    for(int i=0;i<32;i++){
       float t=(float)(time*.38+i*4.37);
       int x=(int)((i*199+time*13+50*Math.Sin(t))%2000+2000)%2000-40;
       int y=(int)((i*89-time*16+27*Math.Cos(t))%1180+1180)%1180-50;
       int size=2+i%4;sb.Draw(glint,new Rect(x,y,size,size),null,new X(255,218,114)*(.32f+(float)Math.Sin(t)*.27f),.785f,Microsoft.Xna.Framework.Vector2.Zero,SpriteEffects.None,0);
    }
    if(page==Screen.Entry&&!waiting&&a._39!=null){
       
       sb.Draw(a._vc,new Rect(117,(int)((385+75*entry+16)*1.5f),500,32),new Rect(0,619,448,39),X.White);
    }
    sb.Draw(overlay,whole,X.White);
    if(!room&&!waiting)sb.Draw(a._NHA._VS,new Rect(62,16,790,336),X.White);
 }
}
