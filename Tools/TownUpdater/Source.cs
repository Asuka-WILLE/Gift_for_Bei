using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TownUpdater
{
    internal static class Source
    {
        static string Git(string root, string args)
        {
            var exe = new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) }
                .Select(x => Path.Combine(x,"Git","cmd","git.exe")).FirstOrDefault(File.Exists);
            if (exe == null) throw new IOException("源码模式需要先安装 Git for Windows。");
            var info = new ProcessStartInfo(exe, "-c core.quotepath=false " + args) {
                WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            info.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
            using (var p = Process.Start(info))
            {
                var stdout = p.StandardOutput.ReadToEndAsync();
                var stderr = p.StandardError.ReadToEndAsync();
                p.WaitForExit();
                if (p.ExitCode != 0) throw new IOException("Git 操作失败。"+stderr.Result.Trim());
                return stdout.Result.Trim();
            }
        }

        static void Check(string root)
        {
            if (!Directory.Exists(Path.Combine(root,".git")) ||
                !File.Exists(Path.Combine(root,"TuanTuanTown","ProjectSettings","ProjectVersion.txt")))
                throw new IOException("请选择本项目的 Git 根目录，或用空文件夹首次下载源码。");
            if (Git(root,"remote get-url origin") != TownUpdate.Remote || Git(root,"branch --show-current") != "main")
                throw new IOException("仅支持官方仓库的 HTTPS origin 和 main 分支。");
            if (Git(root,"status --porcelain --untracked-files=normal") != "")
                throw new IOException("检测到本地改动，请先提交或暂存到 git stash 后再更新。");
            if (File.Exists(Path.Combine(root,"TuanTuanTown","Temp","UnityLockfile")))
                throw new IOException("请先关闭 Unity 2022.3.62f3 中的项目。");
        }

        internal static string Sync(string root, Action<string> report)
        {
            if (!Directory.EnumerateFileSystemEntries(root).Any())
            {
                report("首次下载 main 源码，请稍候…");
                Git(root,"clone --depth 1 --branch main --single-branch " + TownUpdate.Remote + " .");
                return "已下载源码 " + Git(root,"rev-parse --short HEAD");
            }
            Check(root);
            report("正在获取 GitHub main 最新提交…");
            Git(root,"fetch --no-tags " + TownUpdate.Remote + " refs/heads/main");
            string target = Git(root,"rev-parse FETCH_HEAD");
            if (!Regex.IsMatch(target,"^[0-9a-f]{40}$")) throw new IOException("无效的提交编号。");
            string head = Git(root,"rev-parse HEAD");
            if (head == target) return "源码已经是最新版本 " + head.Substring(0,8);
            if (Git(root,"merge-base HEAD " + target) != head)
                throw new IOException("本地存在独立提交，已停止自动替换。");
            Check(root);
            Git(root,"branch backup/town-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + " HEAD");
            Git(root,"merge --ff-only --no-overwrite-ignore " + target);
            if (Git(root,"rev-parse HEAD") != target) throw new IOException("更新结果不一致，请检查 Git 状态。");
            return "已更新源码至 " + target.Substring(0,8) + "。游戏需要在 Unity 2022.3.62f3 中重新打包。";
        }
    }
}
