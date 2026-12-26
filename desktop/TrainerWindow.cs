using System.Diagnostics;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace DD2Trainer;

// 桌面端只做四件事：启动游戏、选游戏路径、显示连接状态、打开/收起游戏内面板。
// 具体作弊功能全部在游戏里的「小助手」面板上，这里不再重复。
internal sealed class TrainerWindow : Window
{
    private const string Version = "1.0.0";
    private const string Repo = "https://github.com/koilkl/Darkest-Dungeon-2-Trainer";

    // GitHub 官方 Octocat 轮廓，直接画成矢量图标，免去外部图片资源。
    private const string GitHubMark =
        "M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49" +
        "-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82" +
        ".72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15" +
        "-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27.68 0 1.36.09 2 .27 1.53-1.04 2.2-.82 2.2-.82" +
        ".44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48" +
        " 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.01 8.01 0 0 0 16 8c0-4.42-3.58-8-8-8z";

    private static readonly bool Mac = OperatingSystem.IsMacOS();
    private static readonly string Steam = Mac
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Application Support/Steam")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
    private static readonly string SettingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DD2Trainer");
    private static readonly string Preference = Path.Combine(SettingsDir, "game.txt");
    private static readonly string LanguagePath = Path.Combine(SettingsDir, "language.txt");
    private static readonly string LaunchLog = Path.Combine(SettingsDir, "launch.log");

