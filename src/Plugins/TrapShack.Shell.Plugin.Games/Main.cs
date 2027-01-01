using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace TrapShack.Shell.Plugin.Games;

public class Main : IAsyncPlugin, IPluginI18n, ISettingProvider, IContextMenu, IAsyncReloadable, IDisposable
{
    private static readonly string ClassName = nameof(Main);

    private const string DefaultIcon = @"Images\games.png";
    private const int InitialsScore = 80;

    // A game comes before a shortcut with the same name. Scores differ in steps of 10 by length,
    // so less than that lets a closer name win and avoids ties, which would change the order at random.
    private const int ScoreBonus = 9;

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);

    internal static PluginInitContext Context { get; private set; }

    private Settings _settings;
    private volatile List<Game> _games = [];
    private DateTime _lastRefresh;
    private int _refreshing;

    public Task InitAsync(PluginInitContext context)
    {
        Context = context;
        _settings = context.API.LoadSettingJsonStorage<Settings>();
        Context.API.VisibilityChanged += OnVisibilityChanged;
        return ReloadDataAsync();
    }

    public Task<List<Result>> QueryAsync(Query query, CancellationToken token) =>
        Task.FromResult(Query(query, _games));

    internal List<Result> Query(Query query, IReadOnlyList<Game> games)
    {
        var visible = games.Where(g => g.Store == GameStore.Steam ? _settings.ShowSteam : _settings.ShowEpic);
        var search = query.Search;

        if (string.IsNullOrWhiteSpace(search))
        {
            // "games" on its own lists everything, the last played first
            return string.IsNullOrEmpty(query.ActionKeyword)
                ? []
                : [.. visible.OrderBy(g => g.LastPlayed).ThenByDescending(g => g.Name).Select((g, i) => CreateResult(g, i, null))];
        }

        var results = new List<Result>();
        foreach (var game in visible)
        {
            var match = Context.API.FuzzySearch(search, game.Name);
            if (match.IsSearchPrecisionScoreMet())
                results.Add(CreateResult(game, match.Score + ScoreBonus, match.MatchData));
            else if (game.MatchesInitials(search))
                results.Add(CreateResult(game, InitialsScore, null));
        }

        return results;
    }

    private Result CreateResult(Game game, int score, List<int> highlight) => new()
    {
        Title = game.Name,
        SubTitle = game.Store == GameStore.Steam ? Localize.trapshackshell_plugin_games_steam() : Localize.trapshackshell_plugin_games_epic(),
        TitleHighlightData = highlight,
        IcoPath = game.IconPath ?? DefaultIcon,
        Score = score,
        RecordKey = game.Uri,
        ContextData = game,
        Action = _ =>
        {
            try
            {
                Context.API.OpenAppUri(game.Uri);
                return true;
            }
            catch (Exception e)
            {
                Context.API.LogException(ClassName, $"Failed to start {game.Uri}", e);
                Context.API.ShowMsgError(Localize.trapshackshell_plugin_games_cannot_start(game.Name));
                return false;
            }
        }
    };

    public List<Result> LoadContextMenus(Result selectedResult)
    {
        if (selectedResult.ContextData is not Game game || !Directory.Exists(game.Folder)) return [];

        return
        [
            new Result
            {
                Title = Localize.trapshackshell_plugin_games_open_folder(),
                SubTitle = game.Folder,
                IcoPath = @"Images\folder.png",
                Action = _ =>
                {
                    Context.API.OpenDirectory(game.Folder);
                    return true;
                }
            }
        ];
    }

    /// <summary>
    /// Looks for new games when the window opens, so nothing runs in the background while playing.
    /// </summary>
    private void OnVisibilityChanged(object sender, VisibilityChangedEventArgs args)
    {
        if (args.IsVisible && !Context.CurrentPluginMetadata.Disabled && DateTime.UtcNow - _lastRefresh > RefreshInterval)
            _ = ReloadDataAsync();
    }

    public async Task ReloadDataAsync()
    {
        if (Interlocked.Exchange(ref _refreshing, 1) == 1) return;

        try
        {
            _games = await Task.Run(FindGames).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            LogError("Failed to look for games", e);
        }
        finally
        {
            _lastRefresh = DateTime.UtcNow;
            _refreshing = 0;
        }
    }

    private List<Game> FindGames() =>
        [.. SteamLibrary.GetGames(SteamLibrary.GetSteamFolder(), LogError), .. EpicLibrary.GetGames(EpicLibrary.GetManifestFolder(), LogError)];

    private void LogError(string message, Exception e) => Context.API.LogException(ClassName, message, e);

    public Control CreateSettingPanel() => new SettingsControl(_settings);

    public string GetTranslatedPluginTitle() => Localize.trapshackshell_plugin_games_plugin_name();

    public string GetTranslatedPluginDescription() => Localize.trapshackshell_plugin_games_plugin_description();

    public void Dispose()
    {
        if (Context != null) Context.API.VisibilityChanged -= OnVisibilityChanged;
        GC.SuppressFinalize(this);
    }
}
