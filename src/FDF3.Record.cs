using System;
using System.IO;
using THMHJ;
public static partial class Night{
 static string tape{get{return Environment.GetEnvironmentVariable("NIGHT_TAPE");}}
 static BinaryReader input;
 static BinaryWriter output;
 static bool replay,selected;

 static Link Connect(){
    if(!string.IsNullOrEmpty(id))return new Link(id,false);
    if(string.IsNullOrEmpty(tape))return null;
    input=new BinaryReader(File.OpenRead(tape));
    if(input.ReadInt32()!=0x3246444e)throw new InvalidDataException("录像版本不匹配");
    var m=new Link(Guid.NewGuid().ToString("N"),true);
    int n=input.ReadInt32();m.Init(1,n,1,input.ReadInt32());m.Running=input.ReadInt32();m.Hp=input.ReadInt32();
    if(m.Hp<1||m.Hp>4)throw new InvalidDataException();
    if(!Link.ValidTeam(m.Running,n))throw new InvalidDataException("录像机体或型号无效");
    m.Mask=5;
    int length=input.ReadByte();if(length>=128)length=(length&127)+(input.ReadByte()<<7);
    if(length<1||length>320)throw new InvalidDataException("录像选关信息长度错误");
    m.Choice=System.Text.Encoding.ASCII.GetString(input.ReadBytes(length));replay=true;return m;
 }
 static void Record(long word,int check){
    if(replay||noSave)return;
    try{
       if(output==null){
          Directory.CreateDirectory(@"..\Replays");
          var f=Path.Combine(@"..\Replays",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+count+"P.nfr");
          output=new BinaryWriter(new FileStream(f,FileMode.CreateNew,FileAccess.Write,FileShare.Read));
          output.Write(0x3246444e);output.Write(count);output.Write(net.Seed);output.Write(net.Running);output.Write(net.Hp);
          output.Write(net.Choice);
          AppDomain.CurrentDomain.ProcessExit+=delegate{try{output.Close();}catch{}};
       }
       output.Write(word);output.Write(check);if((frame%60)==0)output.Flush();
    }catch(IOException){noSave=true;}catch(UnauthorizedAccessException){noSave=true;}
 }
 static bool noSave;
 static string Choice(){
    return string.Join("|",new object[]{_tcA._CE,(int)_tcA._8eA,(int)_tcA._xbA,_tcA._Gf,(int)_tcA._u3,(int)_tcA._p4,
       _tcA._FAA,_tcA._PBA?1:0,_tcA._DT?1:0,_tcA._UN?1:0,_tcA._AR?1:0,_tcA._OW?1:0,_tcA._z1?1:0,_tcA._6f?1:0,_tcA._fu?1:0,_tcA._LiA?1:0});
 }
 static bool Page(string p){
    return System.Text.RegularExpressions.Regex.IsMatch(p,@"\A(GAME|PRACTICE [1-9]|SPELLPRACTICE [1-9][0-9]{1,4})\z");
 }
 public static void Selected(_tcA g){
    if(net==null||selected||replay||!net.Host||g._Eh==null||!g._Eh._8r)return;
    if(_tcA._SCA||!Page(_tcA._CE)){Fail("组队仅支持故事、关卡练习或符卡练习。");return;}
    Setup();net.Choice=Choice();selected=true;
 }
 static bool Apply(_c8 m){
    var a=net.Choice.Split('|');int[] x=new int[a.Length];
    if(a.Length!=16||!Page(a[0]))return false;
    for(int i=1;i<a.Length;i++)if(!int.TryParse(a[i],out x[i])||x[i]<-1||x[i]>9999)return false;
    for(int i=7;i<16;i++)if(x[i]!=0&&x[i]!=1)return false;
    if(x[1]<1||x[1]>7||(x[2]!=1&&x[2]!=3&&x[2]!=5)||x[3]<1||x[3]>3||
      (x[4]!=0&&x[4]!=100&&x[4]!=200)||x[5]<0||x[5]>1)return false;
    _tcA._CE=a[0];_tcA._8eA=(Difficulty)x[1];_tcA._xbA=(_X6)x[2];_tcA._Gf=x[3];_tcA._u3=(_oz)x[4];
    _tcA._p4=(EquipType)x[5];_tcA._FAA=x[6];_tcA._PBA=x[7]==1;_tcA._DT=x[8]==1;_tcA._UN=x[9]==1;
    _tcA._AR=x[10]==1;_tcA._OW=x[11]==1;_tcA._z1=x[12]==1;_tcA._6f=x[13]==1;_tcA._fu=x[14]==1;_tcA._LiA=x[15]==1;
    Setup();m._FX=null;m._8r=true;_DAA._Tt=0;selected=true;return true;
 }
 static int loading;static bool waiting;
 public static bool Start(_c8 m){
   if(inLobby){
      if(!menuVisible){
         menuVisible=true;game.Window.Title=title+"    |    月下共斗";
         previous=KeyboardSample();
      }
      if(m._Nr=="OP"&&m._r3<41)return true;
      if(!LobbyTick(m))return false;
      ready=10;shown=false;
   }
   if(net==null)return true;
   if(stage!=null){game.Exit();return false;}
   if(!replay&&(net.Error!=0||unchecked((uint)(Environment.TickCount-net.Alive))>20000)){Fail("连接已关闭");return false;}
   if(++ready<10)return true;
   if(net.Mask==5){
      if(net.Host&&!replay)return true;
      if(net.Choice==""){
        if(++loading==1)game.Window.Title=title+"    |    等待房主选关";
        if(loading<180){waiting=true;return true;}return false;
      }
      if(waiting)DropMenu();waiting=false;if(!Apply(m))Fail("选关信息不匹配");
      return false;
   }
   _tcA._8eA=(Difficulty)net.Mask;_tcA._xbA=_X6.SINGLE;Setup();
   m._FX=null;_tcA._CE="GAME";_tcA._Gf=1;m._8r=true;_DAA._Tt=0;
   selected=true;net.Choice=Choice();return false;
 }
 public static void BossHealth(_L6 card){
    if(net==null||net.Hp<2||net.Hp>4||card._x4<=1||card._x4>int.MaxValue/net.Hp)return;
    card._x4*=net.Hp;card._MB=card._x4;
 }
}
