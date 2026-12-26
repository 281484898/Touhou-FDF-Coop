using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using Microsoft.Xna.Framework.Graphics;
using C=System.Drawing.Color;
using X=Microsoft.Xna.Framework.Color;
using Rect=Microsoft.Xna.Framework.Rectangle;
using G=THMHJ.Main;
public static partial class Pair {
    static Texture2D sheet;
    static string signature="";
    static C ice=C.FromArgb(255,211,150),pink=C.FromArgb(255,154,184),pearl=C.FromArgb(250,243,240),
        dim=C.FromArgb(176,179,210),gold=C.FromArgb(247,209,148);
    static C Tint(int i){var c=colors[i];return C.FromArgb(c.R,c.G,c.B);}
    static void Paint(Graphics g){
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        string hint="",footer="";
        if(page==0){
            string[] options={"同 屏 多 人","创建好友房","输入房间号"};
            string[] hints={"左右键选择同屏人数，支持 2 至 4 人","房主可邀请最多 3 位 Steam 好友","加入好友的房间"};
            for(int i=0;i<3;i++){
                bool on=cursor==i;
                int x=316-19*i,y=158+i*58;
                if(on){
                    using(var glow=new SolidBrush(C.FromArgb(94,227,38,75)))
                    using(var f=new Font("KaiTi",32,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(var fmt=new StringFormat()){
                        fmt.Alignment=StringAlignment.Center;
                        for(int dx=-4;dx<=4;dx+=2)for(int dy=-4;dy<=4;dy+=2)
                            g.DrawString(options[i],f,glow,new RectangleF(x+dx,y+dy,290,56),fmt);
                    }
                }
                Ink(g,options[i],x,y+(on?0:4),on?32:26,on?C.White:C.FromArgb(224,217,229),290);
            }
            Ink(g,cursor==0?"同屏人数  ‹ "+localCount+" 人 ›":"联机缓冲  ‹ "+delay+" 帧 ›",254,350,19,ice,332);
            hint=hints[cursor];
            footer="↑ ↓ 选择    ← → 调整    Z / Enter 确定    Esc 退出";
        }else if(page==1 || page==2){
            Ink(g,page==1?"输入好友房间号":"连接 Steam 好友房",0,184,29,pearl,640);
            Ink(g,page==2?"请稍候…":code.Length>0?code:showPad?"按 X 粘贴房间号":"按 V 粘贴房间号",0,246,27,ice,640);
            hint=page==1?"仅限同版本的 Steam 好友房间":"";
            footer=page==1?"数字键输入    Backspace 删除    Enter 加入    X 返回":"X 取消";
        }else{
            Ink(g,BossLabel+((link==null||role==1)?"   ↑ ↓":""),4,23,17,gold,214);
            Ink(g,link==null?"同屏 "+count+" 人":("房间 "+link.Room+(showPad?"   Y 复制":"   C 复制")),222,23,17,pearl,411);
            int ping=link==null?0:link.Latency;
            if(link!=null){
                string controlsHint=role!=1?"":showPad?"    LB/RB 调整   X 采用":"    PgDn/PgUp 调整   V 采用";
                Ink(g,"缓冲 "+link.BufferFrames+" 帧    "+RoomMeter.Suggest(ping,count)+controlsHint,4,378,16,ice,632);
            }
            string[] controls={showPad?"← → / A":"← → / Z","A D / J","F H / R","小键盘 4 6 / 1"};
            int total=Math.Max(count,2),w=640/total;
            for(int i=0;i<total;i++){
                bool present=i<count,ready=crew[i].ready;
                string status=!present?"等待加入":ready?"已就绪":link!=null&&role==i+1?"自己":"选择中";
                Ink(g,(i+1)+"P "+status,w*i,61,total>2?17:20,ready?gold:Tint(i),w);
                if(present&&link!=null&&i>0)Ink(g,RoomMeter.Player(ping,i),w*i,42,15,ice,w);
                if(!present)Ink(g,"等待好友入场",w*i,211,22,pearl,w);
                if(link==null)Ink(g,controls[i],w*i,375,16,Tint(i),w);
            }
            hint=link==null?"可选择相同机体，确认后出击":name;
            footer=link==null?"Enter 一起出击     X 返回":
                role==1?"← → 选机     全员就绪后按 Z 出击     X 离开房间":"← → 选机     Z 就绪     X 离开房间";
        }
        if(showPad){
            if(page==0)footer="↑ ↓ 选择    ← → 调整    A 确定    B 退出";
            else if(page==1){hint="↑ ↓ 选数字   [ "+number+" ]   → 输入   ← 删除";footer="X 粘贴    A 加入    B 返回";}
            else if(page==2)footer="B 取消";
            else if(link==null)footer="A 就绪    Start 一起出击    B 返回";
            else if(role==1)footer="← → 选机    ↑ ↓ 血量    A 出击    B 离开";
            else footer=locked?"已就绪    B 取消就绪":"← → 选机    A 就绪    B 离开";
        }else if(page==3&&locked)footer="已就绪    X 取消就绪";
        using(var fade=new LinearGradientBrush(new Point(0,393),new Point(0,484),C.FromArgb(0,9,9,33),C.FromArgb(226,9,9,33)))
            g.FillRectangle(fade,0,393,640,87);
        Ink(g,notice!=""?notice:hint,8,410,17,notice!=""?gold:pearl,624);
        Ink(g,footer,6,448,16,pearl,628);
    }
    static void Arrow(SpriteBatch sb,Texture2D t,int x,int y,bool left){
        sb.Draw(t,new Rect(x,y,21,34),null,X.White,0,Microsoft.Xna.Framework.Vector2.Zero,
            left?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    static Rect[] cuts=new Rect[4];
    static Rect Crop(Texture2D texture,int id){
        if(cuts[id].Width>0)return cuts[id];
        int w=texture.Width,h=texture.Height,l=w,r=0,t=h,b=0;
        var data=new X[w*h];texture.GetData(data);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(data[y*w+x].A>42){
            l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
        }
        return cuts[id]=r>l && b>t?new Rect(l,t,r-l+1,b-t+1):texture.Bounds;
    }
    static void Backdrop(SpriteBatch sb,G m){
        var e=m.entrance;
        sb.Draw(e.blackground,new Rect(0,0,640,480),X.White);
        int pulse=(int)(3*Math.Sin(Environment.TickCount*.007));
        if(page!=3){
            var logo=e.logo;float k=Math.Min(386f/logo.Width,154f/logo.Height);
            sb.Draw(logo,new Rect(15,8,(int)(logo.Width*k),(int)(logo.Height*k)),X.White);
            if(page==0)Arrow(sb,e.crapwise.Texture,202+114-19*cursor+pulse,161+58*cursor,false);
            return;
        }
        
        int span=640/Math.Max(2,count);
        for(int i=0;i<count;i++){
            int who=crew[i].pick;
            var t=e.character[who-1].Texture;
            int x=span*i+span/2;
            Rect cut=Crop(t,who-1);
            float k=Math.Min((span-11f)/cut.Width,201f/cut.Height);
            int w=(int)(k*cut.Width),h=(int)(k*cut.Height);
            sb.Draw(t,new Rect(x-w/2,197-h/2,w,h),cut,X.White);
            int titleWidth=Math.Min(span-6,202);
            var info=e.cinfo.Texture;
            int col=info.Width/4;
            sb.Draw(info,new Rect(x-titleWidth/2,303,titleWidth,Math.Min(65,128*titleWidth/col)),
                    new Rect((who-1)*col+26,161,col-26,128),X.White);
            if((link==null||role==i+1)&&!crew[i].ready){
                Arrow(sb,e.crapwise.Texture,i*span+2-pulse,165,true);
                Arrow(sb,e.crapwise.Texture,(i+1)*span-23+pulse,165,false);
            }
        }
    }
    static Texture2D labels;
    static void Stars(SpriteBatch sb,Texture2D icons,int x,int y,int stock,bool life,float alpha){
        int count=(stock+4)/5;
        int dx=count>5?Math.Max(5,49/(count-1)):12;
        var tint=life?new X(1f,.6f,1f,alpha):new X(0f,.9f,.4f,alpha);
        for(int j=0;j<count;j++){
            int part=Math.Min(5,stock-5*j);
            sb.Draw(icons,new Rect(x+j*dx,y,10,17),new Rect(10*(part-1),0,10,17),part==5?tint:new X(1f,1f,1f,alpha));
        }
    }
    static void StockColumn(SpriteBatch sb,int x,int life,int bomb,int power,bool down,int id,float alpha){
        power*=2;var r=app.game.gr;
        var ink=new X(1f,1f,1f,alpha);
        sb.Draw(labels,new Rect(x,79,65,15),new Rect(0,id*16,65,15),ink);
        Stars(sb,r.numlogo,x,94,life,true,alpha);
        if(down)sb.Draw(labels,new Rect(x,115,65,20),new Rect(0,64,65,20),ink);
        else Stars(sb,r.numlogo,x,116,bomb,false,alpha);
        for(int i=0;i<4;i++){
            int digit=i==0?power/100:i==1?10:i==2?(power/10)%10:power%10;
            sb.Draw(r.number,new Rect(x+5+i*12,150,12,16),new Rect(digit*12,0,12,16),ink);
        }
    }
    public static bool Hud(SpriteBatch sb){
        if(!Active)return false;
        var g=app.game;
        if(labels==null||labels.IsDisposed||labels.GraphicsDevice!=sb.GraphicsDevice){
            using(var bmp=new Bitmap(65,84))using(var gr=Graphics.FromImage(bmp))using(var mem=new MemoryStream()){
                gr.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                for(int i=0;i<4;i++)Ink(gr,(i+1)+"P",0,16*i-1,13,Tint(i),65);
                Ink(gr,"待复活",0,64,15,gold,65);
                bmp.Save(mem,System.Drawing.Imaging.ImageFormat.Png);mem.Position=0;
                labels=Texture2D.FromStream(sb.GraphicsDevice,mem);
            }
        }
        float alpha=MathHelperClamp(g.gr.ui.color.a);
        for(int i=0;i<count;i++){
            var p=crew[i];int x=492+(i%2)*72;
            int life=i==0?g.Life:p.life,bomb=i==0?g.Bomb:p.bomb,power=i==0?g.Point:p.power;
            if(count==2)StockColumn(sb,x,life,bomb,power,p.down,i,alpha);
            else{
                int dy=i/2*14;var ink=new X(1f,1f,1f,alpha);
                for(int row=0;row<3;row++){
                    int y=(row==0?86:row==1?113:141)+dy;
                    sb.Draw(labels,new Rect(x-2,y-1,22,15),new Rect(22,16*i,22,15),ink);
                    if(row==2){power*=2;
                        for(int j=0;j<4;j++){
                            int digit=j==0?power/100:j==1?10:j==2?(power/10)%10:power%10;
                            sb.Draw(g.gr.number,new Rect(x+21+j*11,y,11,14),new Rect(digit*12,0,12,16),ink);
                        }
                    }else if(p.down&&row==1)sb.Draw(labels,new Rect(x+19,y,49,14),new Rect(0,64,65,20),ink);
                    else{
                        int stock=row==0?life:bomb;
                        int dx=Math.Min(10,39/Math.Max(1,(stock-1)/5));
                        for(int j=0;j*5<stock;j++){
                            int a=Math.Min(5,stock-j*5);
                            sb.Draw(g.gr.numlogo,new Rect(x+20+dx*j,y,9,14),new Rect((a-1)*10,0,10,17),
                                a<5?ink:row==0?new X(1f,.6f,1f,alpha):new X(0f,.9f,.4f,alpha));
                        }
                    }
                }
            }
        }
        return true;
    }
    static float MathHelperClamp(float a){return Math.Max(0f,Math.Min(1f,a));}
    static void Ink(Graphics g,string text,int x,int y,int size,C color,int w){
        using(var font=new Font("KaiTi",size,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var format=new StringFormat()){
            format.Alignment=StringAlignment.Center;format.FormatFlags=StringFormatFlags.NoWrap;format.Trimming=StringTrimming.EllipsisCharacter;
            using(var outline=new SolidBrush(C.FromArgb(220,12,8,38)))
            using(var brush=new SolidBrush(color)){
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                    if(dx!=0||dy!=0)g.DrawString(text,font,outline,new RectangleF(x+dx,y+dy,w,size*2),format);
                g.DrawString(text,font,brush,new RectangleF(x,y,w,size*2),format);
            }
        }
    }
    public static void Overlay(G m) {
        if(started){
            if(foreground&&badge!=null)try{badge(m);}catch(Exception ex){DisableAssist(ex);}
            
            return;
        }
        if(m.entrance==null || (m.entrance.thread!=null&&m.entrance.thread.IsAlive))return;
        var sb=m.spriteBatch;
        string sig=String.Join("/",page,cursor,showPad,number,locked,code,name,notice,hpUnits,delay,localCount,count,role,link==null?0:link.Room,link==null?0:link.Latency,link==null?0:link.BufferFrames);
        foreach(var p in crew)sig+="/"+p.pick+(p.ready?"Y":"N");
        if(sig!=signature || sheet==null || sheet.IsDisposed || sheet.GraphicsDevice!=sb.GraphicsDevice){
            if(sheet!=null)sheet.Dispose();
            using(var bmp=new Bitmap(640,480))using(var g=Graphics.FromImage(bmp))using(var mem=new MemoryStream()){
                Paint(g);
                bmp.Save(mem,System.Drawing.Imaging.ImageFormat.Png);
                mem.Position=0;sheet=Texture2D.FromStream(sb.GraphicsDevice,mem);
            }
            signature=sig;
        }
        if(!sb.IsBegan)sb.Begin();
        Backdrop(sb,m);
        sb.Draw(sheet,new Rect(0,0,640,480),X.White);
    }
    public static void Preview() {
        if(probe=="spawn"&&G.Screen!=null&&(spawnTicks==52 || spawnTicks==24 || spawnTicks==135)){
            using(var file=File.Create(Path.Combine(root,"FestivalPair",(count==4?"view4-":count==3?"view3-":"view2-")+spawnTicks+".png")))G.Screen.SaveAsPng(file,640,480);
        }
        if(probe==null || G.Screen==null || (demoTicks!=9 && demoTicks!=28))return;
        using(var s=File.Create(Path.Combine(root,"FestivalPair",(count==4?"quadMenu":count==3?"threeMenu":"menu")+demoTicks+".png")))G.Screen.SaveAsPng(s,640,480);
    }
}
