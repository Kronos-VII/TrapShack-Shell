using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TrapShack.Shell.Plugin.Games;

/// <summary>
/// Reads the installed games from Steam's own files.
/// </summary>
public static partial class SteamLibrary
{
    private const int FullyInstalled = 4;

    // Files shared by games, listed by Steam like a game
    private const string SharedFilesId = "228980";
    private static readonly string[] ToolNames = ["Proton ", "Steam Linux Runtime"];

    public static string GetSteamFolder() =>
        (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null)
         ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null)) as string;

    public static List<Game> GetGames(string steamFolder, Action<string, Exception> onError)
    {
        var games = new Dictionary<string, Game>();
        if (string.IsNullOrEmpty(steamFolder) || !Directory.Exists(steamFolder)) return [];

        steamFolder = Path.GetFullPath(steamFolder);
        foreach (var library in GetLibraries(steamFolder, onError))
        {
            try
            {
                var apps = Path.Combine(library, "steamapps");
                if (!Directory.Exists(apps)) continue;

                foreach (var manifest in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
                {
                    try
                    {
                        if (ReadManifest(manifest, steamFolder) is var (id, game)) games.TryAdd(id, game);
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
                    {
                        onError($"Failed to read {manifest}", e);
                    }
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // A drive can be unplugged
                onError($"Failed to read the Steam library {library}", e);
            }
        }

        return [.. games.Values];
    }

    private static IEnumerable<string> GetLibraries(string steamFolder, Action<string, Exception> onError)
    {
        var libraries = new List<string> { steamFolder };
        var file = Path.Combine(steamFolder, "steamapps", "libraryfolders.vdf");
        try
        {
            if (File.Exists(file))
                libraries.AddRange(ReadValues(File.ReadAllText(file)).Where(v => v.Key == "path").Select(v => Path.GetFullPath(v.Value)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            onError($"Failed to read {file}", e);
        }

        return libraries.Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static (string Id, Game Game)? ReadManifest(string manifest, string steamFolder)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // The first value counts, nested sections can repeat a name
        foreach (var (key, value) in ReadValues(File.ReadAllText(manifest))) values.TryAdd(key, value);

        if (!values.TryGetValue("appid", out var id) || !uint.TryParse(id, out _)
            || !values.TryGetValue("name", out var name) || string.IsNullOrWhiteSpace(name)
            || id == SharedFilesId || ToolNames.Any(t => name.StartsWith(t, StringComparison.Ordinal))
            || !int.TryParse(values.GetValueOrDefault("StateFlags"), out var state) || (state & FullyInstalled) == 0)
            return null;

        _ = long.TryParse(values.GetValueOrDefault("LastPlayed"), out var lastPlayed);
        var folder = values.TryGetValue("installdir", out var directory)
            ? Path.Combine(Path.GetDirectoryName(manifest)!, "common", directory)
            : null;
        return (id, new Game(name.Trim(), GameStore.Steam, $"steam://rungameid/{id}", folder, FindIcon(steamFolder, id), lastPlayed));
    }

    private static string FindIcon(string steamFolder, string id)
    {
        var cache = Path.Combine(steamFolder, "appcache", "librarycache");
        var folder = Path.Combine(cache, id);
        // The icon is the only picture named after its hash
        var icon = Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.jpg").FirstOrDefault(f => HashName().IsMatch(Path.GetFileNameWithoutExtension(f)))
            : null;
        if (icon != null) return icon;

        // Older versions of Steam
        icon = Path.Combine(cache, $"{id}_icon.jpg");
        return File.Exists(icon) ? icon : null;
    }

    private static IEnumerable<(string Key, string Value)> ReadValues(string text) =>
        KeyValue().Matches(text).Select(m => (m.Groups[1].Value, EscapedCharacter().Replace(m.Groups[2].Value, "$1")));

    [GeneratedRegex("""^[ \t]*"([^"]+)"[ \t]+"((?:[^"\\]|\\.)*)"[ \t]*\r?$""", RegexOptions.Multiline)]
    private static partial Regex KeyValue();

    [GeneratedRegex("""\\(["\\])""")]
    private static partial Regex EscapedCharacter();

    [GeneratedRegex("^[0-9a-f]{40}$")]
    private static partial Regex HashName();
}
