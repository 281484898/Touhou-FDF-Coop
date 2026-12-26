using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using THMHJ;
using G=THMHJ.Main;
public static partial class Pair {
    static bool faded;
    static int localView;
    static int View{get{return link!=null?role-1:localView;}}
    public static Color TintShip(Color c){if(faded)c.A=(byte)(c.A*.44f);return c;}
    public static Color TintShot(Color c){if(faded)c.A=(byte)(c.A*.26f);return c;}
    public static bool HideJudge(Character c){return Missing(c)||(Active&&c!=crew[View].ship);}
    static Func<G,Character,int,int,int> assist;
    static Action<G> badge;
    static Action suspend;
    static void LostFocus(){
        if(suspend!=null)try{suspend();}catch(Exception e){DisableAssist(e);}
    }
    static void InstallAssist(){
        var dir=Path.Combine(root,"RedMoonDodge");
        var path=Path.Combine(dir,"RedMoonPilot.dll");
        if(!File.Exists(path)||File.Exists(Path.Combine(dir,"disable-multiplayer.txt")))return;
        try{
            Type t=Assembly.LoadFrom(path).GetType("RedMoonDodge.Pilot",true);
            var f=(Func<G,Character,int,int,int>)Delegate.CreateDelegate(typeof(Func<G,Character,int,int,int>),t.GetMethod("Steer"));
            badge=(Action<G>)Delegate.CreateDelegate(typeof(Action<G>),t.GetMethod("Draw"));
            suspend=(Action)Delegate.CreateDelegate(typeof(Action),t.GetMethod("Suspend"));
            assist=f;
        }catch(Exception e){DisableAssist(e);}
    }
    static void DisableAssist(Exception e){
        assist=null;badge=null;suspend=null;
        try{File.WriteAllText(Path.Combine(root,"RedMoonDodge","multiplayer-error.log"),e.ToString());}catch{}
    }
    static int Drive(int input,int latency){
        if(assist==null)return input;
        try{
            var p=crew[View];
            return assist(app,Active&&!p.down?p.ship:null,input,latency);
        }catch(Exception ex){DisableAssist(ex);return input;}
    }
}