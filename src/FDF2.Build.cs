using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class PairBuild {
    static ModuleDefinition g,plugin;
    static TypeDefinition T(string name){return g.GetType("THMHJ."+name);}
    static MethodDefinition M(string t,string name){return T(t).Methods.Single(m=>m.Name==name);}
    static MethodReference H(string hook){return g.ImportReference(plugin.GetType("Pair").Methods.Single(m=>m.Name==hook));}
    static bool Calls(Instruction i,string type,string name){
        var f=i.Operand as MethodReference;
        return f!=null && f.DeclaringType.Name==type && f.Name==name;
    }
    static void Redirect(MethodDefinition m,string type,string method,string newName) {
        var call=m.Body.Instructions.Single(i=>Calls(i,type,method));
        call.OpCode=OpCodes.Call; call.Operand=H(newName);
    }
    static void ExtendTypes(){
        var practice=T("SPELLPRACTICE");practice.IsPublic=true;
        foreach(var field in practice.Fields)field.IsPublic=true;
        T("Entrance").Fields.Single(x=>x.Name=="SPELLPRACTICE").IsPublic=true;
        M("SPELLPRACTICE","IsSpellOpened").IsPublic=true;
        var list=M("SPELLPRACTICE","LoadSpellCardList");list.IsPublic=true;
        // Release the reader after every list lookup, also during the host snapshot.
        if(!list.Body.Instructions.Any(x=>Calls(x,"TextReader","Close")||Calls(x,"StreamReader","Close"))){
            if(list.Body.Variables[0].VariableType.FullName!="System.IO.StreamReader")throw new Exception("Unexpected practice reader");
            var il=list.Body.GetILProcessor();var ret=list.Body.Instructions.Last();
            il.InsertBefore(ret,il.Create(OpCodes.Ldloc_0));
            il.InsertBefore(ret,il.Create(OpCodes.Callvirt,g.ImportReference(typeof(System.IO.TextReader).GetMethod("Close"))));
        }
        // Each recycled hitbox starts with an empty bitset for secondary pilots.
        foreach(string name in new[]{"Barrage","Grazebox"}){
            var type=T(name);
            var mask=new FieldDefinition("PairGrazes",FieldAttributes.Public,g.TypeSystem.Int32);
            type.Fields.Add(mask);
            var get=M(name,"Get");var il=get.Body.GetILProcessor();
            var write=get.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && ((FieldReference)i.Operand).Name=="grazed");
            if(write.Previous.OpCode!=OpCodes.Ldc_I4_0||write.Previous.Previous.OpCode!=OpCodes.Ldloc_0)throw new Exception("Unexpected pool reset");
            var a=il.Create(OpCodes.Ldloc_0);var b=il.Create(OpCodes.Ldc_I4_0);
            il.InsertAfter(write,a);il.InsertAfter(a,b);il.InsertAfter(b,il.Create(OpCodes.Stfld,mask));
        }
        M("Barrage","Graze").IsPublic=true;
        var equipment=T("Equipment");equipment.IsPublic=true;
        equipment.Fields.Add(new FieldDefinition("PairCharge",FieldAttributes.Public,T("CrazyStorm")));
        T("Character").Fields.Single(f=>f.Name=="equip").IsPublic=true;
    }
    static void SplitCharacters(){
        var ctor=M("BossCard",".ctor");
        var health=ctor.Body.Instructions.Single(x=>x.OpCode==OpCodes.Stfld&&((FieldReference)x.Operand).Name=="maxhp");
        var ci=ctor.Body.GetILProcessor();
        ci.InsertBefore(health,ci.Create(OpCodes.Call,H("ScaleBoss")));
        // Card statistics belong to the chosen lead even when a guest shot ends a phase.
        foreach(string method in new[]{"AddClearRecord","AddSCRecord"})
            foreach(var x in M("BossCard",method).Body.Instructions)
                if(x.OpCode==OpCodes.Ldsfld&&((FieldReference)x.Operand).Name=="Character"&&((FieldReference)x.Operand).DeclaringType.Name=="Main"){
                    x.OpCode=OpCodes.Call;x.Operand=H("RecordCharacter");
                }
        var em=M("Equipment","EM_BLAST");var il=em.Body.GetILProcessor();
        var find=em.Body.Instructions.Where(i=>Calls(i,"Game","FindEffect")).ToArray();
        if(find.Length!=2)throw new Exception("Unexpected Youmu charge lookup");
        foreach(var x in find){
            if((string)x.Previous.Operand!="e2")throw new Exception("Unexpected effect id");
            il.InsertBefore(x,il.Create(OpCodes.Ldarg_0));
            x.OpCode=OpCodes.Call;x.Operand=H("FindCharge");
        }
        var spawn=em.Body.Instructions.Last(x=>Calls(x,"Game","PlayEffect"));
        if(spawn.Next.OpCode!=OpCodes.Stloc_S)throw new Exception("Unexpected Youmu charge creation");
        var a=il.Create(OpCodes.Ldarg_0);il.InsertAfter(spawn,a);il.InsertAfter(a,il.Create(OpCodes.Call,H("OwnCharge")));
        // Native capture checks run in both the timer path and damage path.
        foreach(string method in new[]{".ctor","Update","DeHp"}){
            var f=M("BossCard",method);
            foreach(var x in f.Body.Instructions){
                var field=x.Operand as FieldReference;
                if(field==null||field.DeclaringType.Name!="Character")continue;
                string flag=field.Name=="bombedInBoss"?"Bomb":field.Name=="deadInBoss"?"Miss":field.Name=="breakedInBoss"?"Break":null;
                if(flag==null)continue;
                if(x.OpCode!=OpCodes.Ldfld&&x.OpCode!=OpCodes.Stfld)throw new Exception("Unexpected card flag");
                x.Operand=H((x.OpCode==OpCodes.Ldfld?"Any":"Reset")+flag);x.OpCode=OpCodes.Call;
            }
        }
    }
    static void Contacts(MethodDefinition f,bool laser,bool legacy){
        // The original skips the whole hit/graze pass when 1P is dying or invincible.
        // Move that guard to the per-player test. Leave the bullet's own guards intact.
        var il=f.Body.GetILProcessor();int hits=0,graze=0,dis=0;
        foreach(var x in f.Body.Instructions.ToArray()){
            if(Calls(x,"Character","get_Dis")){
                x.OpCode=OpCodes.Call;x.Operand=H("SkipContacts");dis++;
            }else if(Calls(x,"Barrage","Graze")){
                x.Operand=H("PrimaryGraze");graze++;
            }else if(legacy?Calls(x,"Wing","HitTest"):Calls(x,"Barrage","Judge")&&((MethodReference)x.Operand).Parameters.Count==12){
                var p=x.Previous;int guards=0;
                while(p!=null&&guards<3){
                    var field=p.Operand as FieldReference;
                    if(p.OpCode==OpCodes.Ldfld&&field.DeclaringType.Name=="Character"&&
                      (field.Name=="BWudi"||field.Name=="SWudi"||field.Name=="free")){
                        p.OpCode=OpCodes.Call;p.Operand=H("Guard_"+field.Name);guards++;
                    }
                    p=p.Previous;
                }
                if(guards!=3)throw new Exception("Unexpected collision guards");
                if(laser)il.InsertBefore(x,il.Create(OpCodes.Ldarg_2));
                x.OpCode=OpCodes.Call;x.Operand=H(laser?"Laser":"Bullet");hits++;
            }
        }
        if(hits!=2||graze!=2||dis!=(laser?2:1))throw new Exception("Unsupported collision layout "+f.Name);
    }
    static void Patch(bool portable){
        SplitCharacters();
        foreach(var method in new[]{"Draw","Update"})
            Redirect(M("SPELLPRACTICE",method),"SPELLPRACTICE","IsSpellOpened","PracticeAllowed");
        foreach(var x in M("Entrance","Update").Body.Instructions){
            var f=x.Operand as MethodReference;
            if(f==null || (f.Name!="IsExtraOpened"&&f.Name!="IsPhantasmOpened"))continue;
            x.OpCode=OpCodes.Call;
            x.Operand=H(f.DeclaringType.Name+(f.Name=="IsExtraOpened"?"Ex":"Ph")+f.Parameters.Count);
        }
        var u=M("Main","Update"); var il=u.Body.GetILProcessor();
        var step=portable?u.Body.Instructions.Single(i=>i.Offset==0xb9):u.Body.Instructions.Single(i=>Calls(i,"Wing","ReadLocal")||Calls(i,"Wing","Advance"));
        if(portable){
            if(step.OpCode!=OpCodes.Nop||step.Previous.OpCode!=OpCodes.Nop)throw new Exception("Unexpected input layout");
            step.Previous.OpCode=OpCodes.Ldarg_0;step.OpCode=OpCodes.Call;
        }
        if(portable||Calls(step,"Wing","ReadLocal")){
            var start=step.Next;
            il.InsertBefore(start,il.Create(OpCodes.Brtrue,start));
            il.InsertBefore(start,il.Create(OpCodes.Ret));
        }
        step.Operand=H("Advance");
        var draw=M("Main","Draw");
        var overlay=draw.Body.Instructions.Single(i=>Calls(i,"AchievementManager","Draw"));
        il=draw.Body.GetILProcessor();
        var load=il.Create(OpCodes.Ldarg_0);
        il.InsertAfter(overlay,load);
        il.InsertAfter(load,il.Create(OpCodes.Call,H("Overlay")));
        var shot=draw.Body.Instructions.Last(i=>Calls(i,"GraphicsDevice","SetRenderTarget"));
        il.InsertAfter(shot,il.Create(OpCodes.Call,H("Preview")));
        var cu=M("Character","Update");
        var tick=portable?cu.Body.Instructions.Single(i=>i.Offset==0x95):cu.Body.Instructions.Single(i=>Calls(i,"Wing","Tick"));
        // The new input is applied after P1 has finished updating, not mid-shot.
        for(int i=0;i<4;i++) {tick.OpCode=OpCodes.Nop;tick.Operand=null;tick=tick.Previous;}
        // Only the generated multiplayer executable changes its focus policy.
        // Input here is the simulated frame. Physical keyboard polling stays focus gated.
        foreach(var method in T("Main").Methods.Where(m=>m.Name.StartsWith("IsKey") || m.Name.StartsWith("IsInput") || m.Name=="IsPreKeyDown").Concat(new[]{M("StageManager","RecordAction")})){
            foreach(var op in method.Body.Instructions.Where(x=>Calls(x,"Game","get_IsActive")||(x.OpCode==OpCodes.Ldfld&&((FieldReference)x.Operand).Name=="steamOverlayActive")).ToArray()){
                if(op.Previous.OpCode!=OpCodes.Ldsfld)throw new Exception("Unexpected input guard "+method.Name);
                op.Previous.OpCode=OpCodes.Nop;op.Previous.Operand=null;
                op.OpCode=op.OpCode==OpCodes.Ldfld?OpCodes.Ldc_I4_0:OpCodes.Ldc_I4_1;op.Operand=null;
            }
        }
        var su=M("Game","SUpdate");
        var active=su.Body.Instructions.Single(i=>Calls(i,"Main","ApplicationIsActivated"));
        var check=active.Next.Next.Next;
        if(check.OpCode!=OpCodes.Ldfld || ((FieldReference)check.Operand).Name!="steamOverlayActive")throw new Exception("Unexpected focus guard");
        active.OpCode=OpCodes.Ldc_I4_1;active.Operand=null;
        check.Previous.OpCode=OpCodes.Nop;check.Previous.Operand=null;
        check.OpCode=OpCodes.Ldc_I4_0;check.Operand=null;
        foreach(var frame in new[]{M("Main","Update"),M("Main","EndDraw")}){
            var wait=frame.Body.Instructions.Single(i=>Calls(i,"FramePacer","WaitForNextFrame"));
            var fg=frame.Body.Instructions.Last(i=>i.Offset<wait.Offset&&Calls(i,"Game","get_IsActive"));
            if(fg.Previous.OpCode!=OpCodes.Ldarg_0)throw new Exception("Unexpected pacing guard");
            fg.Previous.OpCode=OpCodes.Nop;fg.OpCode=OpCodes.Ldc_I4_1;fg.Operand=null;
        }
        Redirect(su,"Character","Update","Both");
        // This store occurs only on accepted Continue. Pause also calls syncInit.
        var resume=su.Body.Instructions.Single(x=>x.OpCode==OpCodes.Stfld &&
            ((FieldReference)x.Operand).DeclaringType.Name=="Game" &&
            ((FieldReference)x.Operand).Name=="GameOver" && x.Previous.OpCode==OpCodes.Ldc_I4_0);
        var inject=su.Body.GetILProcessor();
        var level=inject.Create(OpCodes.Ldarg_0);
        inject.InsertAfter(resume,level);
        inject.InsertAfter(level,inject.Create(OpCodes.Call,H("ContinueTeam")));
        if(portable){
            var end=M("Character","Draw").Body.Instructions.Single(i=>i.Offset==0x6a);
            if(end.OpCode!=OpCodes.Nop||end.Previous.OpCode!=OpCodes.Nop||end.Previous.Previous.OpCode!=OpCodes.Nop)throw new Exception("Unexpected draw layout");
            end.Previous.Previous.OpCode=OpCodes.Ldarg_1;end.Previous.OpCode=OpCodes.Ldarg_3;
            end.OpCode=OpCodes.Call;end.Operand=H("SecondDraw");
        }else Redirect(M("Character","Draw"),"Wing","Draw","SecondDraw");
        var screen=M("Game","SDraw");
        il=screen.Body.GetILProcessor();
        var startHud=screen.Body.Instructions.Single(x=>x.Offset==0x7c6 && x.OpCode==OpCodes.Ldc_I4_0);
        var endHud=screen.Body.Instructions.Single(x=>x.Offset==0xc86 && ((FieldReference)x.Operand).Name=="MaxBlueChars").Previous;
        var enter=il.Create(OpCodes.Ldarg_1);
        foreach(var i in screen.Body.Instructions.Where(x=>x.Operand==startHud)) i.Operand=enter;
        il.InsertBefore(startHud,enter);
        il.InsertBefore(startHud,il.Create(OpCodes.Call,H("Hud")));
        il.InsertBefore(startHud,il.Create(OpCodes.Brtrue,endHud));
        foreach(var type in new[]{"Sprite","SelfBarrage"}){
            var render=T(type).Methods.Single(x=>x.Name=="Draw" && x.Parameters.Count==(type=="Sprite"?3:2));
            var ri=render.Body.GetILProcessor();
            foreach(var color in render.Body.Instructions.Where(x=>x.OpCode==OpCodes.Newobj&&Calls(x,"Color",".ctor")).ToArray())
                ri.InsertAfter(color,ri.Create(OpCodes.Call,H(type=="Sprite"?"TintShip":"TintShot")));
        }
        // Preserve both render paths and move the original delegate past spell card effects.
        var layer=screen.Body.Instructions;
        foreach(var op in layer)
            if(op.OpCode.OperandType==OperandType.ShortInlineBrTarget)op.OpCode=(OpCode)typeof(OpCodes).GetField(op.OpCode.Code.ToString().Replace("_S","")).GetValue(null);
        foreach(var judgeField in layer.Where(x=>x.OpCode==OpCodes.Ldfld&&((FieldReference)x.Operand).Name=="DrawJudge"&&x.Next.OpCode==OpCodes.Brfalse).ToArray()){
            var judgeFirst=judgeField.Previous;
            var afterJudge=(Instruction)judgeField.Next.Operand;
            var top=layer.SkipWhile(i=>i!=afterJudge).First(x=>Calls(x,"StageManager","BossCardDraw")).Next;
            var judgeBlock=layer.SkipWhile(i=>i!=judgeFirst).TakeWhile(i=>i!=afterJudge).ToArray();
            foreach(var op in layer){
                if(op.Operand==judgeFirst)op.Operand=afterJudge;
                else if(op.Operand==top)op.Operand=judgeFirst;
            }
            judgeField.Next.Operand=top;
            foreach(var ins in judgeBlock){layer.Remove(ins);layer.Insert(layer.IndexOf(top),ins);}
        } var ds=M("Character","DrawJudge");
        il=ds.Body.GetILProcessor();
        foreach(var x in ds.Body.Instructions.Where(i=>Calls(i,"Main","IsKeyDown")).ToArray()){
            il.InsertBefore(x,il.Create(OpCodes.Ldarg_0));x.Operand=H("Focus");
        }
        Contacts(M("Barrage","Update"),false,!portable);
        Contacts(M("Barrage","LUpdate"),true,false);
        Redirect(M("Enemy","Update"),"Enemy","Judge","EnemyHit");
        Redirect(M("Boss","Update"),"Boss","Judge","BossHit");
        foreach(string method in new[]{"Shoot","LastSakuraShoot"}){
            var loads=M("ItemManager",method).Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldfld&&((FieldReference)x.Operand).Name=="Point"&&((FieldReference)x.Operand).DeclaringType.Name=="Game").ToArray();
            if(loads.Length!=(method=="Shoot"?2:1))throw new Exception("Unexpected power drop check");
            foreach(var x in loads){x.OpCode=OpCodes.Call;x.Operand=H("DropPower");}
        }
        Redirect(M("ItemManager","Update"),"Item","Update","Collect");
        var item=M("Item","Update");il=item.Body.GetILProcessor();
        // Only the successful pickup sets die at this site; offscreen removal awards nothing.
        var got=item.Body.Instructions.Single(x=>x.Offset==0x9dc && x.OpCode==OpCodes.Stfld && ((FieldReference)x.Operand).Name=="die");
        var self=il.Create(OpCodes.Ldarg_0);il.InsertAfter(got,self);
        il.InsertAfter(self,il.Create(OpCodes.Call,H("Reward")));
        foreach(var call in M("Game","SDraw").Body.Instructions.Where(x=>Calls(x,"Character","Draw"))){
            call.OpCode=OpCodes.Call;call.Operand=H("DrawPlayer");
        }
        il=ds.Body.GetILProcessor();
        var begin=ds.Body.Instructions[0];
        il.InsertBefore(begin,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(begin,il.Create(OpCodes.Call,H("HideJudge")));
        il.InsertBefore(begin,il.Create(OpCodes.Brfalse,begin));
        il.InsertBefore(begin,il.Create(OpCodes.Ret));
        if(!portable&&!g.AssemblyReferences.Any(r=>r.Name=="LocalWing")){
            Redirect(M("Main","Chaos_GetRandomSeed"),"Wing","GameSeed","GameSeed");
        } else {
            var r=M("Main","Chaos_GetRandomSeed");r.Body=new MethodBody(r);
            il=r.Body.GetILProcessor();il.Emit(OpCodes.Call,H("GameSeed"));il.Emit(OpCodes.Ret);
        }
        foreach(var r in g.AssemblyReferences.Where(x=>x.Name=="LocalWing"||x.Name=="SpringWing").ToArray())g.AssemblyReferences.Remove(r);
    }
    public static int Main(string[] args){
        try {
            var resolver=new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
            var dir=Path.GetFullPath(args[0]);
            resolver.AddSearchDirectory(dir);
            bool portable=args.Length==3&&args[1]!="ref";
            using(g=ModuleDefinition.ReadModule(portable?args[2]:Path.Combine(dir,"THMHJ.exe"),new ReaderParameters{AssemblyResolver=resolver,ReadingMode=ReadingMode.Immediate})){
                foreach(var s in new[]{"Game.csm","Game.enemym","Character.time","Character.dis","Item.pos","Item.type","Item.die","Main.gn","Entrance.pdata","Entrance.practicedata","Entrance.blackground","Entrance.logo","Entrance.charaselect","Entrance.cinfo","Entrance.crapwise","Entrance.character","Main.spriteBatch","Game.gr","Game.Actor","Entrance.selection2","Entrance.thread","Entrance.stage","Entrance.selection","Main.randtime","EquipShoot.btime","EquipShoot.ctime","SelfBarrageManager.SBPool","SelfBarrageManager.instanceID"}) {
                    var names=s.Split('.');
                    T(names[0]).Fields.Single(f=>f.Name==names[1]).IsPublic=true;
                }
                M("KeyboardInput","ResetDefaults").IsPublic=true;
                M("Entrance","PlaySound").IsPublic=true;
                M("Game","DeathProcess").IsPublic=true;
                M("Game","FullPowerClear").IsPublic=true;
                M("Item","Update").IsPublic=true;
                M("Item","Get").IsPublic=true;
                ExtendTypes();
                if(args.Length>1 && args[1]=="ref"){
                    T("Barrage").Methods.Single(m=>m.Name=="Judge" && m.Parameters.Count==12).IsPublic=true;
                    g.Write(Path.GetFullPath(args[2]));return 0;
                }
                var core=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PairCore.dll");
                using(plugin=ModuleDefinition.ReadModule(core)){
                    if(args.Length>1&&args[1]!="-"){
                        using(var settings=ModuleDefinition.ReadModule(args[1])){
                            var action=settings.GetType("THMHJcustom.Main").Methods.Single(x=>x.Name=="button2_Click");
                            var target=action.Body.Instructions.Single(x=>x.OpCode==OpCodes.Ldstr && (string)x.Operand=="THMHJ.exe" && Calls(x.Next,"Process","Start"));
                            target.Operand="PairGame.exe";
                            settings.Write(Path.Combine(dir,"PairSettings.exe"));
                        }
                    }
                    Patch(portable);
                    File.Copy(core,Path.Combine(dir,"PairCore.dll"),true);
                    string outFile=Path.Combine(dir,"PairGame.exe");
                    g.Write(outFile);
                    File.Copy(Path.Combine(dir,"THMHJ.exe.config"),outFile+".config",true);
                }
            }
            return 0;
        } catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}