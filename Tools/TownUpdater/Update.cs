using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace TownUpdater
{
    internal static class TownUpdate
    {
        internal const string Repo = "Asuka-WILLE/Gift_for_Bei";
        internal const string Remote = "https://github.com/" + Repo + ".git";
        internal const string Game = "呆呆萌萌团团镇";
        internal const string Marker = "town-version.txt";
        static readonly string[] LegacyParts = { Game + ".exe", Game + "_Data", "MonoBleedingEdge", "TuanjiePlayer.dll", "TuanjieCrashHandler64.exe" };
        static readonly string[] Parts = { Game + ".exe", Game + "_Data", "MonoBleedingEdge", "UnityPlayer.dll", "UnityCrashHandler64.exe" };
        static readonly string[] Managed = Parts.Union(LegacyParts).Concat(new[]{Marker}).ToArray();

        internal sealed class Asset
        {
            public string name {get;set;}
            public string digest {get;set;}
            public string browser_download_url {get;set;}
            public long size {get;set;}
        }
        internal sealed class Release
        {
            public string tag_name {get;set;}
            public Asset[] assets {get;set;}
            public Asset Package
            {
                get
                {
                    var file = "DaidaimengmengTuanTuanTown-" + tag_name + "-Win64.zip";
                    var a = assets.SingleOrDefault(x => x.name == file);
                    if (a == null || a.size <= 0 || a.size > 2147483648L ||
                        !Regex.IsMatch(a.digest ?? "", @"\Asha256:[a-fA-F0-9]{64}\z") ||
                        a.browser_download_url != "https://github.com/" + Repo + "/releases/download/" + tag_name + "/" + file)
                        throw new IOException("发行包名称、地址或 SHA-256 信息不完整，未更新。");
                    return a;
                }
            }
        }

        internal static Version Parse(string tag)
        {
            if (!Regex.IsMatch(tag ?? "", @"\Av\d+\.\d+\.\d+(\+local)?\z"))
                throw new IOException("无法识别版本号 " + tag);
            return new Version(tag.Substring(1).Split('+')[0]);
        }

        static HttpWebRequest Request(string url)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "TuanTuanTown-Updater/1.0";
            r.Timeout = 30000;
            r.ReadWriteTimeout = 60000;
            return r;
        }

        internal static Release Latest()
        {
            using (var response = Request("https://api.github.com/repos/" + Repo + "/releases/latest").GetResponse())
            using (var input = new StreamReader(response.GetResponseStream()))
            {
                var release = new JavaScriptSerializer().Deserialize<Release>(input.ReadToEnd());
                Parse(release.tag_name);
                return release;
            }
        }

        internal static string Installed(string root)
        {
            var file = Path.Combine(root,Marker);
            if (!File.Exists(file)) return "";
            string v = File.ReadAllText(file).Trim();
            Parse(v);
            return v;
        }

        internal static void CheckRoot(string root)
        {
            if (Directory.Exists(Path.Combine(root,".git")) || Directory.Exists(Path.Combine(root,"TuanTuanTown","Assets")))
                throw new IOException("这里是源码目录。请选择含游戏 exe 的文件夹，或使用源码模式。");
            if (!File.Exists(Path.Combine(root, Game+".exe")) || !File.Exists(Path.Combine(root,Game+"_Data","globalgamemanagers")))
                throw new IOException("请选择已解压的游戏文件夹，里面应当有 " + Game + ".exe。");
            foreach (var name in Managed)
            {
                string path = Path.Combine(root,name);
                if ((Directory.Exists(path) || File.Exists(path)) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("游戏文件是链接，未更新。");
            }
            if (Process.GetProcessesByName(Game).Length != 0)
                throw new IOException("请先保存进度并退出游戏，再进行更新。");
        }

        internal static string Install(string root, Release release, Action<string> report, string localArchive = null)
        {
            CheckRoot(root);
            var current = Installed(root);
            if (current != "" && Parse(current) >= Parse(release.tag_name)) return "已是最新版本。";
            Asset asset = release.Package;
            string work = Path.Combine(root,".town-stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                string archive = localArchive ?? Path.Combine(work,"game.zip");
                if (localArchive == null)
                {
                    using (var response = Request(asset.browser_download_url).GetResponse())
                    using (var input = response.GetResponseStream())
                    using (var file = File.Create(archive))
                    {
                        if (response.ResponseUri.Scheme != "https") throw new IOException("下载连接异常。");
                        byte[] buf = new byte[131072];
                        int n, last = -1;
                        while ((n = input.Read(buf,0,buf.Length)) > 0)
                        {
                            file.Write(buf,0,n);
                            if (file.Length > asset.size) throw new IOException("下载大小异常。");
                            int percent = (int)(file.Length*100/asset.size);
                            if (percent != last) report("正在下载 " + release.tag_name + "   " + (last = percent) + "%");
                        }
                    }
                }
                report("正在核对发行包大小和 SHA-256…");
                using (var file = File.OpenRead(archive))
                using (var sha = SHA256.Create())
                {
                    if (file.Length != asset.size || !String.Equals("sha256:"+BitConverter.ToString(sha.ComputeHash(file)).Replace("-",""),asset.digest,StringComparison.OrdinalIgnoreCase))
                        throw new IOException("校验失败，原游戏未改动。");
                }
                report("正在解压并检查游戏文件…");
                string stage = Path.Combine(work,"new");
                bool legacy = Parse(release.tag_name).Major < 2;
                Extract(archive,stage,legacy);
                File.WriteAllText(Path.Combine(stage,Marker),release.tag_name);
                CheckRoot(root);
                if (Installed(root) != current) throw new IOException("本地版本已变化，请重新检查。");
                report("正在备份并替换游戏…");
                return Swap(root,stage,legacy);
            }
            finally
            {
                try { Directory.Delete(work,true); } catch (IOException) {} catch (UnauthorizedAccessException) {}
            }
        }

        internal static void Extract(string archive, string stage, bool legacy = false)
        {
            var parts = legacy ? LegacyParts : Parts;
            long total = 0;
            using (var zip = ZipFile.OpenRead(archive))
            foreach (var entry in zip.Entries)
            {
                string relative = entry.FullName.Replace('\\','/');
                if (relative.EndsWith("/")) continue;
                var segments = relative.Split('/');
                if (segments.Length < 2 || segments[0] != "Daidaimengmeng_Win64" ||
                    segments.Any(s => s.Length == 0 || s.EndsWith(".") || s.EndsWith(" ") || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
                    throw new IOException("压缩包中含无效路径。");
                if (!parts.Contains(segments[1])) continue;
                if (entry.Length > 4L*1024*1024*1024 - total) throw new IOException("解压内容超出上限。");
                total += entry.Length;
                string path = Path.Combine(stage,String.Join("\\",segments.Skip(1)));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                entry.ExtractToFile(path);
            }
            foreach (var part in parts)
            {
                string path = Path.Combine(stage,part);
                bool directory = part == Game+"_Data" || part == "MonoBleedingEdge";
                if (directory ? !Directory.Exists(path) : !File.Exists(path)) throw new IOException("发行包缺少 " + part);
            }
            if (!File.Exists(Path.Combine(stage,Game+"_Data","Managed","TuanTuanTown.GridBuilding.dll")) ||
                !File.Exists(Path.Combine(stage,Game+"_Data","globalgamemanagers")))
                throw new IOException("缺少游戏数据。");
        }

        static void Move(string from, string to)
        {
            if (Directory.Exists(from)) Directory.Move(from,to);
            else File.Move(from,to);
        }

        internal static string Swap(string root, string stage, bool legacy = false)
        {
            string backup = Path.Combine(root,"旧版备份",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(backup);
            var moved = new Stack<Tuple<string,string>>();
            try
            {
                foreach (var name in Managed)
                {
                    string src = Path.Combine(root,name), dest = Path.Combine(backup,name);
                    if (!File.Exists(src) && !Directory.Exists(src)) continue;
                    Move(src,dest);
                    moved.Push(Tuple.Create(dest,src));
                }
                foreach (var name in (legacy ? LegacyParts : Parts).Concat(new[]{Marker}).Reverse())
                {
                    string src = Path.Combine(stage,name), dest = Path.Combine(root,name);
                    Move(src,dest);
                    moved.Push(Tuple.Create(dest,src));
                }
                return backup;
            }
            catch
            {
                bool failed = false;
                foreach (var item in moved)
                {
                    try { Move(item.Item1,item.Item2); }
                    catch (Exception) { failed = true; }
                }
                if (failed) throw new IOException("回滚未完成，请保留游戏目录并检查备份 " + backup);
                throw new IOException("替换失败，已还原原版。请关闭游戏及占用文件的程序。");
            }
        }
    }
}
