using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TownUpdater
{
    internal sealed class Window : Form
    {
        readonly ComboBox mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly TextBox path = new TextBox { ReadOnly = true, BackColor = Color.White };
        readonly Label info = new Label(), status = new Label();
        readonly Button browse = new Button(), check = new Button(), launch = new Button();
        readonly ProgressBar bar = new ProgressBar();
        bool busy;
        string gameRoot = AppDomain.CurrentDomain.BaseDirectory, sourceRoot = "";
        bool Player { get { return mode.SelectedIndex == 0; } }

        T Put<T>(T widget, string text, int x, int y, int w, int h) where T:Control
        {
            widget.Text=text;
            widget.SetBounds(x,y,w,h);
            Controls.Add(widget);
            return widget;
        }

        Window()
        {
            Text="小团镇更新器";
            Font=new Font("Microsoft YaHei UI",10);
            ForeColor=Color.FromArgb(43,72,67);
            BackColor=Color.FromArgb(253,249,237);
            AutoScaleMode=AutoScaleMode.Font;
            ClientSize=new Size(602,355);
            StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;
            Put(new Label(),Text,25,20,300,45).Font=new Font(Font.FontFamily,19,FontStyle.Bold);
            Put(mode,"",379,23,195,30);
            mode.Items.AddRange(new object[]{"玩家版 · 游戏更新","开发版 · 源码更新"});
            Put(info,"",28,74,548,51);
            Put(path,"",28,130,446,30);
            Put(browse,"选择目录",480,127,94,32);
            Put(status,"",28,182,546,52);
            Put(bar,"",28,241,546,6);
            Put(check,"检查更新",28,275,352,48);
            check.FlatStyle=FlatStyle.Flat;
            check.BackColor=Color.FromArgb(32,114,94);
            check.ForeColor=Color.White;
            Put(launch,"启动游戏",393,275,181,48);
            browse.Click += delegate {
                using (var f = new FolderBrowserDialog { Description=Player ? "选择含游戏 exe 的目录" : "选择 Git 根目录或空文件夹",SelectedPath=path.Text })
                {
                    if (f.ShowDialog(this)!=DialogResult.OK) return;
                    if (Player) gameRoot=f.SelectedPath; else sourceRoot=f.SelectedPath;
                    RefreshPath();
                }
            };
            launch.Click += delegate {
                try
                {
                    TownUpdate.CheckRoot(path.Text);
                    Process.Start(new ProcessStartInfo(Path.Combine(path.Text,TownUpdate.Game+".exe")){WorkingDirectory=path.Text});
                    Close();
                }
                catch (Exception e) { status.Text=e.Message; }
            };
            FormClosing += delegate(object sender,FormClosingEventArgs e) { if (busy && e.CloseReason == CloseReason.UserClosing) e.Cancel=true; };
            check.Click += async delegate { await Run(); };
            mode.SelectedIndexChanged += delegate { RefreshPath(); };
            mode.SelectedIndex=0;
        }

        void RefreshPath()
        {
            path.Text=Player ? gameRoot : sourceRoot;
            info.Text=Player ? "从 GitHub 获取最新 Windows 正式版。更新前请退出游戏。\n原文件将保留在「旧版备份」，玩家存档不受影响。" :
                "从 GitHub 同步 main 分支。请选择干净的 Git 工作区或空目录。\n需要 Git for Windows。源码更新后需重新编译游戏。";
            check.Text=Player ? "检查更新" : "下载或更新源码";
            launch.Visible=Player;
            launch.Enabled=Player && File.Exists(Path.Combine(path.Text,TownUpdate.Game+".exe"));
            try
            {
                string v=Player ? TownUpdate.Installed(path.Text) : "";
                status.Text=Player ? (launch.Enabled ? (v=="" ? "本地版本未标记，更新前会提示确认。" : "本地版本   "+v.Replace("+local","（本地修复版）")) : "请选择游戏所在目录。") : "目标仓库   "+TownUpdate.Repo;
            }
            catch(Exception e) {status.Text=e.Message;}
        }

        async Task Run()
        {
            string root=path.Text;
            if (!Directory.Exists(root)) { status.Text="请先选择目录。"; return; }
            busy=true;
            mode.Enabled=browse.Enabled=check.Enabled=launch.Enabled=false;
            bar.Style=ProgressBarStyle.Marquee;
            IProgress<string> progress=new Progress<string>(s=>status.Text=s);
            try
            {
                if (!Player)
                {
                    status.Text="正在检查源码目录…";
                    status.Text=await Task.Run(()=>Source.Sync(root,progress.Report));
                    return;
                }
                TownUpdate.CheckRoot(root);
                string v=TownUpdate.Installed(root);
                status.Text="正在连接 GitHub…";
                var release=await Task.Run(()=>TownUpdate.Latest());
                if (v!="" && TownUpdate.Parse(v)>=TownUpdate.Parse(release.tag_name))
                {
                    status.Text="已是最新版本。GitHub 最新正式版为 "+release.tag_name+"。";
                    return;
                }
                string question=(v=="" ? "当前版本未知，可能比线上版本新。":"当前版本为 "+v+"。")+
                    "\n下载并替换为 "+release.tag_name+"（"+(release.Package.size/1048576)+" MB）？\n\n"+root;
                if (MessageBox.Show(this,question,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                { status.Text="已取消，没有修改游戏。"; return; }
                string backup=await Task.Run(()=>TownUpdate.Install(root,release,progress.Report));
                status.Text="已更新至 "+release.tag_name+"。备份见「旧版备份」下的 "+Path.GetFileName(backup)+"。";
            }
            catch (Exception e) { status.Text=e.Message; MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning); }
            finally
            {
                busy=false;
                bar.Style=ProgressBarStyle.Blocks;
                mode.Enabled=browse.Enabled=check.Enabled=true;
                launch.Enabled=File.Exists(Path.Combine(root,TownUpdate.Game+".exe"));
            }
        }

        [STAThread]
        static void Main()
        {
            bool first;
            using(var guard=new Mutex(true,@"Local\TuanTuanTownUpdater",out first))
            {
                if (!first) {MessageBox.Show("更新器已经打开。");return;}
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Window());
            }
        }
    }
}
