using Microsoft.Xna.Framework.Input;
using THMHJ;
using G=THMHJ.Main;
public static partial class Pair {
    // The native SDL controller belongs to this PC. Never index it by network role.
    // Keep the stock pad channel disabled after polling: game code must consume
    // just the simulated keys for the current seat, including during pause.
    static bool readController,showPad;
    static int padActions,padMenu,padEdges,number;
    static readonly Buttons[] bindings={Buttons.A,Buttons.B,Buttons.LeftShoulder,Buttons.X};
    // Both legacy games store 1-based indices into PadState.SDL_BUTTON.
    static readonly Buttons[] legacyButtons={
        Buttons.A,Buttons.B,Buttons.LeftShoulder,Buttons.X,Buttons.Y,Buttons.RightShoulder,
        Buttons.Back,Buttons.Start,Buttons.LeftStick,Buttons.RightStick,Buttons.RightTrigger,Buttons.LeftTrigger
    };
    static void InitController(){
        readController=G.ControllerEnabled;
        for(int j=0;j<bindings.Length;j++){
            int index;
            if(PadState.setf!=null&&PadState.setf.TryGetValue((JOYKEYS)(j+4),out index)
               &&index>0&&index<=legacyButtons.Length)bindings[j]=legacyButtons[index-1];
        }
        G.ControllerEnabled=false;G.AnalogMovement=false;
        G.padstat=G.prepadstat=0;PadState.Clear();
    }
    static int Directions(ControllerState p){
        int d=(p.IsButtonDown(Buttons.DPadUp)?1:0)|(p.IsButtonDown(Buttons.DPadDown)?2:0)
             |(p.IsButtonDown(Buttons.DPadLeft)?4:0)|(p.IsButtonDown(Buttons.DPadRight)?8:0);
        if(d==0)d=(p.IsButtonDown(Buttons.LeftThumbstickUp)?1:0)|(p.IsButtonDown(Buttons.LeftThumbstickDown)?2:0)
             |(p.IsButtonDown(Buttons.LeftThumbstickLeft)?4:0)|(p.IsButtonDown(Buttons.LeftThumbstickRight)?8:0);
        return d;
    }
    static int Resolve(int bits){
        if((bits&3)==3)bits&=~3;
        if((bits&12)==12)bits&=~12;
        return bits;
    }
    static void PollController(){
        var state=readController&&foreground&&probe==null?Controller.GetState():default(ControllerState);
        int next=0;padActions=0;
        if(state.IsConnected){
            next=padActions=Resolve(Directions(state));
            for(int j=0;j<4;j++)if(state.IsButtonDown(bindings[j]))padActions|=16<<j;
            if(state.IsButtonDown(Buttons.A))next|=16;
            if(state.IsButtonDown(Buttons.B)||state.IsButtonDown(Buttons.Back))next|=32;
            if(state.IsButtonDown(Buttons.X))next|=64;
            if(state.IsButtonDown(Buttons.Y))next|=128;
            if(state.IsButtonDown(Buttons.LeftShoulder))next|=512;
            if(state.IsButtonDown(Buttons.RightShoulder))next|=1024;
            if(state.IsButtonDown(Buttons.Start)){next|=256;if(System.Array.IndexOf(bindings,Buttons.Start)<0)padActions|=128;}
        }
        padEdges=next&~padMenu;padMenu=next;
        if(padEdges!=0)showPad=true;
        else if(foreground&&(!state.IsConnected||G.keyboardstat!=prev&&G.keyboardstat!=default(KeyboardState)))showPad=false;
    }
    static bool ControllerTap(Keys key){
        int flag=key==Keys.Up?1:key==Keys.Down?2:key==Keys.Left?4:key==Keys.Right?8:
          key==Keys.Z?16:key==Keys.X?32:key==Keys.V?64:key==Keys.C?128:key==Keys.Enter?256:key==Keys.PageDown?512:key==Keys.PageUp?1024:0;
        return (padEdges&flag)!=0;
    }
}
