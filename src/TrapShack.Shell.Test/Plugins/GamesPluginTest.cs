using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TrapShack.Shell.Plugin.Games;

namespace TrapShack.Shell.Test.Plugins;

[TestFixture]
public class GamesPluginTest
{
    private string _folder;
    private List<string> _errors;

    [SetUp]
    public void SetUp()
    {
        _folder = Directory.CreateTempSubdirectory("TrapShackGames").FullName;
        _errors = [];
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_folder, true);

    private void OnError(string message, Exception e) => _errors.Add(message);

    private void AddSteamGame(string library, string id, string name, string state = "4", string lastPlayed = "0")
    {
        Directory.CreateDirectory(Path.Combine(library, "steamapps"));
        File.WriteAllText(Path.Combine(library, "steamapps", $"appmanifest_{id}.acf"),
            $"\"AppState\"\n{{\n\t\"appid\"\t\t\"{id}\"\n\t\"name\"\t\t\"{name}\"\n\t\"StateFlags\"\t\t\"{state}\"\n\t\"installdir\"\t\t\"Folder {id}\"\n" +
            $"\t\"LastPlayed\"\t\t\"{lastPlayed}\"\n\t\"UserConfig\"\n\t{{\n\t\t\"name\"\t\t\"other\"\n\t}}\n}}\n");
    }

    [Test]
    public void Steam_FindsInstalledGamesInAllLibraries()
    {
        var steam = Path.Combine(_folder, "Steam");
        var second = Path.Combine(_folder, "Second Library");
        AddSteamGame(steam, "228980", "Steamworks Common Redistributables");
        AddSteamGame(steam, "1", "Proton 9.0");
        AddSteamGame(steam, "10", "First Game", "68", "500");
        AddSteamGame(second, "20", "The \\\"Second\\\" Game", "6");
        AddSteamGame(second, "30", "Still Downloading", "1026");
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"),
            $"\"libraryfolders\"\n{{\n\t\"0\"\n\t{{\n\t\t\"path\"\t\t\"{steam.Replace("\\", "\\\\")}\"\n\t}}\n\t\"1\"\n\t{{\n\t\t\"path\"\t\t\"{second.Replace("\\", "\\\\")}\"\n\t}}\n" +
            "\t\"2\"\n\t{\n\t\t\"path\"\t\t\"Q:\\\\Unplugged\"\n\t}\n}\n");
        var icons = Path.Combine(steam, "appcache", "librarycache", "10");
        Directory.CreateDirectory(icons);
        File.WriteAllText(Path.Combine(icons, "header.jpg"), "");
        var icon = Path.Combine(icons, new string('a', 40) + ".jpg");
        File.WriteAllText(icon, "");

        var games = SteamLibrary.GetGames(steam, OnError).OrderBy(g => g.Uri).ToList();

        Assert.That(games.Select(g => g.Name), Is.EqualTo(new[] { "First Game", "The \"Second\" Game" }));
        Assert.That(games[0], Is.EqualTo(new Game("First Game", GameStore.Steam, "steam://rungameid/10",
            Path.Combine(steam, "steamapps", "common", "Folder 10"), icon, 500)));
        Assert.That(games[1].IconPath, Is.Null);
        Assert.That(_errors, Is.Empty);
    }

    [Test]
    public void Steam_MissingIsNoError()
    {
        Assert.That(SteamLibrary.GetGames(null, OnError), Is.Empty);
        Assert.That(SteamLibrary.GetGames(Path.Combine(_folder, "missing"), OnError), Is.Empty);
        Assert.That(EpicLibrary.GetGames(Path.Combine(_folder, "missing"), OnError), Is.Empty);
        Assert.That(_errors, Is.Empty);
    }

    [Test]
    public void Epic_FindsGamesAndSkipsTheRest()
    {
        var folder = _folder.Replace("\\", "\\\\");
        File.WriteAllText(Path.Combine(_folder, "game.exe"), "");
        void Add(string name, string values) => File.WriteAllText(Path.Combine(_folder, name + ".item"), "{" + values + "}");
        Add("game", $"\"FormatVersion\":0,\"DisplayName\":\"Rocket Game\",\"AppName\":\"Sugar\",\"MainGameAppName\":\"Sugar\",\"CatalogNamespace\":\"ns\",\"CatalogItemId\":\"item\",\"InstallLocation\":\"{folder}\",\"LaunchExecutable\":\"game.exe\",\"AppCategories\":[\"public\",\"games\"],\"bIsIncompleteInstall\":false");
        Add("addon", "\"DisplayName\":\"Add-on\",\"AppName\":\"Extra\",\"MainGameAppName\":\"Sugar\",\"AppCategories\":[\"games\"]");
        Add("engine", "\"DisplayName\":\"Unreal Engine\",\"AppName\":\"UE\",\"MainGameAppName\":\"UE\",\"AppCategories\":[\"engines\"]");
        Add("partial", "\"DisplayName\":\"Partial\",\"AppName\":\"P\",\"AppCategories\":[\"games\"],\"bIsIncompleteInstall\":true");
        File.WriteAllText(Path.Combine(_folder, "broken.item"), "{");

        var games = EpicLibrary.GetGames(_folder, OnError);

        Assert.That(games, Is.EqualTo(new[]
        {
            new Game("Rocket Game", GameStore.Epic, "com.epicgames.launcher://apps/ns%3Aitem%3ASugar?action=launch&silent=true",
                _folder, Path.Combine(_folder, "game.exe"), 0)
        }));
        Assert.That(_errors, Has.Count.EqualTo(1));
    }

    [TestCase("Call of Duty: Black Ops III", "bo3", true)]
    [TestCase("Call of Duty: Black Ops III", "cod", true)]
    [TestCase("Call of Duty: Modern Warfare 2 (2009)", "mw2", true)]
    [TestCase("Red Dead Redemption 2", "rdr2", true)]
    [TestCase("Red Dead Redemption 2", "dr", false)]
    [TestCase("Warframe", "wa", false)]
    [TestCase("Call of Duty: Black Ops III", "b o", false)]
    public void MatchesInitials(string name, string search, bool expected) =>
        Assert.That(new Game(name, GameStore.Steam, "", null, null, 0).MatchesInitials(search), Is.EqualTo(expected));

    [TestCase("steam://rungameid/230410", true)]
    [TestCase("steam://rungameid/13268470174483513344", false)]
    [TestCase("com.epicgames.launcher://apps/Sugar?action=launch", true)]
    [TestCase(@"C:\Games\game.exe", false)]
    [TestCase(null, false)]
    public void ProgramPlugin_LeavesGameShortcutsToGamesPlugin(string url, bool expected) =>
        Assert.That(Shell.Plugin.Program.Main.IsGameShortcut(url), Is.EqualTo(expected));
}
