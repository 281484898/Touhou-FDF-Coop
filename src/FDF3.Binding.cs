internal static class DodgeBinding {
    public static readonly Microsoft.Xna.Framework.Input.Keys Hold=Load();
    static Microsoft.Xna.Framework.Input.Keys Load(){
        var fallback=Microsoft.Xna.Framework.Input.Keys.NumPad0;
        try{
            var root=new System.IO.DirectoryInfo(System.AppDomain.CurrentDomain.BaseDirectory);
            for(var i=0;i<4&&root.Parent!=null;i++){
                if(root.Name=="NightMod"||root.Name.Equals("SpringDodge",System.StringComparison.OrdinalIgnoreCase)){root=root.Parent;break;}
                if(System.IO.Directory.Exists(System.IO.Path.Combine(root.FullName,"SpringDodge"))||System.IO.Directory.Exists(System.IO.Path.Combine(root.FullName,"RedMoonDodge"))||System.IO.Directory.Exists(System.IO.Path.Combine(root.FullName,"NightMod")))break;
                if(root.Name!="Host"&&root.Name!="Game"&&root.Name!="SpringPair"&&root.Name!="FestivalPair")break;
                root=root.Parent;
            }
            var file=System.IO.Path.Combine(root.FullName,"DodgeKey.ini");
            if(!System.IO.File.Exists(file)){
                using(var stream=new System.IO.FileStream(file,System.IO.FileMode.CreateNew,System.IO.FileAccess.Write))
                using(var writer=new System.IO.StreamWriter(stream,System.Text.Encoding.UTF8))
                    writer.WriteLine("HoldKey=NumPad0");
            }
            foreach(var line in System.IO.File.ReadAllLines(file)){
                var pair=line.Split('=');
                Microsoft.Xna.Framework.Input.Keys key;
                if(pair.Length==2&&pair[0].Trim().Equals("HoldKey",System.StringComparison.OrdinalIgnoreCase)&&
                  System.Enum.TryParse(pair[1].Trim(),true,out key)&&key!=0&&System.Enum.IsDefined(typeof(Microsoft.Xna.Framework.Input.Keys),key))return key;
            }
        }catch(System.Exception){}
        return fallback;
    }
}