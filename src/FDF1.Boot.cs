using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Reflection;
[assembly:AssemblyTitle("东方幕华祭 · 多人出击")]
[assembly:AssemblyVersion("1.3.0.0")]
class Festival {
    const string Offline="4BBFF9592061BE360D87C10596052E490B7D3D2133392961068866E9BB74C3DA";
    const string Stock="ECA42E33B33C9F133EAED750D6F485E85E7AB56B249DFE33FA5E70FD14274BCE";
    static string Hash(string path){
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    [STAThread] static int Main(string[] args){
        string root=AppDomain.CurrentDomain.BaseDirectory;
        Directory.SetCurrentDirectory(root);
        string mod=Path.Combine(root,"FestivalPair");
        string probe=args.Contains("--room-check")?"room":args.Contains("--spawn-check")?"spawn":args.Contains("--startup-check")?"menu":null;
        try{
            if(!File.Exists("THMHJ.exe")||!Directory.Exists("Content")||!File.Exists("custom.exe")||!File.Exists(@"FestivalPair\Build.exe"))
                throw new IOException("请将安装包完整解压到第一作游戏目录，使「幕华祭联机.exe」与 THMHJ.exe 并排。");
            string stamp=Hash("THMHJ.exe");
            if(stamp!=Offline&&stamp!=Stock)throw new IOException("此联机版适用于东方幕华祭第一作 1.05。请检查游戏目录和版本。");
            foreach(var process in Process.GetProcessesByName("FestivalGame").Concat(Process.GetProcessesByName("FestivalSettings")) ){
                using(process)try{
                    if((process.ProcessName=="FestivalGame"||process.ProcessName=="FestivalSettings")&&
                        String.Equals(Path.GetDirectoryName(process.MainModule.FileName),root.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))
                        throw new IOException("请先关闭本目录中已打开的联机游戏或设置窗口。");
                }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
            }
            using(var p=Process.Start(new ProcessStartInfo(Path.Combine(mod,"Build.exe"),"THMHJ.exe FestivalGame.exe pair"){
                UseShellExecute=false,WorkingDirectory=root,CreateNoWindow=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8})){
                string error=p.StandardError.ReadToEnd();p.WaitForExit();
                if(p.ExitCode!=0)throw new IOException("准备联机文件失败，请确认游戏目录可写。\r\n"+error);
            }
            File.Copy(Path.Combine(mod,"PairCore.dll"),"PairCore.dll",true);
            var run=new ProcessStartInfo(Path.Combine(root,probe==null?"FestivalSettings.exe":"FestivalGame.exe")){
                UseShellExecute=false,WorkingDirectory=root};
            run.EnvironmentVariables["FESTIVAL_PAIR_ROOT"]=root;
            run.EnvironmentVariables.Remove("PAIR_PROBE");
            if(probe!=null){
                run.EnvironmentVariables["PAIR_PROBE"]=probe;
                run.WindowStyle=ProcessWindowStyle.Hidden;
                File.WriteAllText(Path.Combine(mod,"probe.txt"),"");
            }
            using(var child=Process.Start(run)){
                if(probe==null)return 0;
                if(!child.WaitForExit(33000)){child.CloseMainWindow();throw new IOException("启动检查超时");}
                var log=File.ReadAllText(Path.Combine(mod,"probe.txt"));
                if(child.ExitCode!=0||!log.Contains(probe=="room"?"room=True":probe=="spawn"?"spawn GAME 92":"title=ENTRANCE"))
                    throw new IOException("检查失败 "+child.ExitCode+" "+log);
            }
            return 0;
        }catch(Exception e){
            if(probe!=null){File.WriteAllText("FestivalCheck.log",e.ToString());return 1;}
            MessageBox.Show(e.Message,"东方幕华祭 · 多人出击",MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;
        }
    }
}