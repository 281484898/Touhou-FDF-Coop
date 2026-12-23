using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
partial class PairBuild {
    static void Expose(){
        foreach(var t in g.Types.Where(t=>t.Namespace=="THMHJ")){
            t.IsPublic=true;
            foreach(var f in t.Fields)if(!f.IsPublic&&!f.IsLiteral)f.IsPublic=true;
            foreach(var m in t.Methods)if(m.IsPrivate&&!m.IsConstructor&&!m.IsVirtual)m.IsPublic=true;
        }
    }
    static int Main(string[] args){
        try{
            var res=new DefaultAssemblyResolver();
            res.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
            res.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0])));
            using(g=ModuleDefinition.ReadModule(args[0],new ReaderParameters{AssemblyResolver=res,InMemory=true})){
                Expose();ExtendTypes();
                if(args[2]=="ref"){g.Write(args[1]);return 0;}
                using(plugin=ModuleDefinition.ReadModule(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PairCore.dll"))){
                    Patch();g.Write(args[1]);
                }
                File.Copy(args[0]+".config",args[1]+".config",true);
                var dir=Path.GetDirectoryName(Path.GetFullPath(args[0]));
                using(var cfg=ModuleDefinition.ReadModule(Path.Combine(dir,"custom.exe"))){
                    var target=cfg.Types.SelectMany(t=>t.Methods).Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions)
                        .Single(i=>i.OpCode==OpCodes.Ldstr && (string)i.Operand=="THMHJ.exe" && Calls(i.Next,"Process","Start"));
                    target.Operand="FestivalGame.exe";
                    cfg.Write(Path.Combine(dir,"FestivalSettings.exe"));
                }
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.GetType()+" "+e.Message+" "+e.StackTrace); return 1;}
    }
}