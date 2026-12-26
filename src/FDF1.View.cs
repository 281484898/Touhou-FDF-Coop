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
}
