using System.Text.RegularExpressions;
using WordImposter.Web.Data.Entities;

namespace WordImposter.Web.Services;

public static class GameRules
{
    public const int MinPlayers = 4;
    public const int GuessOptionCount = 6;

    public static int MaxImposters(int playerCount) => (playerCount - 1) / 2;

    public static bool IsValidSetup(int playerCount, int imposterCount) =>
        playerCount >= MinPlayers
        && imposterCount >= 1
        && imposterCount <= MaxImposters(playerCount);
}

public enum AttritionResult
{
    None,
    CrewWins,
    ImpostersWin,
}

public enum VoteOutcomeKind
{
    Tie,
    Eliminated,
}

public sealed record VoteOutcome(VoteOutcomeKind Kind, int? EliminatedPlayerId);

/// <summary>
/// Pure game-rule logic. No DbContext, no I/O — takes plain entity snapshots in,
/// returns decisions out, so it stays trivially unit-testable.
/// </summary>
public static class GameEngine
{
    /// <summary>
    /// Builds the shuffled option list for the multiple-choice final guess: the correct
    /// word plus up to (optionCount - 1) distractors drawn from distractorPool. If the
    /// pool has fewer than that many entries, the result shrinks accordingly rather than
    /// erroring — callers top up the pool from other categories before calling this if
    /// they want a guaranteed full count.
    /// </summary>
    public static IReadOnlyList<string> BuildGuessOptions(
        string correctWord, IReadOnlyList<string> distractorPool, int optionCount, Random rng)
    {
        var distractorCount = Math.Min(optionCount - 1, distractorPool.Count);
        var distractors = distractorPool
            .OrderBy(_ => rng.Next())
            .Take(distractorCount)
            .ToList();

        var options = new List<string> { correctWord };
        options.AddRange(distractors);

        for (var i = options.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (options[i], options[j]) = (options[j], options[i]);
        }

        return options;
    }

    public static List<GameSessionPlayer> AssignRoles(IReadOnlyList<string> playerNames, int imposterCount, Random rng)
    {
        var imposterIndices = Enumerable.Range(0, playerNames.Count)
            .OrderBy(_ => rng.Next())
            .Take(imposterCount)
            .ToHashSet();

        var players = new List<GameSessionPlayer>();
        for (var i = 0; i < playerNames.Count; i++)
        {
            players.Add(new GameSessionPlayer
            {
                Name = playerNames[i],
                TurnOrder = i,
                IsImposter = imposterIndices.Contains(i),
            });
        }

        return players;
    }

    public static GameSessionPlayer? NextPlayerToReveal(IReadOnlyList<GameSessionPlayer> players) =>
        players.OrderBy(p => p.TurnOrder).FirstOrDefault(p => !p.HasRevealedRole);

    public static IReadOnlyList<GameSessionPlayer> ActivePlayers(IReadOnlyList<GameSessionPlayer> players) =>
        players.Where(p => !p.IsEliminated).OrderBy(p => p.TurnOrder).ToList();

    public static GameSessionPlayer? NextPlayerToVote(
        IReadOnlyList<GameSessionPlayer> activePlayers,
        IReadOnlyList<Vote> roundVotes) =>
        activePlayers
            .OrderBy(p => p.TurnOrder)
            .FirstOrDefault(p => !roundVotes.Any(v => v.VoterPlayerId == p.Id));

    public static bool HaveAllActivePlayersVoted(
        IReadOnlyList<GameSessionPlayer> activePlayers,
        IReadOnlyList<Vote> roundVotes) =>
        activePlayers.All(p => roundVotes.Any(v => v.VoterPlayerId == p.Id));

    /// <summary>
    /// Tallies one round's votes among active players. A tie among the top vote-getters
    /// resolves to no elimination (the standard "hung vote" convention) rather than a
    /// sudden-death revote, since a revote among the same tied players can just tie again.
    /// </summary>
    public static VoteOutcome ResolveVotes(IReadOnlyList<Vote> roundVotes)
    {
        var tally = roundVotes
            .GroupBy(v => v.VotedForPlayerId)
            .Select(g => new { PlayerId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        if (tally.Count == 0)
        {
            return new VoteOutcome(VoteOutcomeKind.Tie, null);
        }

        var topCount = tally[0].Count;
        var topPlayers = tally.Where(x => x.Count == topCount).ToList();

        return topPlayers.Count > 1
            ? new VoteOutcome(VoteOutcomeKind.Tie, null)
            : new VoteOutcome(VoteOutcomeKind.Eliminated, topPlayers[0].PlayerId);
    }

    /// <summary>
    /// Checked immediately after every elimination. Imposters at or past parity with
    /// crew can force perpetual ties or flip any close vote, so parity is already a win
    /// for the imposter side — not just a full wipeout of the crew.
    /// </summary>
    public static AttritionResult CheckAttrition(IReadOnlyList<GameSessionPlayer> players)
    {
        var active = players.Where(p => !p.IsEliminated).ToList();
        var imposters = active.Count(p => p.IsImposter);
        var crew = active.Count - imposters;

        if (imposters == 0)
        {
            return AttritionResult.CrewWins;
        }

        return imposters >= crew ? AttritionResult.ImpostersWin : AttritionResult.None;
    }

    public static bool IsCorrectGuess(string guess, string secretWord) =>
        NormalizeArabic(guess) == NormalizeArabic(secretWord);

    private static readonly Regex DiacriticsAndTatweel =
        new("[ؐ-ًؚ-ٰٟۖ-ۜ۟-۪ۨ-ۭـ]", RegexOptions.Compiled);

    private static readonly Regex CollapseWhitespace = new(@"\s+", RegexOptions.Compiled);

    /// <summary>
    /// Normalizes Arabic input for guess comparison: strips diacritics/tatweel, unifies
    /// alef forms (أ/إ/آ -&gt; ا), teh marbuta -&gt; heh, alef maksura -&gt; yeh, and collapses
    /// whitespace. Plain string equality false-negatives constantly on real Arabic input
    /// without this.
    /// </summary>
    public static string NormalizeArabic(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var s = input.Trim();
        s = DiacriticsAndTatweel.Replace(s, "");
        s = s.Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا');
        s = s.Replace('ة', 'ه').Replace('ى', 'ي');
        s = CollapseWhitespace.Replace(s, " ").Trim();

        return s.ToLowerInvariant();
    }
}
