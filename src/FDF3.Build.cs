using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Build{
 static ModuleDefinition game,mod;
 static MethodDefinition M(int id){return (MethodDefinition)game.LookupToken(new MetadataToken(TokenType.Method,(uint)id));}
 static MethodReference H(string name){return game.ImportReference(mod.GetType("Night").Methods.Single(m=>m.Name==name));}
 static void Swap(int id,int offset,string name){
    var i=M(id).Body.Instructions.Single(x=>x.Offset==offset);
    if(i.OpCode!=OpCodes.Call&&i.OpCode!=OpCodes.Callvirt)throw new InvalidDataException(name);
    i.OpCode=OpCodes.Call;i.Operand=H(name);
 }
 static void Before(int id,int offset,string hook,int args,int kind){
    var m=M(id);var il=m.Body.GetILProcessor();
    var start=m.Body.Instructions.Single(i=>i.Offset==offset);
    var entry=il.Create(OpCodes.Nop);
    foreach(var i in m.Body.Instructions)if(i.Operand==start)i.Operand=entry;
    il.InsertBefore(start,entry);
    for(int k=0;k<args;k++)il.InsertBefore(start,k==0?il.Create(OpCodes.Ldarg_0):il.Create(OpCodes.Ldarg_1));
    il.InsertBefore(start,il.Create(OpCodes.Call,H(hook)));
    if(kind==1){
        il.InsertBefore(start,il.Create(OpCodes.Brtrue,start));
        il.InsertBefore(start,il.Create(OpCodes.Ret));
    }else if(kind==2){
        il.InsertBefore(start,il.Create(OpCodes.Brfalse,start));
        il.InsertBefore(start,il.Create(OpCodes.Ldarg_0));
        if(id==1672)il.InsertBefore(start,il.Create(OpCodes.Ldarg_1));
        il.InsertBefore(start,il.Create(OpCodes.Call,H(id==1671?"Down":id==1675?"Pressed":id==1677?"Released":"Repeat")));
        il.InsertBefore(start,il.Create(OpCodes.Ret));
    }
 }
 static void Skip(int method,int from,int to){
    foreach(var i in M(method).Body.Instructions.Where(x=>x.Offset>=from&&x.Offset<to)){
       i.OpCode=OpCodes.Nop;i.Operand=null;
    }
 }
 static void LocalServices(){
   Skip(1731,0x20,0x55);
   Skip(1740,0,0x19);
   var lang=M(1730).Body.Instructions[0];lang.OpCode=OpCodes.Ldstr;lang.Operand="schinese";
   foreach(int id in new[]{90,91,92,93}){
     var method=M(id);var parent=id==90?(MethodReference)method.Body.Instructions.Single(i=>i.Offset==0xe).Operand:null;
     method.Body=new MethodBody(method);var il=method.Body.GetILProcessor();
     if(parent!=null){il.Emit(OpCodes.Ldarg_0);il.Emit(OpCodes.Call,parent);}
     else il.Emit(OpCodes.Ldc_I4_0);
     il.Emit(OpCodes.Ret);
   }
 }
 static void Watch(int id,int offset,string hook,bool circle){
    var method=M(id);var il=method.Body.GetILProcessor();
    var start=method.Body.Instructions.Single(i=>i.Offset==offset);
    var first=il.Create(OpCodes.Ldarg_0);
    foreach(var op in method.Body.Instructions)if(op.Operand==start)op.Operand=first;
    il.InsertBefore(start,first);
    il.InsertBefore(start,il.Create(OpCodes.Ldarg_2));
    if(circle)il.InsertBefore(start,il.Create(OpCodes.Ldloc_2));
    il.InsertBefore(start,il.Create(circle?OpCodes.Ldloc_3:OpCodes.Ldloc_2));
    il.InsertBefore(start,circle?il.Create(OpCodes.Ldloc,method.Body.Variables[4]):il.Create(OpCodes.Ldloc_3));
    il.InsertBefore(start,il.Create(OpCodes.Call,H(hook)));
 }
 static bool PrepareInput(){
    if(!File.Exists(@"..\Dodge.enabled")||!File.Exists(@"..\NightRuntime.dll"))return false;
    try{
       using(var input=ModuleDefinition.ReadModule(@"..\NightRuntime.dll")){
          var type=input.GetType("Night");
          if(type==null||!type.Methods.Any(x=>x.Name=="Assisted"))
             throw new IOException("请更新可选输入模块。");
          input.Assembly.Name.Name="NightInput";input.Name="NightInput.dll";
          input.Write("NightInput.dll");
       }
       return true;
    }catch(Exception error){File.WriteAllText(@"..\input-error.log",error.Message);return false;}
 }
 static void PartyView(){
    if(!mod.GetType("Night").Methods.Any(x=>x.Name=="TeamPanel"))return;
    Before(748,0x1fc,"FadeIn",1,0);
    var m=M(755);var il=m.Body.GetILProcessor();
    var begin=m.Body.Instructions.Single(x=>x.Offset==0xc7f);
    var done=m.Body.Instructions.Single(x=>x.Offset==0x107f);
    il.InsertBefore(begin,il.Create(OpCodes.Ldarg_0));
    il.InsertBefore(begin,il.Create(OpCodes.Ldarg_1));
    il.InsertBefore(begin,il.Create(OpCodes.Ldloc,m.Body.Variables[5]));
    il.InsertBefore(begin,il.Create(OpCodes.Call,H("TeamPanel")));
    il.InsertBefore(begin,il.Create(OpCodes.Brtrue,done));
 }
 static void Lanterns(){
   if(!mod.GetType("Night").Methods.Any(x=>x.Name=="LanternTick"))return;
   Swap(748,0x284c,"LanternTick");Swap(748,0x286d,"PartnerTick");
   Swap(1343,0x2e1,"Partners");
   Swap(755,0x1df,"LanternHud");Swap(755,0x574,"LanternHud");
   Before(944,0x58,"PartnerSkin",0,0);Before(945,0x2e,"PartnerSkin",0,0);
   Swap(724,0xc3,"ResetLamps");Swap(724,0xda,"ResetLamps");
   Swap(1336,0x12a,"ResetLamps");Swap(1336,0x148,"LockLamps");Swap(1336,0x166,"UnlockLamps");
   Swap(1336,0x695,"ScriptProtect");Swap(1336,0x6c1,"EndProtect");Swap(1336,0x30e2,"ScriptPartner");
   Swap(373,0x7cf,"UnlockLamps");Swap(1338,0x902,"StageBonus");
   Swap(1338,0xe5c,"EndLamps");Swap(1338,0xe6b,"LockLamps");
   Swap(1338,0x13a8,"UnlockLamps");Swap(1338,0x13e7,"ClampEnergy");
   Swap(1001,0x1010,"CardLock");Swap(1001,0x12f8,"UnlockLamps");
   Swap(1179,0x7c,"LockLamps");Swap(1181,0x4f,"LockLamps");
   Swap(1181,0x1516,"UnlockLamps");Swap(1181,0x157e,"UnlockLamps");
   foreach(int at in new[]{0xa3b,0xcc2,0xfa3})Swap(341,at,"BeamGuard");
   foreach(int at in new[]{0xa44,0xccb,0xfaf})Swap(341,at,"BeamRespawn");
   Before(341,0xab2,"GrazeBeam",1,0);Before(341,0xd39,"GrazeLong",1,0);
   Before(341,0x1045,"GrazeBeam",1,0);
   var m=M(337);var il=m.Body.GetILProcessor();var atShot=m.Body.Instructions.Single(x=>x.Offset==0x175d);
   var first=il.Create(OpCodes.Ldarg_0);
   foreach(var op in m.Body.Instructions)if(op.Operand==atShot)op.Operand=first;
   il.InsertBefore(atShot,first);il.InsertBefore(atShot,il.Create(OpCodes.Ldloc_3));
   il.InsertBefore(atShot,il.Create(OpCodes.Ldloc,m.Body.Variables[4]));
   il.InsertBefore(atShot,il.Create(OpCodes.Call,H("GrazeShot")));
 }
 static void Patch(){
   Lanterns();
   PartyView();
   Before(1741,0x19,"Selected",1,0);
   Before(995,0x5e,"BossHealth",1,0);
   Swap(1282,0x47,"Collect");
   Swap(241,0xc9,"Slow");
   Before(241,0,"Visible",1,1);
   Before(755,0x242,"Top",2,0);
   Before(755,0x5d7,"Top",2,0);
   Swap(234,0x10b6,"Over");Swap(234,0x1569,"Over");
   Before(1742,0x164,"Hud",1,0);
   
   Before(1812,0x104,"Start",1,1);var il=M(337).Body.GetILProcessor();
   var at=M(337).Body.Instructions.Single(i=>i.Offset==0x1534);
   foreach(var inst in new[]{il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldloc_2),il.Create(OpCodes.Ldloc_3),il.Create(OpCodes.Ldloc,M(337).Body.Variables[4]),il.Create(OpCodes.Call,H("Circle"))})il.InsertBefore(at,inst);
   Swap(748,0x8ed,"Active");
   var overlay=M(748).Body.Instructions.Single(i=>i.Offset==0x8f9);
   overlay.OpCode=OpCodes.Call;overlay.Operand=H("Overlay");Swap(1338,0x9c9,"Motion");
   Swap(234,0x281,"DirectionPress");
   Before(748,0x122,"Gate",1,1);
   Before(1740,0,"Reset",1,0);
   foreach(var j in new[]{1671,1672,1675,1677})Before(j,0,"Override",0,2);
   // The native retry counter and stock assignment are complete here.
   var resume=M(748).Body.Instructions.Single(i=>i.Offset==0x1c73);
   if(resume.Previous.OpCode!=OpCodes.Stfld||((FieldReference)resume.Previous.Operand).Name!="_rA")
       throw new InvalidDataException("Continue");
   Before(748,0x1c73,"ContinueTeam",1,0);
   Swap(748,0x27f5,"Tick");Swap(748,0xabb,"Focus");
   Swap(1338,0x37,"Seed");
   Swap(1338,0x1e,"Spawn");
   Swap(1343,0x34c,"Draw");Swap(1343,0x2b3,"DrawA");Swap(1343,0x2c6,"DrawB");
   Swap(755,0x17f,"DrawC");Swap(755,0x50c,"DrawC");
   Swap(337,0x1670,"Bullet");
   foreach(var op in M(337).Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldfld&&((FieldReference)x.Operand).Name.StartsWith("shootFactorFor")).ToArray()){
     var next=op.Next;
     il.InsertBefore(next,il.Create(OpCodes.Ldarg_2));
     il.InsertBefore(next,il.Create(OpCodes.Call,H("PowerFactor")));
   }
   Before(1258,0,"Special",2,0);
   Before(1118,0,"Enemy",2,0);Before(1209,0,"Boss",2,0);
   if(PrepareInput()){
      Console.WriteLine("INPUT_READY");
      Watch(337,0x1bde,"InputShot",true);
      Watch(341,0x1193,"InputBeam",false);
   }
   Before(714,0,"Setup",0,0);
   Swap(341,0x1010,"Curve");Swap(341,0xa73,"Line");Swap(341,0xcfa,"Line");
   foreach(var t in game.GetTypes())foreach(var m in t.Methods.Where(x=>x.HasBody)){
      foreach(var i in m.Body.Instructions){
        if(i.OpCode.OperandType==OperandType.ShortInlineBrTarget)
          i.OpCode=(OpCode)typeof(OpCodes).GetField(i.OpCode.Code.ToString().Replace("_S","")).GetValue(null);
      }
   }
 }
 static int Main(string[] a){
   using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes("THMHJ.exe"))).Replace("-","")!="0FE41441A4C4AD131C450683C3FE7DEAB65CDBC91387F9D5F57366827E00F94D")
     throw new IOException("永夜游戏版本不同，请使用匹配的 Mod。");
   using(game=ModuleDefinition.ReadModule("THMHJ.exe")){
     foreach(var t in game.GetTypes()){
       if(t.Name=="<Module>")continue;
       if(t.IsNested)t.IsNestedPublic=true;else t.IsPublic=true;
       foreach(var f in t.Fields)f.IsPublic=true;
       foreach(var m in t.Methods)if(!m.IsVirtual&&!m.IsRuntimeSpecialName||m.Name==".ctor")m.IsPublic=true;
     }
     bool local=a.Length==1&&a[0]=="local";if(a.Length!=0&&!local){game.Write(a[0]);return 0;} if(local)LocalServices();
     using(mod=ModuleDefinition.ReadModule("NightRuntime.dll")){
       Patch();game.Write(local?"NightLocal.exe":"NightGame.exe");
     }
     File.Copy("THMHJ.exe.config",local?"NightLocal.exe.config":"NightGame.exe.config",true);
   }
   return 0;
 }
}
