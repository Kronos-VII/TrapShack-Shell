using System;
using System.Collections.Generic;
using System.Linq;

namespace TrapShack.Shell.Plugin.Games;

public enum GameStore
{
    Steam,
    Epic
}

/// <param name="Uri">Starts the game through its launcher.</param>
/// <param name="IconPath">Null if the game has no icon.</param>
/// <param name="LastPlayed">Unix time, 0 if unknown.</param>
public record Game(string Name, GameStore Store, string Uri, string Folder, string IconPath, long LastPlayed)
{
    private static readonly Dictionary<string, string> RomanNumerals = new(StringComparer.OrdinalIgnoreCase)
    {
        ["II"] = "2", ["III"] = "3", ["IV"] = "4", ["V"] = "5", ["VI"] = "6", ["VII"] = "7", ["VIII"] = "8", ["IX"] = "9"
    };

    /// <summary>
    /// First letters and numbers of the name: "codbo3" for Call of Duty: Black Ops III
    /// </summary>
    public string Initials { get; } = GetInitials(Name);

    /// <summary>
    /// Matches what players call a game, like "bo3", "cod" or "rdr2".
    /// </summary>
    public bool MatchesInitials(string search) =>
        search.Length >= 2 && search.All(char.IsLetterOrDigit)
                           && (Initials.StartsWith(search, StringComparison.OrdinalIgnoreCase)
                               || search.Length >= 3 && Initials.Contains(search, StringComparison.OrdinalIgnoreCase));

    private static string GetInitials(string name)
    {
        var words = new string([.. name.Where(c => c != '\'').Select(c => char.IsLetterOrDigit(c) ? c : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // A name of one word has no short form
        return words.Length < 2
            ? string.Empty
            : string.Concat(words.Select(w => RomanNumerals.GetValueOrDefault(w) ?? (char.IsDigit(w[0]) ? w : w[..1]))).ToLowerInvariant();
    }
}