    private static void Log(string line)
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            File.AppendAllText(LaunchLog, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}{Environment.NewLine}");
        }
        catch { }
    }

    private static readonly IBrush Bg = Brush("#12181A");
    private static readonly IBrush Panel = Brush("#1B2426");
    private static readonly IBrush Stroke = Brush("#27332F");
    private static readonly IBrush Cream = Brush("#EDE7DA");
    private static readonly IBrush Quiet = Brush("#94A39B");
    private static readonly IBrush Gold = Brush("#C8A15A");
    private static readonly IBrush Ink = Brush("#14191A");
    private static readonly IBrush Ok = Brush("#7FBF8F");
    private static readonly IBrush Warn = Brush("#E0B25C");
    private static readonly IBrush Bad = Brush("#D98B7F");

    private string game = "";
    private string session = "";
    private bool online, english, busy, refreshing;
    private string steamMsg = "";

    private readonly TextBlock status = new() { FontSize = 13, Foreground = Cream, VerticalAlignment = VerticalAlignment.Center };
    private readonly Ellipse dot = new() { Width = 9, Height = 9, Fill = Warn, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock hint = new() { FontSize = 12, Foreground = Quiet, TextWrapping = TextWrapping.Wrap };
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<Action> labels = new();

    private Button startButton = null!, panelButton = null!, zhButton = null!, enButton = null!;

    private string L(string zh, string en) => english ? en : zh;

    private void Bind(Action apply) { labels.Add(apply); apply(); }

    private static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));

    private static TextBlock Text(string text, double size = 13, IBrush? brush = null, FontWeight weight = FontWeight.Normal) => new()
    {
        Text = text, FontSize = size, Foreground = brush ?? Cream, FontWeight = weight,
        TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
    };

    private TextBlock Bound(string zh, string en, double size = 12, IBrush? brush = null, FontWeight weight = FontWeight.Normal)
    {
        var block = Text("", size, brush, weight);
        Bind(() => block.Text = L(zh, en));
        return block;
    }

    private static Button MakeButton(string text, bool primary = false)
    {
        var button = new Button
        {
            Content = Text(text, 13, primary ? Ink : Cream, primary ? FontWeight.SemiBold : FontWeight.Normal),
            Background = primary ? Gold : Bg,
            BorderBrush = primary ? Gold : Stroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 8, 14, 8),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        return button;
    }

    private Button BoundButton(string zh, string en, Func<Task> action, bool primary = false)
    {
        var button = MakeButton("", primary);
        Bind(() => ((TextBlock)button.Content!).Text = L(zh, en));
        button.Click += async (_, _) => await Guard(action);
        return button;
    }

    public TrainerWindow()
    {
        try { game = FirstRun.Locate(Steam, Mac, File.Exists(Preference) ? File.ReadAllText(Preference) : null); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        try { english = File.ReadAllText(LanguagePath).Trim() == "en"; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        Background = Bg;
        Width = 660;
        Height = 252;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Bind(() => Title = L("暗黑地牢2小助手", "DD2 Companion"));

        Content = Build();
        ApplyLanguageVisuals();
        timer.Tick += (_, _) => { Beat(); Refresh(); };
        Opened += (_, _) => CenterOnScreen();
        Closed += (_, _) => timer.Stop();
        Refresh();
        TrySteamInject();
        Refresh();
        timer.Start();
    }

    // 给游戏端一个「桌面窗口还活着」的心跳：它一停，游戏里的浮窗就自己收起，
    // 不会出现「外面的修改器关了、游戏里那层还挂在屏幕上关不掉」。
    private void Beat()
    {
        try
        {
            if (!Ready) return;
            var dir = Path.Combine(game, "BepInEx", "TrainerLink");
            if (!Directory.Exists(dir)) return;
            var file = Path.Combine(dir, "app");
            if (!File.Exists(file)) File.WriteAllText(file, "desktop");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void CenterOnScreen()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen == null) return;
        var area = screen.WorkingArea;
        var width = (int)(Width * screen.Scaling);
        var height = (int)(Height * screen.Scaling);
        Position = new PixelPoint(
            area.X + Math.Max(0, (area.Width - width) / 2),
            area.Y + Math.Max(0, (area.Height - height) / 2));
    }

    // ---------------- 界面 ----------------

    private Control Build()
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var titles = new StackPanel { Spacing = 2 };
        titles.Children.Add(Bound("暗黑地牢2小助手", "DD2 Companion", 20, Cream, FontWeight.SemiBold));
        titles.Children.Add(Bound("Darkest Dungeon II Companion · v" + Version, "Darkest Dungeon II Companion · v" + Version, 12, Quiet));
        header.Children.Add(titles);

        zhButton = Segment("中文");
        enButton = Segment("English");
        zhButton.Click += (_, _) => ApplyLanguage(false);
        enButton.Click += (_, _) => ApplyLanguage(true);
        var lang = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center,
            Children = { zhButton, enButton }
        };
        Grid.SetColumn(lang, 1);
        header.Children.Add(lang);

        // 三个按钮统一宽度，横排时始终对齐；文案按游戏官方中文用词。
        startButton = BoundButton("启动游戏", "Launch game", StartGame, true);
        var choose = BoundButton("游戏路径", "Game path", ChooseGame);
        panelButton = BoundButton("打开面板", "Show panel", TogglePanel);
        foreach (var button in new[] { startButton, choose, panelButton }) { button.Width = 128; button.Padding = new Thickness(8, 8, 8, 8); }
        ((TextBlock)startButton.Content!).Text = L("启动游戏", "Launch game");

        var dotBox = new Grid { Width = 11, Margin = new Thickness(12, 0, 6, 0), Children = { dot } };
        var barGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto,*,Auto") };
        Grid.SetColumn(startButton, 0);
        Grid.SetColumn(choose, 1);
        Grid.SetColumn(dotBox, 2);
        Grid.SetColumn(status, 3);
        Grid.SetColumn(panelButton, 5);
        choose.Margin = new Thickness(8, 0, 0, 0);
        foreach (var child in new Control[] { startButton, choose, dotBox, status, panelButton }) barGrid.Children.Add(child);

        var pathLine = new TextBlock
        {
            FontSize = 11, Foreground = Quiet, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 10, 0, 0)
        };
        Bind(() => pathLine.Text = (Ready ? L("游戏路径：", "Game path: ") : L("未找到游戏：", "Not found: ")) + (game.Length == 0 ? "—" : game));

        var body = new StackPanel
        {
            Spacing = 4,
            Children = { barGrid, pathLine, hint }
        };

        var card = new Border
        {
            Background = Panel, BorderBrush = Stroke, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12), Padding = new Thickness(16), Child = body
        };

        var root = new StackPanel { Spacing = 16, Margin = new Thickness(22, 20, 22, 18), Children = { header, card, Footer() } };
        return root;
    }

    private Control Dot() => new Grid { Width = 11, Children = { dot } };

    private Button Segment(string text)
    {
        var button = new Button
        {
            Content = Text(text, 12, Quiet), Background = Brushes.Transparent, BorderThickness = new Thickness(1),
            BorderBrush = Stroke, CornerRadius = new CornerRadius(999), Padding = new Thickness(12, 4, 12, 4)
        };
        return button;
    }

    private static void Paint(Button button, bool active)
    {
        button.Background = active ? Gold : Brushes.Transparent;
        button.BorderBrush = active ? Gold : Stroke;
        if (button.Content is TextBlock block) block.Foreground = active ? Ink : Quiet;
    }

    private Control Footer()
    {
        var left = Bound("v" + Version + " · made by koilkl", "v" + Version + " · made by koilkl", 11, Quiet);
        var github = new Button
        {
            Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(4),
            Content = new ShapePath
            {
                Data = Geometry.Parse(GitHubMark), Fill = Quiet, Width = 16, Height = 16, Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            }
        };
        github.Click += (_, _) => Process.Start(new ProcessStartInfo(Repo) { UseShellExecute = true });
        ToolTip.SetTip(github, Repo);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        grid.Children.Add(left);
        Grid.SetColumn(github, 1);
        grid.Children.Add(github);
        return grid;
    }

    // ---------------- 语言 ----------------

    private void ApplyLanguageVisuals()
    {
        foreach (var apply in labels) apply();
        Paint(zhButton, !english);
        Paint(enButton, english);
    }

    private void ApplyLanguage(bool en)
    {
        english = en;
        ApplyLanguageVisuals();
        try
        {
            Directory.CreateDirectory(SettingsDir);
            File.WriteAllText(LanguagePath, en ? "en" : "zh");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        PushLanguage();
        Refresh();
    }

    // ---------------- 状态 ----------------

    private static bool SteamRunning() => Process.GetProcessesByName(Mac ? "steam_osx" : "steam").Length > 0;

    private bool Ready => FirstRun.IsGame(game, Mac);

    private void Refresh()
    {
        if (refreshing) return;
        refreshing = true;
        try
        {
            string active = "";
            try
            {
                var file = Path.Combine(game, "BepInEx", "TrainerLink", "session");
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < TimeSpan.FromSeconds(5))
                {
                    var id = File.ReadAllText(file).Trim();
                    if (Guid.TryParseExact(id, "N", out _)) active = id;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }

            if (active != session)
            {
                session = active;
                // 连上的瞬间把语言同步给游戏，不用去改配置文件。
                if (online || session.Length != 0) PushLanguage();
            }
            online = session.Length != 0;
            if (online) PullLanguage();

            dot.Fill = online ? Ok : Ready ? Warn : Bad;
            status.Text = online
                ? L("已连接", "Connected")
                : Ready ? L("游戏未连接", "Not connected") : L("未找到游戏", "Game not found");

            panelButton.IsEnabled = online && !busy;
            ((TextBlock)startButton.Content!).Text = online ? L("游戏运行中", "Game running") : L("启动游戏", "Launch game");
            startButton.IsEnabled = !busy && !online;

            hint.Foreground = Quiet;
            hint.Text = online
                ? L("所有功能都在游戏里的「小助手」面板：左上角徽章、F8 或上面的「打开面板」。",
                    "Everything lives in the in-game panel: top-left badge, F8, or Show panel above.")
                : steamMsg.Length > 0
                    ? steamMsg
                : Ready
                    ? L("首次启动会自动装好组件；Steam 需先登录。",
                        "First launch installs the components. Sign in to Steam first.")
                    : L("选一次游戏路径，之后会记住。", "Pick the game path once; it is remembered.");
        }
        finally { refreshing = false; }
    }

    /// <summary>游戏里切了语言，桌面端跟着变，别各说各的。</summary>
    private void PullLanguage()
    {
        try
        {
            var path = Path.Combine(game, "BepInEx", "TrainerLink", "ui-language");
            if (!File.Exists(path)) return;
            var lang = File.ReadAllText(path).Trim();
            if (lang != "zh" && lang != "en") return;
            var en = lang == "en";
            if (en == english) return;
            english = en;
            File.WriteAllText(LanguagePath, lang);
            ApplyLanguageVisuals();
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void PushLanguage()
    {
        try
        {
            var link = Path.Combine(game, "BepInEx", "TrainerLink");
            var dest = Path.Combine(link, "ui-language");
            var tmp = dest + Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp, english ? "en" : "zh");
            File.Move(tmp, dest, true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (ArgumentException) { }
    }

    private async Task Guard(Func<Task> action)
    {
        if (busy) return;
        busy = true; Refresh();
        try { await action(); }
        catch (Exception e) { hint.Text = e.Message; hint.Foreground = Bad; }
        finally { busy = false; Refresh(); }
    }

    // ---------------- 操作 ----------------

    private async Task ChooseGame()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = L("选择 Steam 里的游戏安装目录", "Choose the game's Steam folder")
        });
        var path = folders.FirstOrDefault()?.TryGetLocalPath();
        if (path == null) return;
        if (Mac && path.EndsWith("Darkest Dungeon II.app", StringComparison.Ordinal)) path = Path.GetDirectoryName(path)!;
        if (!FirstRun.IsGame(path, Mac)) throw new IOException(L("这里没有《暗黑地牢2》，请选游戏安装文件夹。", "Game not found here. Pick the Darkest Dungeon II folder."));
        game = path;
        Directory.CreateDirectory(SettingsDir);
        File.WriteAllText(Preference, path);
        session = "";
        TrySteamInject();
        Refresh();
    }

    private void TrySteamInject()
    {
        try
        {
            steamMsg = SteamInject.Ensure(game, Mac) switch
            {
                SteamInject.Result.Applied => L("已设置：以后从 Steam 直接启动也带面板。",
                    "Done: launching straight from Steam now loads the panel."),
                SteamInject.Result.Already => L("Steam 直接启动已经带面板。",
                    "Steam launch already loads the panel."),
                SteamInject.Result.SteamRunning => L("Steam 正在运行：完全退出 Steam 后再打开本工具，我就把「Steam 直开也带面板」设好。",
                    "Steam is running: quit Steam, reopen this tool, and I'll set Steam launches to load the panel."),
                _ => ""
            };
            if (steamMsg.Length > 0) Log("steam inject: " + steamMsg);
        }
        catch (Exception e) { Log("steam inject failed: " + e.Message); }
    }

    private async Task StartGame()
    {
        Log($"click launch · online={online} ready={Ready} game=\"{game}\" steam={SteamRunning()} mac={Mac}");
        try { await StartGameCore(); }
        catch (Exception e) { Log("失败 / failed: " + e); throw; }
    }

    private async Task StartGameCore()
    {
        if (online) { await Send("panel"); return; }
        if (!SteamRunning())
        {
            // Steam 没起来时先把 Steam 拉起来，等它就绪再继续，不用让人再点一次。
            hint.Text = L("正在打开 Steam…", "Opening Steam…");
            Process.Start(new ProcessStartInfo("steam://open/main") { UseShellExecute = true });
            for (int i = 0; i < 60 && !SteamRunning(); i++) await Task.Delay(1000);
            if (!SteamRunning()) throw new IOException(L("Steam 没有起来，请先手动登录 Steam。", "Steam did not start. Sign in to Steam first."));
        }
        if (!Ready) { await ChooseGame(); if (!Ready) return; }
        var exe = Path.Combine(game, Mac ? "run_bepinex.sh" : "Darkest Dungeon II.exe");
        var running = Process.GetProcessesByName("Darkest Dungeon II");
        if (running.Length != 0)
        {
            // 强杀再拉起会让 Steam 自己重启一个没插件的实例，表现就是黑屏/卡死。
            // 这里不再替用户杀进程，只提示。
            Log("instance already running, ask user to quit: " + running.Length);
            throw new IOException(L("游戏已经在运行。请先在游戏里正常退出，再点「启动游戏」，否则会卡在黑屏。",
                "The game is already running. Quit it normally first, then press Launch again."));
        }

        hint.Foreground = Quiet;
        hint.Text = L("正在准备游戏组件…", "Preparing game components…");
        if (FirstRun.Installed(game, Mac)) Log("framework present, skip prepare");
        else
        using (var archive = Assembly.GetExecutingAssembly().GetManifestResourceStream("runtime.zip") ?? throw new IOException(L("缺少内置运行框架，且这台机器上还没装 BepInEx 5。请装一次 BepInEx 5 或换完整发行包。", "Built-in runtime missing and BepInEx 5 is not installed here. Install BepInEx 5 once, or use the full release.")))
            await Task.Run(() => FirstRun.Prepare(game, Mac, archive));

        var plugins = Directory.CreateDirectory(Path.Combine(game, "BepInEx", "plugins")).FullName;
        var target = Path.Combine(plugins, "DD2Companion.dll");
        // 老版本留下的 DD2CheatCn.dll：必须删掉，否则两个插件同时加载、补丁打两遍，游戏会直接崩。
        try
        {
            var legacy = Path.Combine(plugins, "DD2CheatCn.dll");
            if (File.Exists(legacy)) { File.Delete(legacy); Log("legacy plugin removed: " + legacy); }
        }
        catch (Exception e) { Log("legacy plugin remove failed: " + e.Message); }
        // 只在没有插件时安装内置那份。
        // 以前是无条件覆盖：每次点启动都会把游戏目录里的插件换回「打这个 App 时的版本」，
        // 于是不管外面更新了多少次，一启动就被降级回去，功能看起来完全没变。
        if (!File.Exists(target))
        {
            var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream("bridge")!)
                using (var dest = File.Create(temp)) source.CopyTo(dest);
                File.Move(temp, target, true);
                Log("plugin installed: " + target);
            }
            finally { File.Delete(temp); }
        }
        else
        {
            Log("plugin exists, keep as-is: " + target);
        }

        // 一定要在新会话里起：否则游戏是启动器（乃至调起它的终端/助手会话）的子进程，
        // 那一层一暂停或退出，游戏就跟着被挂起/杀掉，表现就是"点启动就卡死、进不去"。
        ProcessStartInfo start;
        if (Mac)
        {
            start = new ProcessStartInfo("/usr/bin/python3") { WorkingDirectory = game, UseShellExecute = false };
            start.ArgumentList.Add("-c");
            start.ArgumentList.Add("import os,sys; os.setsid(); os.execv('/bin/sh',['/bin/sh']+sys.argv[1:])");
            start.ArgumentList.Add(exe);
            start.ArgumentList.Add(Path.Combine(game, "Darkest Dungeon II.app"));
            start.ArgumentList.Add("-allowEditorPrefs");
        }
        else
        {
            start = new ProcessStartInfo(exe) { WorkingDirectory = game, UseShellExecute = false };
            start.ArgumentList.Add("-allowEditorPrefs");
        }
        // 不带这两个变量时 Steamworks 会把进程当成“非 Steam 启动”并重启它，BepInEx 随即失效。
        start.Environment["SteamAppId"] = "1940340";
        start.Environment["SteamGameId"] = "1940340";
        Log("spawn: " + start.FileName + " " + string.Join(" ", start.ArgumentList));
        var proc = Process.Start(start);
        Log("spawned pid=" + (proc?.Id.ToString() ?? "null"));
        hint.Text = L("游戏正在启动，连上后会自动打开面板。", "Starting. The panel opens once connected.");

        for (int i = 0; i < 90; i++)
        {
            await Task.Delay(1000); Refresh();
            if (!online) continue;
            await Send("overlay");
            return;
        }
        // 加载慢（尤其带 workshop 模组）时不要弹红字：桥会自己轮询，连上就把面板打开。
        hint.Text = L("游戏还在加载，连上后会自动打开面板，不用再点。",
            "Still loading. The panel opens by itself once connected.");
    }

    private Task TogglePanel() => Send("panel");

    private async Task Send(params string[] fields)
    {
        if (!online) throw new IOException(L("游戏还没连上。", "Game not connected."));
        var link = Path.Combine(game, "BepInEx", "TrainerLink");
        var stem = Path.Combine(link, Guid.NewGuid().ToString("N"));
        var current = session;
        try
        {
            File.WriteAllLines(stem + ".tmp", new[] { current }.Concat(fields));
            File.Move(stem + ".tmp", stem + ".req");
            hint.Foreground = Quiet;
            hint.Text = L("等待游戏回执…", "Waiting for the game…");
            for (int i = 0; i < 40; i++)
            {
                await Task.Delay(200);
                if (!File.Exists(stem + ".reply")) continue;
                var reply = File.ReadAllLines(stem + ".reply");
                if (reply.FirstOrDefault() != "OK") throw new IOException(string.Join(" ", reply.Skip(1)));
                hint.Text = string.Join(" ", reply.Skip(1));
                return;
            }
            throw new IOException(L("游戏没及时回执，结果未确认。", "No reply yet. Result unconfirmed."));
        }
        finally
        {
            foreach (var ext in new[] { ".req", ".tmp", ".reply" }) File.Delete(stem + ext);
        }
    }
}
