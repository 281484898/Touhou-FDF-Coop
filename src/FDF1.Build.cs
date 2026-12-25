using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
partial class PairBuild {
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
        // The native play-data reader has no instance accesses. Reuse it before
        // SPECIAL is created so the final challenge tab can be included at launch.
        var reader=M("SPECIAL","LoadPlayData");
        var read=M("SPECIAL",".ctor").Body.Instructions.Single(x=>Calls(x,"SPECIAL","LoadPlayData"));
        if(reader.Body.Instructions.Any(x=>x.OpCode==OpCodes.Ldarg_0)||read.Previous.OpCode!=OpCodes.Ldarg_0||read.OpCode!=OpCodes.Call)
            throw new Exception("Unexpected challenge save reader");
        read.Previous.OpCode=OpCodes.Nop;
        reader.IsStatic=true;reader.HasThis=false;reader.IsPublic=true;
        read.Operand=reader;
        // Each recycled hitbox starts with an empty bitset for secondary pilots.
        foreach(string name in new[]{"Barrage","Grazebox"}){
            var type=T(name);
            var mask=new FieldDefinition("PairGrazes",FieldAttributes.Public,g.TypeSystem.Int32);
            type.Fields.Add(mask);
            if(name=="Grazebox")continue; // non-pooled on 1.05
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
        if(find.Length!=2)throw new Exception("Unexpected Patchouli charge lookup");
        foreach(var x in find){
            if((string)x.Previous.Operand!="e2")throw new Exception("Unexpected effect id");
            il.InsertBefore(x,il.Create(OpCodes.Ldarg_0));
            x.OpCode=OpCodes.Call;x.Operand=H("FindCharge");
        }
        var spawn=em.Body.Instructions.Last(x=>Calls(x,"Game","PlayEffect"));
        if(spawn.Next.OpCode!=OpCodes.Stloc_S)throw new Exception("Unexpected Patchouli charge creation");
        var a=il.Create(OpCodes.Ldarg_0);il.InsertAfter(spawn,a);il.InsertAfter(a,il.Create(OpCodes.Call,H("OwnCharge")));
        // Native capture checks run in both the timer path and damage path.
        foreach(string method in new[]{".ctor","Update","DeHp"}){
            var f=M("BossCard",method);
            foreach(var x in f.Body.Instructions){
                var field=x.Operand as FieldReference;
                if(field==null||field.DeclaringType.Name!="Character")continue;
                string flag=field.Name=="bombed"?"Bomb":field.Name=="dead"?"Miss":null;
                if(flag==null)continue;
                if(x.OpCode!=OpCodes.Ldfld&&x.OpCode!=OpCodes.Stfld)throw new Exception("Unexpected card flag");
                x.Operand=H((x.OpCode==OpCodes.Ldfld?"Any":"Reset")+flag);x.OpCode=OpCodes.Call;
            }
        }
    }
    static void Patch(){
        SplitCharacters();
        foreach(var method in new[]{"Draw","Update"})
            Redirect(M("SPECIAL",method),"SPECIAL","IsSpellPracticeCardOpened","PracticeAllowed");
        foreach(var m in new[]{M("Entrance","Update"),M("Entrance","Draw"),M("SPECIAL",".ctor")}){
            foreach(var x in m.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldfld&&((FieldReference)i.Operand).FullName=="System.Boolean[] THMHJ.PracticeData::clear")){
                x.OpCode=OpCodes.Call;x.Operand=H("Progress");
            }
        }
        // All three native checks join at this local before computing selection3range.
        // Insert AFTER the load so every incoming branch executes the host override.
        var special=M("SPECIAL","Update");
        var at=special.Body.Instructions.Single(x=>x.Offset==0x638);
        if(at.OpCode!=OpCodes.Ldloc_S||((VariableDefinition)at.Operand).Index!=5||at.Next.OpCode!=OpCodes.Brfalse_S)
            throw new Exception("Unexpected challenge list gate");
        var edit=special.Body.GetILProcessor();
        var selfMenu=edit.Create(OpCodes.Ldarg_0);
        edit.InsertAfter(at,selfMenu);
        edit.InsertAfter(selfMenu,edit.Create(OpCodes.Call,H("ChallengeOpen")));
        var u=M("Main","Update");var il=u.Body.GetILProcessor();
        var start=u.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stsfld&&((FieldReference)i.Operand).Name=="padstat").Next;
        il.InsertBefore(start,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(start,il.Create(OpCodes.Call,H("Advance")));
        il.InsertBefore(start,il.Create(OpCodes.Brtrue,start));
        il.InsertBefore(start,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(start,il.Create(OpCodes.Ldc_I4_1));
        il.InsertBefore(start,il.Create(OpCodes.Stfld,T("Main").Fields.Single(f=>f.Name=="updated")));
        il.InsertBefore(start,il.Create(OpCodes.Ret));
        var draw=M("Main","Draw");
        var overlay=draw.Body.Instructions.Single(i=>Calls(i,"AchievementManager","Draw"));
        il=draw.Body.GetILProcessor();
        var load=il.Create(OpCodes.Ldarg_0);
        il.InsertAfter(overlay,load);
        il.InsertAfter(load,il.Create(OpCodes.Call,H("Overlay")));
        var shot=draw.Body.Instructions.Last(i=>Calls(i,"GraphicsDevice","SetRenderTarget"));
        il.InsertAfter(shot,il.Create(OpCodes.Call,H("Preview")));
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
        active.OpCode=OpCodes.Ldc_I4_1;active.Operand=null;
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
        var screen=M("Game","SDraw");
        il=screen.Body.GetILProcessor();
        var startHud=screen.Body.Instructions.Single(x=>x.Offset==0x79d && x.OpCode==OpCodes.Ldc_I4_0);
        var endHud=screen.Body.Instructions.Single(x=>x.Offset==0xc5b && ((FieldReference)x.Operand).Name=="MaxBlueChars").Previous;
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
        foreach(var f in new[]{M("Barrage","Update"),M("Barrage","LUpdate")}){
            var processor=f.Body.GetILProcessor();
            var hits=f.Body.Instructions.Where(i=>Calls(i,"Barrage","Judge")&&((MethodReference)i.Operand).Parameters.Count==12).ToArray();
            var grazes=f.Body.Instructions.Where(i=>Calls(i,"Barrage","Graze")).ToArray();
            if(hits.Length!=2||grazes.Length!=2)throw new Exception("Unexpected contact layout");
            foreach(var x in hits){
                if(f.Name=="LUpdate")processor.InsertBefore(x,processor.Create(OpCodes.Ldarg_2));
                x.Operand=H(f.Name=="Update"?"Bullet":"Laser");
            }
            foreach(var x in grazes)x.Operand=H("PrimaryGraze");
            var offsets=f.Name=="Update"?new[]{0x3a61,0x3a6d,0x3abb,0x3bf4}:new[]{0x2b2f,0x2b3b,0x2c0b,0x2e9c,0x2ea8,0x2f78};
            foreach(int offset in offsets){
                var op=f.Body.Instructions.Single(x=>x.Offset==offset);
                var field=(FieldReference)op.Operand;
                if(field.DeclaringType.Name!="Character")throw new Exception("Unexpected collision guard");
                op.OpCode=OpCodes.Call;op.Operand=H(field.Name=="Dis"?"CheckDis":field.Name=="free"?"CheckFree":"CheckBomb");
            }
        }
        Redirect(M("Enemy","Update"),"Enemy","Judge","EnemyHit");
        Redirect(M("Boss","Update"),"Boss","Judge","BossHit");
        foreach(string method in new[]{"Shoot"}){
            var loads=M("ItemManager",method).Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldfld&&((FieldReference)x.Operand).Name=="Point"&&((FieldReference)x.Operand).DeclaringType.Name=="Game").ToArray();
            if(loads.Length!=(method=="Shoot"?2:1))throw new Exception("Unexpected power drop check");
            foreach(var x in loads){x.OpCode=OpCodes.Call;x.Operand=H("DropPower");}
        }
        Redirect(M("ItemManager","Update"),"Item","Update","Collect");
        var item=M("Item","Update");il=item.Body.GetILProcessor();
        // Only the successful pickup sets die at this site; offscreen removal awards nothing.
        var got=item.Body.Instructions.Single(x=>x.Offset==0x7ac && x.OpCode==OpCodes.Stfld && ((FieldReference)x.Operand).Name=="die");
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
        var r=M("Main","Chaos_GetRandomSeed");r.Body=new MethodBody(r);
        il=r.Body.GetILProcessor();il.Emit(OpCodes.Call,H("GameSeed"));il.Emit(OpCodes.Ret);
    }
}