using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Reflection;
[assembly:AssemblyTitle("春雪联机")]
[assembly:AssemblyDescription("Spring Pair · 多人联机 Mod")]
[assembly:AssemblyVersion("0.5.11.0")]
class Boot : Form {
    const string Offline="F71BA48E840E04E6FC276D4CB9B9C6C9EDDFCEC3B5157AB373D8ACF9A09E7C88";
    const string Expected="0C75DA31E98EA700374CD6BBE8D27F9900F9085212C8EF6D5C7FBA8B62AD5848";
    const string Folder="SpringPair";
    const string Caption="春雪联机  ·  Spring Pair 0.5.11";
    static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Mod=Path.Combine(Root,Folder);
    readonly string test; readonly bool clean;
    readonly Label state=new Label();
    readonly bool unattended;
    public Boot(string[] args) {
        test=args.Contains("--spawn-check")?"spawn":args.Contains("--room-check")?"room":args.Contains("--startup-check")?"menu":null;
        clean=test=="spawn"||args.Contains("--clean");
        unattended=test!=null;
        Text=Caption; StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=false; MinimizeBox=false; ControlBox=false;
        ClientSize=new Size(488,168); BackColor=Color.FromArgb(17,30,51);
        Font=new Font("Microsoft YaHei UI",10);
        var heading=new Label{Text="春雪篇   /   多人联机",ForeColor=Color.White,AutoSize=true,
            Font=new Font("Microsoft YaHei UI",16,FontStyle.Bold),Location=new Point(23,21)};
        state.SetBounds(27,70,438,48); state.ForeColor=Color.FromArgb(177,217,236);
        state.Text="正在检查游戏版本…";
        var bar=new ProgressBar{Style=ProgressBarStyle.Marquee,MarqueeAnimationSpeed=22};
        bar.SetBounds(27,128,434,6);
        Controls.AddRange(new Control[]{heading,state,bar});
        if(unattended) {Opacity=0; ShowInTaskbar=false;}
        Shown+=Run;
    }
    void Status(string message) { BeginInvoke(new Action(delegate {state.Text=message;})); }
    static string Hash(string path) {
        using(var sha=SHA256.Create()) using(var file=File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
    }
    static ProcessStartInfo Child(string exe,string args,bool hidden) {
        var start=new ProcessStartInfo(Path.Combine(Mod,exe),args);
        start.UseShellExecute=false; start.WorkingDirectory=Mod;
        start.EnvironmentVariables.Remove("SteamAppId");
        start.EnvironmentVariables.Remove("SteamGameId");
        start.EnvironmentVariables.Remove("SteamOverlayGameId");
        start.CreateNoWindow=hidden;
        if(hidden) start.WindowStyle=ProcessWindowStyle.Hidden;
        return start;
    }
    static string Call(string exe,string args) {
        var start=Child(exe,args,true);
        start.RedirectStandardError=true; start.RedirectStandardOutput=true;
        start.StandardErrorEncoding=Encoding.UTF8;start.StandardOutputEncoding=Encoding.UTF8;
        using(var p=Process.Start(start)) {
            var stdout=p.StandardOutput.ReadToEndAsync();
            var stderr=p.StandardError.ReadToEndAsync();
            p.WaitForExit();
            string output=stdout.Result+stderr.Result;
            if(p.ExitCode!=0) throw new IOException(exe+" 运行失败。\r\n"+output);
            return output;
        }
    }
static bool Complete(string dir,string plugin) {
        return new[]{"THMHJ.exe","THMHJ.exe.config",plugin,"custom.ini","Content/Data/4.xna","Microsoft.Xna.Framework.dll"}
            .All(f=>File.Exists(Path.Combine(dir,f)));
    }
    string Prepare() {
        Directory.SetCurrentDirectory(Root);
        if(!File.Exists("THMHJ.exe")|| !Directory.Exists("Content"))
            throw new IOException("请将压缩包完整解压到游戏根目录，让「春雪联机.exe」与 THMHJ.exe 并排放置。");
        string baseFile=Path.Combine(Root,"THMHJ.exe");
        var backup=Path.Combine(Root,"SpringDodge","Original","THMHJ.exe");
        string stamp=Hash(baseFile);
        if(stamp!=Expected&&stamp!=Offline&&File.Exists(backup)&&File.Exists(backup+".installed.sha256")&&File.ReadAllText(backup+".installed.sha256")==stamp){
            baseFile=backup;stamp=Hash(baseFile);
        }
        bool portable=stamp==Offline;
        if(!portable&&Hash("THMHJ.exe")!=Expected&&stamp!=Expected)throw new IOException("当前游戏版本不匹配，原版文件未修改。");
        if(!Directory.Exists(Mod))throw new IOException("请完整解压 SpringPair 文件夹。");
        string dir=Path.Combine(Root,"SpringLocal","Game");
        if(portable)dir=Root.TrimEnd('\\');
        else if(clean || !Complete(dir,"LocalWing.dll")){
            dir=Path.Combine(Root,"SpringSyncMod","Host");
            if(clean || !Complete(dir,"SpringWing.dll")){
                dir=Path.Combine(Mod,"Host");
                string flag=Path.Combine(Mod,"installed.txt");
                if(!File.Exists(flag)||!Complete(dir,"SpringWing.dll")||File.ReadAllText(flag)!=Expected){
                    Status("正在准备游戏副本，首次运行需要约 410 MB 空间。\r\n请稍候，原版文件和已有进度会保留。");
                    Call("Prepare.exe","");
                    File.WriteAllText(flag,Expected);
                }
            }
        }
        Status("正在加载多人选机与房间菜单…");
        File.WriteAllText(Path.Combine(Mod,"steam_appid.txt"),"480",new UTF8Encoding(false));
        var custom=Path.Combine(Root,"custom.exe");
        bool settings=File.Exists(custom);
        Call("PairBuild.exe","\""+dir+"\""+(settings?" \""+custom+"\"":portable?" -":"")+(portable?" \""+baseFile+"\"":""));
        var run=Child(Path.Combine(dir,settings&&!unattended?"PairSettings.exe":"PairGame.exe"),"",unattended && test!="spawn");
        run.WorkingDirectory=dir;
        run.EnvironmentVariables.Remove("SPRING_LINK");
        run.EnvironmentVariables.Remove("PAIR_PROBE");
        run.EnvironmentVariables["SPRING_PAIR_ROOT"]=Root;
        var log=Path.Combine(Mod,"probe.txt");
        if(unattended) {
            File.WriteAllText(log,"");
            run.EnvironmentVariables["PAIR_PROBE"]=test;
        }
        using(var child=Process.Start(run)){
            if(unattended){
                if(!child.WaitForExit(32000)){ child.CloseMainWindow();throw new IOException("启动检查超时。"); }
                var result=File.ReadAllText(log);
                if(child.ExitCode!=0||!result.Contains(test=="room"?"room=True":test=="spawn"?"spawn GAME 92":"title=ENTRANCE"))
                    throw new IOException("启动检查未通过。"+result);
                return dir+Environment.NewLine+result;
            }
        }
        return "";
    }
    async void Run(object sender,EventArgs e) {
        try {
            string log=await Task.Run(new Func<string>(Prepare));
            if(unattended) File.WriteAllText(Path.Combine(Mod,"verification.log"),log+"OK "+DateTime.Now.ToString("s"));
        } catch(Exception ex) {
            Environment.ExitCode=1;
            if(unattended) {try {File.WriteAllText(Path.Combine(Mod,"verification.log"),ex.ToString());} catch {}}
            else MessageBox.Show(this,ex.Message,Caption,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        } finally { Close(); }
    }
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        bool first;
        using(var guard=new System.Threading.Mutex(true,@"Local\SpringPairBoot051",out first)) {
            if(!first) { Environment.ExitCode=2; return; }
            Application.Run(new Boot(args));
        }
    }
}