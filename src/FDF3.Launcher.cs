using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
static class Launcher{
 const string Mod="NightMod", Game=@"NightMod\Game";
 static bool local,inputReady;
 static string replay=null;
 static ProcessStartInfo Info(string exe,string dir){
    return new ProcessStartInfo(Path.GetFullPath(exe)){WorkingDirectory=Path.GetFullPath(dir),UseShellExecute=false};
 }
 static void Play(){
    string log=Mod+@"\联机记录.txt";var before=File.GetLastWriteTimeUtc(log);
    var si=Info(Game+(local?@"\NightLocal.exe":@"\NightGame.exe"),Game);
    si.EnvironmentVariables.Remove("NIGHT_ADDON");
    if(inputReady&&replay==null&&File.Exists(Mod+@"\Dodge.enabled")&&File.Exists(Game+@"\NightInput.dll")&&File.Exists(Mod+@"\NightRuntime.dll"))
       si.EnvironmentVariables["NIGHT_ADDON"]="1";
    si.EnvironmentVariables.Remove("NIGHT_TAPE");
    if(replay!=null)si.EnvironmentVariables["NIGHT_TAPE"]=replay;si.EnvironmentVariables.Remove("NIGHT_ROOM");
    si.EnvironmentVariables.Remove("NIGHT_LOBBY");
    if(replay==null)si.EnvironmentVariables["NIGHT_LOBBY"]="1";
    using(var p=Process.Start(si)){
       p.WaitForExit();
       if(File.GetLastWriteTimeUtc(log)!=before)MessageBox.Show(File.ReadAllText(log),"永夜联机");
       else if(p.ExitCode!=0)throw new IOException("游戏结束，错误码 "+p.ExitCode+"。请查看 NightMod\\Game\\Error.txt。");
    }
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool CreateHardLink(string name,string existing,IntPtr attr);
 static void Prepare(){
   if(!File.Exists("THMHJ.exe")||!File.Exists("MonoGame.Framework.dll"))throw new IOException("请把完整压缩包解压到永夜篇根目录。");
   Directory.CreateDirectory(Game);Directory.CreateDirectory(Game+@"\Replay");
   foreach(var f in Directory.GetFiles(".","*.dll"))File.Copy(f,Path.Combine(Game,Path.GetFileName(f)),true);
   foreach(var f in new[]{"THMHJ.exe","THMHJ.exe.config","custom.ini"})File.Copy(f,Path.Combine(Game,f),true);
   File.Copy(Mod+@"\Lobby\NightRuntime.dll",Game+@"\NightRuntime.dll",true);
   File.WriteAllText(Game+@"\steam_appid.txt","2877170");
   var build=Info(Mod+@"\CoopBuild.exe",Game);if(local)build.Arguments="local";build.CreateNoWindow=true;build.RedirectStandardError=true;build.RedirectStandardOutput=true;
   using(var p=Process.Start(build)){string why=p.StandardError.ReadToEnd();inputReady=p.StandardOutput.ReadToEnd().Trim()=="INPUT_READY";p.WaitForExit();if(p.ExitCode!=0)throw new IOException("适配版本为永夜篇 Steam 1.02。"+why);}
   foreach(var f in Directory.GetFiles("Content","*",SearchOption.AllDirectories)){
      if(Path.GetFileName(f)=="steam_autocloud.vdf")continue;
      var dest=Path.Combine(Game,f);if(File.Exists(dest))continue;
      Directory.CreateDirectory(Path.GetDirectoryName(dest));
      if(!f.StartsWith(@"Content\Data\",StringComparison.OrdinalIgnoreCase)&&CreateHardLink(dest,Path.GetFullPath(f),IntPtr.Zero))continue;
      File.Copy(f,dest+".part",true);File.Move(dest+".part",dest);
   }
 }
 [STAThread]static void Main(){
   Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
   bool first;
   using(var mutex=new System.Threading.Mutex(true,@"Local\NightFestivalMod1",out first))try{
      if(!first)throw new IOException("永夜 Mod 已经在运行。");
      Application.EnableVisualStyles();
      local=File.Exists(Mod+@"\Local.enabled") && (Control.ModifierKeys&Keys.Shift)==0;
      if(Environment.GetCommandLineArgs().Length>1){
         foreach(string opt in Environment.GetCommandLineArgs()){
           if(opt=="--steam")local=false;
           if(opt=="--local")local=true;
         }
      }
#if TAPE
      local=true;
      using(var dlg=new OpenFileDialog{Filter="永夜联机录像|*.nfr",InitialDirectory=Path.GetFullPath(Mod+@"\Replays")}){
        if(dlg.ShowDialog()!=DialogResult.OK)return;replay=dlg.FileName;
      }
#endif
      Prepare();
      Play();
   }catch(Exception e){MessageBox.Show(e.Message,"永夜篇 Mod");}
 }
}