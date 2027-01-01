using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Win32;

namespace TrapShack.Shell.Plugin.Games;

/// <summary>
/// Reads the installed games from the Epic Games Launcher's own files.
/// </summary>
public static class EpicLibrary
{
    private record Manifest(
        string DisplayName,
        string AppName,
        string MainGameAppName,
        string CatalogNamespace,
        string CatalogItemId,
        string InstallLocation,
        string LaunchExecutable,
        string[] AppCategories,
        bool bIsIncompleteInstall);

    public static string GetManifestFolder()
    {
        var data = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Epic Games\EpicGamesLauncher", "AppDataPath", null) as string;
        if (string.IsNullOrEmpty(data))
            data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data");
        return Path.Combine(data, "Manifests");
    }

    public static List<Game> GetGames(string manifestFolder, Action<string, Exception> onError)
    {
        var games = new List<Game>();
        try
        {
            if (!Directory.Exists(manifestFolder)) return games;

            foreach (var file in Directory.EnumerateFiles(manifestFolder, "*.item"))
            {
                try
                {
                    var manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(file));
                    if (manifest != null && IsGame(manifest)) games.Add(CreateGame(manifest));
                }
                catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or ArgumentException)
                {
                    onError($"Failed to read {file}", e);
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            onError($"Failed to read {manifestFolder}", e);
        }

        return games;
    }

    private static bool IsGame(Manifest m) =>
        !m.bIsIncompleteInstall && !string.IsNullOrWhiteSpace(m.DisplayName) && !string.IsNullOrEmpty(m.AppName)
        // Add-ons name the game that they belong to
        && (string.IsNullOrEmpty(m.MainGameAppName) || m.MainGameAppName == m.AppName)
        // Leaves out the Unreal Engine and other tools
        && (m.AppCategories is not { Length: > 0 } || m.AppCategories.Contains("games"));

    private static Game CreateGame(Manifest m)
    {
        var id = string.IsNullOrEmpty(m.CatalogNamespace) || string.IsNullOrEmpty(m.CatalogItemId)
            ? m.AppName
            : $"{m.CatalogNamespace}:{m.CatalogItemId}:{m.AppName}";
        var program = string.IsNullOrEmpty(m.InstallLocation) || string.IsNullOrEmpty(m.LaunchExecutable)
            ? null
            : Path.GetFullPath(Path.Combine(m.InstallLocation, m.LaunchExecutable));
        return new Game(m.DisplayName.Trim(), GameStore.Epic,
            $"com.epicgames.launcher://apps/{Uri.EscapeDataString(id)}?action=launch&silent=true",
            string.IsNullOrEmpty(m.InstallLocation) ? null : Path.GetFullPath(m.InstallLocation),
            File.Exists(program) ? program : null, 0);
    }
}
