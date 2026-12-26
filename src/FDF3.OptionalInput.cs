using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework.Input;
using THMHJ;

// Compatibility with the separately installed NightMod runtime. Keep the
// current lobby and network protocol in charge. Only the local seat's input
// passes through the external module, before it enters the shared queue.
public static partial class Night {
    static string roomToken;
    static OptionalInput addon;
    sealed class OptionalInput : IDisposable {
        const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
        readonly Type external;
        readonly FieldInfo tick,sequence,gameField;
        _tcA current;
        readonly Func<_yz,_nK,int,int,bool,int> filter;
        readonly Action reset,advance;
        readonly Action<_f9> familiar;
        readonly Action<_R9,_20,_xeA,float,float> shot;
        readonly Action<_R9,_20,float,float> beam;
        readonly int[] queue,bombs;
        readonly bool[] slow;
        readonly Keys hold;
        IDisposable view;
        int counter;
        T Bind<T>(string name) where T:class{
            return (T)(object)Delegate.CreateDelegate(typeof(T),external.GetMethod(name,Flags));
        }
        public OptionalInput(string token){
            var asm=Assembly.LoadFrom(Path.GetFullPath("NightInput.dll"));
            external=asm.GetType("Night",true);
            filter=Bind<Func<_yz,_nK,int,int,bool,int>>("Assisted");
            advance=Bind<Action>("NextSensors");reset=Bind<Action>("ResetSensors");
            familiar=Bind<Action<_f9>>("SenseFamiliar");
            shot=Bind<Action<_R9,_20,_xeA,float,float>>("SenseShot");
            beam=Bind<Action<_R9,_20,float,float>>("SenseBeam");
            hold=(Keys)asm.GetType("DodgeBinding",true).GetField("Hold",Flags).GetValue(null);
            tick=external.GetField("frame",Flags);sequence=external.GetField("seq",Flags);
            queue=(int[])external.GetField("pending",Flags).GetValue(null);
            slow=(bool[])external.GetField("pendingSlow",Flags).GetValue(null);
            bombs=(int[])external.GetField("bombQueue",Flags).GetValue(null);
            gameField=external.GetField("game",Flags);gameField.SetValue(null,current=game);
            external.GetField("keys",Flags).SetValue(null,keys);
            view=(IDisposable)Activator.CreateInstance(asm.GetType("Link",true),token,false);
            try{external.GetField("net",Flags).SetValue(null,view);}catch{Dispose();throw;}
        }
        public void Dispose(){if(view!=null){view.Dispose();view=null;}}
        public static void Disable(Exception e){
            if(addon!=null){addon.Dispose();addon=null;}
            try{File.WriteAllText(@"..\input-error.log",e.ToString());}catch{}
        }
        public static void Open(){
            if(replay||string.IsNullOrEmpty(roomToken)||!File.Exists(@"..\Dodge.enabled")||
               Environment.GetEnvironmentVariable("NIGHT_ADDON")!="1")return;
            try{addon=new OptionalInput(roomToken);}catch(Exception e){Disable(e);}
        }
        public void Reset(){try{reset();}catch(Exception e){Disable(e);}}
        public void Advance(){try{advance();sequence.SetValue(null,++counter);}catch(Exception e){Disable(e);}}
        public void Familiar(_f9 e){try{familiar(e);}catch(Exception ex){Disable(ex);}}
        public void Shot(_R9 b,_20 o,_xeA d,float x,float y){try{shot(b,o,d,x,y);}catch(Exception e){Disable(e);}}
        public void Beam(_R9 b,_20 o,float x,float y){try{beam(b,o,x,y);}catch(Exception e){Disable(e);}}
        public int Input(bool active,_nK stage,int bits,int f){
            try{
                if(current!=game)gameField.SetValue(null,current=game);
                tick.SetValue(null,frame);
                var ship=players[Me];
                if(active&&ship!=null&&!stocks[Me].down&&!stage._2k)
                    bits=filter(ship,stage,bits,f,_yCA._tD(hold));
                queue[f&15]=(bits>>6)&15;slow[f&15]=(bits&8192)!=0;bombs[f&15]=bits&2048;
            }catch(Exception e){Disable(e);}
            return bits;
        }
    }
    public static void InputShot(_R9 b,_20 o,_xeA def,float x,float y){
        if(addon!=null)addon.Shot(b,o,def,x,y);
    }
    public static void InputBeam(_R9 b,_20 o,float x,float y){
        if(addon!=null)addon.Beam(b,o,x,y);
    }
}
