using System.IO.Compression;
using System.Reflection;
using System.Text.RegularExpressions;

namespace DD2Trainer;

internal static class FirstRun
{
    internal static bool IsGame(string path, bool mac) => File.Exists(Path.Combine(path,
        mac ? "Darkest Dungeon II.app/Contents/MacOS/Darkest Dungeon II" : "Darkest Dungeon II.exe"));

    internal static string Locate(string steam, bool mac, string? saved)
    {
        if (saved != null && IsGame(saved,mac)) return saved;
        var libraries = new List<string> { steam };
        var index = Path.Combine(steam,"steamapps","libraryfolders.vdf");
        if (File.Exists(index))
            foreach (Match m in Regex.Matches(File.ReadAllText(index), "\"path\"\\s*\"([^\"]+)\""))
                libraries.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        foreach (var lib in libraries.Distinct())
        {
            var apps=Path.Combine(lib,"steamapps");
            var manifest=Path.Combine(apps,"appmanifest_1940340.acf");
            if (!File.Exists(manifest)) continue;
            var dir=Regex.Match(File.ReadAllText(manifest),"\"installdir\"\\s*\"([^\"]+)\"").Groups[1].Value;
            if (dir.Length==0 || Path.GetFileName(dir)!=dir) continue;
            var path=Path.Combine(apps,"common",dir);
            if(IsGame(path,mac)) return path;
        }
        return Path.Combine(steam,"steamapps","common",mac?"Darkest Dungeon® II":"Darkest Dungeon II");
    }

    // 框架是否已经装好（BepInEx 5）。已装好就不需要内置安装包，也就不必为了开游戏去读 runtime.zip。
    internal static bool Installed(string game, bool mac)
    {
        if(!IsGame(game,mac)) return false;
        var root=Path.Combine(game,"BepInEx");
        try
        {
            return File.Exists(Path.Combine(root,"core","BepInEx.Preloader.dll"))
                && File.Exists(Path.Combine(game,mac?"libdoorstop.dylib":"winhttp.dll"))
                && File.Exists(Path.Combine(game,mac?"run_bepinex.sh":"doorstop_config.ini"))
                && File.Exists(Path.Combine(root,"core","BepInEx.dll"))
                && AssemblyName.GetAssemblyName(Path.Combine(root,"core","BepInEx.dll")).Version?.Major==5;
        }
        catch { return false; }
    }

    internal static void Prepare(string game, bool mac, Stream archive)
    {
        if(!IsGame(game,mac)) throw new IOException("请选择 Steam 中《暗黑地牢 II》的游戏文件夹。");
        var root=Path.Combine(game,"BepInEx");
        var preloader=Path.Combine(root,"core","BepInEx.Preloader.dll");
        var loader=Path.Combine(game,mac?"libdoorstop.dylib":"winhttp.dll");
        var config=Path.Combine(game,mac?"run_bepinex.sh":"doorstop_config.ini");
        if(Installed(game,mac)) return;
        if(Directory.Exists(root) || File.Exists(loader) || File.Exists(config) || File.Exists(Path.Combine(game,".doorstop_version")))
            throw new IOException("检测到不完整或不兼容的旧框架，未覆盖。请先备份原安装并修复 BepInEx 5。");

        var staged=Directory.CreateTempSubdirectory("DD2Trainer-");
        var copied=new List<string>();
        try
        {
            ZipFile.ExtractToDirectory(archive,staged.FullName);
            foreach(var src in Directory.EnumerateFiles(staged.FullName,"*",SearchOption.AllDirectories))
            {
                var name=Path.GetRelativePath(staged.FullName,src);
                if(name=="changelog.txt") continue;
                var dest=Path.Combine(game,name);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(src,dest,false);
                copied.Add(dest);
            }
            if(!File.Exists(preloader) || !File.Exists(loader) || !File.Exists(config))
                throw new IOException("内置框架不完整，请重新下载。");
        }
        catch
        {
            foreach(var file in copied) File.Delete(file);
            foreach(var dir in new[]{Path.Combine(root,"core"),root})
                if(Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
            throw;
        }
        finally { staged.Delete(true); }
    }
}
