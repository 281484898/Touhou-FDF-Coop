using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Install {
    const string supported="0C75DA31E98EA700374CD6BBE8D27F9900F9085212C8EF6D5C7FBA8B62AD5848";
    const string source=@"..\THMHJ.exe";
    const string dest=@"Host\THMHJ.exe";
    static ModuleDefinition game,mod;
    static MethodDefinition Method(string type,string name) {
        return game.GetType("THMHJ."+type).Methods.Single(m=>m.Name==name);
    }
    static MethodReference Hook(string name) {
        return game.ImportReference(mod.GetType("Wing").Methods.Single(m=>m.Name==name));
    }
    static void After(MethodDefinition m,int offset,string match,string name,params OpCode[] args) {
        var il=m.Body.GetILProcessor();
        var instr=m.Body.Instructions.Single(x=>x.Offset==offset);
        if(!instr.ToString().Contains(match)) throw new Exception("Unexpected game code: "+instr);
        foreach(var op in args) {
            var next=il.Create(op);
            il.InsertAfter(instr,next);
            instr=next;
        }
        il.InsertAfter(instr,il.Create(OpCodes.Call,Hook(name)));
    }
    static void Patch() {
        mod=ModuleDefinition.ReadModule(@"Host\SpringWing.dll");
        // Forward the exact actor, enemy manager and boss of each simulation step.
        After(Method("Character","Update"),0x008d,"SelfBarrageManager::Update","Tick",OpCodes.Ldarg_0,OpCodes.Ldarg_2,OpCodes.Ldarg_3);
        After(Method("Character","Draw"),0x0063,"SelfBarrageManager::Draw","Draw",OpCodes.Ldarg_1,OpCodes.Ldarg_3);
        var shots=Method("Barrage","Update").Body.Instructions.Where(i=>i.OpCode==OpCodes.Call &&
            ((MethodReference)i.Operand).Name=="Judge" && ((MethodReference)i.Operand).Parameters.Count==12).ToArray();
        if(shots.Length!=2) throw new Exception("Bullet hooks");
        foreach(var i in shots) i.Operand=Hook("HitTest");

        // One simulation step, from title screen onwards, consumes one input pair.
        var update=Method("Main","Update");
        var gate=update.Body.GetILProcessor();
        var next=update.Body.Instructions.Single(i=>i.Offset==0xc9);
        gate.InsertBefore(next,gate.Create(OpCodes.Ldarg_0));
        gate.InsertBefore(next,gate.Create(OpCodes.Call,Hook("Advance")));
        gate.InsertBefore(next,gate.Create(OpCodes.Brtrue,next));
        gate.InsertBefore(next,gate.Create(OpCodes.Ret));
        // Seed the same RNGs that the original stage recorder replays.
        var rng=Method("Main","Chaos_GetRandomSeed");
        rng.Body=new MethodBody(rng);
        var gen=rng.Body.GetILProcessor();
        gen.Emit(OpCodes.Call,Hook("GameSeed")); gen.Emit(OpCodes.Ret);
        // Co-op scores stay local. Do not report co-op unlocks to the Steam profile.
        var ach=Method("CSteamAchievements","SetAchievement");
        ach.Body=new MethodBody(ach);
        var il=ach.Body.GetILProcessor();
        il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Ret);
    }
    static void CopyTree(string from,string to) {
        Directory.CreateDirectory(to);
        foreach(var f in Directory.GetFiles(from)) {
            var path=Path.Combine(to,Path.GetFileName(f));
            if(File.Exists(path) || Path.GetFileName(f)=="steam_autocloud.vdf") continue;
            string part=path+".mod-copy";
            File.Copy(f,part,true);
            File.Move(part,path);
        }
        foreach(var d in Directory.GetDirectories(from)) {
            if((File.GetAttributes(d)&FileAttributes.ReparsePoint)!=0) throw new IOException(d);
            CopyTree(d,Path.Combine(to,Path.GetFileName(d)));
        }
    }
    static int Main(string[] args) {
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
        try {
            using(var file=File.OpenRead(source))
            using(var hash=SHA256.Create()) {
                if(BitConverter.ToString(hash.ComputeHash(file)).Replace("-","")!=supported)
                    throw new Exception("游戏版本不匹配。安装已停止，原版未修改。");
            }
            Directory.CreateDirectory("Host");
            var resolver=new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
            resolver.AddSearchDirectory(Path.GetFullPath(".."));
            game=ModuleDefinition.ReadModule(source,new ReaderParameters{AssemblyResolver=resolver});
            var judge=game.GetType("THMHJ.Barrage").Methods.Single(m=>m.Name=="Judge" && m.Parameters.Count==12);
            judge.IsPublic=true;
            foreach(var path in new[]{"Entrance.thread","Entrance.stage","Entrance.selection","Entrance.selection2","Main.randtime","Game.Actor"}) {
                var split=path.Split('.');
                game.GetType("THMHJ."+split[0]).Fields.Single(f=>f.Name==split[1]).IsPublic=true;
            }
            Method("KeyboardInput","ResetDefaults").IsPublic=true;
            
            Patch();
            game.Write(dest);
            foreach(var file in Directory.GetFiles("..","*.dll").Where(f=>Path.GetFileName(f).StartsWith("Microsoft.Xna.") ||
                new[]{"SDL2.dll","SDL2-CS.dll","steam_api.dll","sdkencryptedappticket.dll","XnaNative.dll","xinput1_3.dll"}.Contains(Path.GetFileName(f))))
                File.Copy(file,Path.Combine("Host",Path.GetFileName(file)),true);
            File.Copy(source+".config",dest+".config",true);
            if(!File.Exists(@"Host\custom.ini")) File.Copy(@"..\custom.ini",@"Host\custom.ini");
            Directory.CreateDirectory(@"Host\Replay");
            CopyTree(@"..\Content",@"Host\Content");
            File.WriteAllText(@"Host\steam_appid.txt","1031480");
            File.WriteAllText("steam_appid.txt","480");
            File.Copy(@"..\steam_api.dll","steam_api.dll",true);
            Console.WriteLine("独立副本已准备好。");
            return 0;
        } catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
