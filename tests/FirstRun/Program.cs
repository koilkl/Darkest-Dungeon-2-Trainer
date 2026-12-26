using DD2Trainer;

if (args.Length!=2) throw new ArgumentException("参数：官方 Mac 和 Windows 框架 ZIP");
foreach (bool mac in new[]{true,false})
{
    var temp=Directory.CreateTempSubdirectory("DD2-setup-test-");
    try
    {
        var steam=Path.Combine(temp.FullName,"Steam");
        var lib=Path.Combine(temp.FullName,"Game Library");
        var apps=Path.Combine(lib,"steamapps");
        var game=Path.Combine(apps,"common","Darkest Dungeon® II");
        var exe=Path.Combine(game,mac?"Darkest Dungeon II.app/Contents/MacOS/Darkest Dungeon II":"Darkest Dungeon II.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        File.WriteAllText(exe,"fixture");
        Directory.CreateDirectory(Path.Combine(steam,"steamapps"));
        File.WriteAllText(Path.Combine(steam,"steamapps","libraryfolders.vdf"),$"\"path\" \"{lib}\"");
        File.WriteAllText(Path.Combine(apps,"appmanifest_1940340.acf"),"\"installdir\" \"Darkest Dungeon® II\"");
        if(FirstRun.Locate(steam,mac,null)!=game) throw new Exception("未能找到非默认游戏库");
        using var zip=File.OpenRead(args[mac?0:1]);
        var marker=Path.Combine(game,mac?"libdoorstop.dylib":"winhttp.dll");
        File.WriteAllText(marker,"keep");
        try { FirstRun.Prepare(game,mac,zip); throw new Exception("未拒绝覆盖未知组件"); }
        catch(IOException) { if(File.ReadAllText(marker)!="keep") throw; }
        File.Delete(marker);
        FirstRun.Prepare(game,mac,zip);
        var config=Path.Combine(game,mac?"run_bepinex.sh":"doorstop_config.ini");
        var expected=File.ReadAllText(config)+"\n;existing configuration";
        File.WriteAllText(config,expected);
        zip.Position=0;
        FirstRun.Prepare(game,mac,zip);
        if(File.ReadAllText(config)!=expected) throw new Exception("覆盖了已有配置");
        Console.WriteLine($"{(mac?"macOS":"Windows")}：发现外置库、保护冲突文件、全新安装、重复安装均通过。");
    }
    finally { temp.Delete(true); }
}
