using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace TownUpdater
{
    static class Verify
    {
        static void Require(bool result, string message)
        {
            if (!result) throw new Exception(message);
        }

        static void Reject(Action action)
        {
            try { action(); } catch (IOException) { return; }
            throw new Exception("Expected operation to stop");
        }

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args[0]=="--dirty") { Reject(()=>Source.Sync(args[1],Console.WriteLine)); Console.WriteLine("PASS dirty checkout protection"); return; }
            if (args[0]=="--source")
            {
                Console.WriteLine(Source.Sync(args[1],Console.WriteLine));
                return;
            }
            if (args[0]=="--online")
            {
                var latest = TownUpdate.Latest();
                Console.WriteLine(latest.tag_name+" "+latest.Package.digest);
                return;
            }
            var test = Path.Combine(Path.GetTempPath(),"TownUpdate-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(test);
            try
            {
                var root=Directory.CreateDirectory(Path.Combine(test,"模拟游戏")).FullName;
                var player=Path.Combine(root,TownUpdate.Game+".exe");
                File.WriteAllText(player,"old");
                var data=Directory.CreateDirectory(Path.Combine(root,TownUpdate.Game+"_Data")).FullName;
                File.WriteAllText(Path.Combine(data,"globalgamemanagers"),"old");
                File.WriteAllText(Path.Combine(root,"keep.txt"),"keep");
                string assetName="DaidaimengmengTuanTuanTown-v1.8.0-Win64.zip";
                var asset=new TownUpdate.Asset {
                    name=assetName, size=146169514, digest="sha256:"+new string('0',64),
                    browser_download_url="https://github.com/"+TownUpdate.Repo+"/releases/download/v1.8.0/"+assetName
                };
                var release=new TownUpdate.Release {tag_name="v1.8.0",assets=new[]{asset}};
                Reject(()=>TownUpdate.Install(root,release,Console.WriteLine,args[0]));
                Require(File.ReadAllText(player)=="old","Corrupt update changed game");
                var invalid=Path.Combine(test,"invalid.zip");
                using(var zip=ZipFile.Open(invalid,ZipArchiveMode.Create)) zip.CreateEntry("Daidaimengmeng_Win64/../outside.txt");
                Reject(()=>TownUpdate.Extract(invalid,Path.Combine(test,"invalid")));
                var missing=Directory.CreateDirectory(Path.Combine(test,"partial")).FullName;
                File.WriteAllText(Path.Combine(missing,TownUpdate.Marker),"new");
                Reject(()=>TownUpdate.Swap(root,missing));
                Require(File.ReadAllText(player)=="old" && Directory.Exists(data) && TownUpdate.Installed(root)=="","Rollback failed");
                asset.digest="sha256:de1e13a82a1f5ae3482024d6808f3ecd234c5535fbf50620f47cb2b9217c500a";
                var backup=TownUpdate.Install(root,release,Console.WriteLine,args.Contains("--download") ? null : args[0]);
                Require(File.ReadAllText(Path.Combine(backup,TownUpdate.Game+".exe"))=="old","Missing backup");
                Require(File.Exists(Path.Combine(data,"Managed","TuanTuanTown.GridBuilding.dll")) &&
                    File.Exists(Path.Combine(root,"keep.txt")) && TownUpdate.Installed(root)=="v1.8.0","Invalid replacement");
                File.WriteAllText(Path.Combine(root,TownUpdate.Marker),"v1.8.0+local");
                TownUpdate.Install(root,release,Console.WriteLine,"missing.zip");
                Require(TownUpdate.Installed(root)=="v1.8.0+local","Local downgrade");
                Console.WriteLine("PASS release, hash rejection, path traversal, backup, rollback, preservation and version guard");
            }
            finally { Directory.Delete(test,true); }
        }
    }
}
