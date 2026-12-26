using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace DD2Trainer;

/// <summary>
/// 把 Steam 的「启动选项」改成走 BepInEx 的注入脚本，这样从 Steam 直接点开始也会带面板，
/// 不需要每次都先开这个启动器。改的是 Steam 自己的 localconfig.vdf，会先备份。
/// Steam 正在运行时它退出会用内存里的配置回写，所以这种情况只提示、不写。
/// </summary>
internal static class SteamInject
{
    private const string AppId = "1940340";
    private const string Script = "run_bepinex.sh";

    internal enum Result { Unavailable, Applied, Already, SteamRunning, NotFound }

    internal static Result Ensure(string game, bool mac)
    {
        if (!mac || string.IsNullOrEmpty(game)) return Result.Unavailable;

        var script = Path.Combine(game, Script);
        if (!File.Exists(script)) return Result.Unavailable;

        var desired = "\"" + script + "\" %command% -allowEditorPrefs";

        var steam = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library/Application Support/Steam");
        var userdata = Path.Combine(steam, "userdata");
        if (!Directory.Exists(userdata)) return Result.Unavailable;

        var files = Directory.GetDirectories(userdata)
            .Select(d => Path.Combine(d, "config", "localconfig.vdf"))
            .Where(File.Exists)
            .ToList();
        if (files.Count == 0) return Result.Unavailable;

        bool steamRunning = Process.GetProcessesByName("steam_osx").Length > 0;
        var result = Result.NotFound;

        foreach (var file in files)
        {
            string text;
            try { text = File.ReadAllText(file); }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }

            if (!TryFindAppBlock(text, AppId, out var start, out var length)) continue;

            var block = text.Substring(start, length);
            if (!TryReadLaunchOptions(block, out _, out var valueStart, out var valueEnd)) continue;

            var current = block.Substring(valueStart, valueEnd - valueStart);
            if (current.Contains(Script, StringComparison.Ordinal))
            {
                result = Result.Already;
                break;
            }

            if (steamRunning)
            {
                result = Result.SteamRunning;
                break;
            }

            var escaped = desired.Replace("\\", "\\\\").Replace("\"", "\\\"");
            var newBlock = block.Substring(0, valueStart) + escaped + block.Substring(valueEnd);
            var newText = text.Substring(0, start) + newBlock + text.Substring(start + length);

            try
            {
                File.Copy(file, file + ".dd2backup", true);
                File.WriteAllText(file, newText);
                result = Result.Applied;
            }
            catch (IOException) { result = Result.NotFound; }
            catch (UnauthorizedAccessException) { result = Result.NotFound; }
            break;
        }

        return result;
    }

    /// <summary>找到 "1940340" 后面紧跟 { 的那一段块（同一个 id 在用量统计里也出现过，值不是块）。</summary>
    private static bool TryFindAppBlock(string text, string appId, out int start, out int length)
    {
        start = 0;
        length = 0;
        var needle = "\"" + appId + "\"";
        int from = 0;
        while (true)
        {
            int at = text.IndexOf(needle, from, StringComparison.Ordinal);
            if (at < 0) return false;
            from = at + needle.Length;

            int i = at + needle.Length;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            if (i >= text.Length || text[i] != '{') continue;

            int depth = 0;
            for (int j = i; j < text.Length; j++)
            {
                if (text[j] == '{') depth++;
                else if (text[j] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        start = i;
                        length = j - i + 1;
                        return true;
                    }
                }
            }
            return false;
        }
    }

    private static bool TryReadLaunchOptions(string block, out int keyStart, out int valueStart, out int valueEnd)
    {
        keyStart = valueStart = valueEnd = -1;
        int at = block.IndexOf("\"LaunchOptions\"", StringComparison.Ordinal);
        if (at < 0) return false;

        int i = block.IndexOf('"', at + "\"LaunchOptions\"".Length);
        if (i < 0) return false;
        i++;
        int start = i;
        while (i < block.Length)
        {
            if (block[i] == '\\') { i += 2; continue; }
            if (block[i] == '"') break;
            i++;
        }
        if (i >= block.Length) return false;

        keyStart = at;
        valueStart = start;
        valueEnd = i;
        return true;
    }

    /// <summary>读当前启动选项，给界面显示用。</summary>
    internal static string Describe(string game, bool mac)
    {
        var result = Ensure(game, mac);
        return result switch
        {
            Result.Applied => "applied",
            Result.Already => "already",
            Result.SteamRunning => "steam-running",
            _ => ""
        };
    }
}
