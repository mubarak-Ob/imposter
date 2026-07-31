using Microsoft.EntityFrameworkCore;
using WordImposter.Web.Data;
using WordImposter.Web.Data.Entities;

namespace WordImposter.Web.Services;

/// <summary>
/// Thin DB-aware orchestration layer that drives GameSession through its phases.
/// All actual rule decisions (role assignment, vote resolution, attrition, guess
/// checking) are delegated to the pure GameEngine so that logic stays unit-testable
/// without a DbContext.
/// </summary>
public class GameSessionService(WordImposterDbContext db)
{
    public async Task<GameSession> CreateGameAsync(
        IReadOnlyList<string> playerNames,
        int imposterCount,
        bool hintEnabled,
        int? categoryId,
        CancellationToken ct)
    {
        if (!GameRules.IsValidSetup(playerNames.Count, imposterCount))
        {
            throw new InvalidOperationException("Invalid game setup: check player count and imposter count.");
        }

        var wordPair = await PickWordPairAsync(categoryId, ct);
        var players = GameEngine.AssignRoles(playerNames, imposterCount, Random.Shared);

        var session = new GameSession
        {
            PlayerCount = playerNames.Count,
            ImposterCount = imposterCount,
            HintEnabled = hintEnabled,
            WordPairId = wordPair.Id,
            Phase = GamePhase.RevealingRoles,
            Players = players,
        };

        db.GameSessions.Add(session);
        wordPair.LastUsedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        return session;
    }

    private async Task<WordPair> PickWordPairAsync(int? categoryId, CancellationToken ct)
    {
        var query = db.WordPairs.AsQueryable();
        if (categoryId is int cid)
        {
            query = query.Where(w => w.CategoryId == cid);
        }

        var pairs = await query.ToListAsync(ct);
        if (pairs.Count == 0)
        {
            throw new InvalidOperationException("No word pairs available for the selected category.");
        }

        if (pairs.Count > 1)
        {
            var mostRecent = pairs.OrderByDescending(p => p.LastUsedUtc ?? DateTime.MinValue).First();
            var candidates = pairs.Where(p => p.Id != mostRecent.Id).ToList();
            if (candidates.Count > 0)
            {
                pairs = candidates;
            }
        }

        return pairs[Random.Shared.Next(pairs.Count)];
    }

    public Task<GameSession?> GetAsync(Guid id, CancellationToken ct) =>
        db.GameSessions
            .Include(g => g.Players)
            .Include(g => g.WordPair).ThenInclude(w => w!.Category)
            .Include(g => g.Votes)
            .FirstOrDefaultAsync(g => g.Id == id, ct);

    private async Task<GameSession> RequireAsync(Guid id, CancellationToken ct) =>
        await GetAsync(id, ct) ?? throw new InvalidOperationException($"Game session {id} not found.");

    public async Task StartVotingAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await RequireAsync(sessionId, ct);
        if (session.Phase == GamePhase.Discussion)
        {
            session.Phase = GamePhase.Voting;
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>Marks the next unrevealed player as having seen their role, advancing to Discussion once all have.</summary>
    public async Task RevealCurrentPlayerAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await RequireAsync(sessionId, ct);
        var next = GameEngine.NextPlayerToReveal(session.Players);
        if (next is null)
        {
            return;
        }

        next.HasRevealedRole = true;

        if (GameEngine.NextPlayerToReveal(session.Players) is null)
        {
            session.Phase = GamePhase.Discussion;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Records one player's vote. Once every active player has voted this round, resolves
    /// the tally: a tie advances to the next round with no elimination; eliminating an
    /// imposter routes to FinalGuess (they get one last chance before being ruled out);
    /// eliminating an innocent crew member is final immediately, then re-checks attrition.
    /// </summary>
    public async Task CastVoteAsync(Guid sessionId, int voterPlayerId, int votedForPlayerId, CancellationToken ct)
    {
        if (voterPlayerId == votedForPlayerId)
        {
            throw new InvalidOperationException("A player cannot vote for themselves.");
        }

        var session = await RequireAsync(sessionId, ct);
        var active = GameEngine.ActivePlayers(session.Players);

        if (active.All(p => p.Id != voterPlayerId) || active.All(p => p.Id != votedForPlayerId))
        {
            throw new InvalidOperationException("Voter or target is not an active player.");
        }

        var roundVotes = session.Votes.Where(v => v.Round == session.CurrentRound).ToList();
        if (roundVotes.Any(v => v.VoterPlayerId == voterPlayerId))
        {
            return; // already voted this round — idempotent no-op
        }

        db.Votes.Add(new Vote
        {
            GameSessionId = sessionId,
            Round = session.CurrentRound,
            VoterPlayerId = voterPlayerId,
            VotedForPlayerId = votedForPlayerId,
        });
        await db.SaveChangesAsync(ct);

        roundVotes = session.Votes.Where(v => v.Round == session.CurrentRound).ToList();
        if (!GameEngine.HaveAllActivePlayersVoted(active, roundVotes))
        {
            return;
        }

        var outcome = GameEngine.ResolveVotes(roundVotes);

        if (outcome.Kind == VoteOutcomeKind.Tie)
        {
            session.CurrentRound += 1;
            session.Phase = GamePhase.Discussion;
            await db.SaveChangesAsync(ct);
            return;
        }

        var eliminated = session.Players.First(p => p.Id == outcome.EliminatedPlayerId);

        if (eliminated.IsImposter)
        {
            session.Phase = GamePhase.FinalGuess;
            session.PendingGuessPlayerId = eliminated.Id;
            session.PendingGuessTrigger = GuessTrigger.VotedOut;
            await db.SaveChangesAsync(ct);
            return;
        }

        eliminated.IsEliminated = true;
        eliminated.EliminatedInRound = session.CurrentRound;
        eliminated.EliminationReason = Data.Entities.EliminationReason.Voted;

        var attrition = GameEngine.CheckAttrition(session.Players);
        if (attrition == AttritionResult.ImpostersWin)
        {
            CompleteGame(session, WinnerSide.Imposters, WinReason.ImposterAttrition);
        }
        else if (attrition == AttritionResult.CrewWins)
        {
            // Unreachable in practice (removing a crew member can't zero out the imposter
            // count), kept for defensive symmetry with ProcessFinalGuessAsync.
            CompleteGame(session, WinnerSide.Crew, WinReason.CrewByElimination);
        }
        else
        {
            session.CurrentRound += 1;
            session.Phase = GamePhase.Discussion;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// A player declares themselves the imposter mid-discussion. Only an actual imposter
    /// can trigger a real final-guess attempt; selecting a crew member is a no-op (returns
    /// false) so a mis-click or a bluff can't accidentally end the round.
    /// </summary>
    public async Task<bool> TriggerSelfRevealAsync(Guid sessionId, int playerId, CancellationToken ct)
    {
        var session = await RequireAsync(sessionId, ct);
        var player = session.Players.FirstOrDefault(p => p.Id == playerId && !p.IsEliminated);

        if (player is null || !player.IsImposter)
        {
            return false;
        }

        session.Phase = GamePhase.FinalGuess;
        session.PendingGuessPlayerId = player.Id;
        session.PendingGuessTrigger = GuessTrigger.SelfReveal;
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Resolves the pending final guess. Correct -> imposters win outright. Wrong -> the
    /// guessing imposter is eliminated for real and attrition is re-checked; a self-reveal
    /// miss returns to the same discussion round (it wasn't a vote cycle), a voted-out miss
    /// advances to the next round.
    /// </summary>
    public async Task<bool> ProcessFinalGuessAsync(Guid sessionId, string guess, CancellationToken ct)
    {
        var session = await RequireAsync(sessionId, ct);
        if (session.Phase != GamePhase.FinalGuess || session.PendingGuessPlayerId is not int playerId)
        {
            throw new InvalidOperationException("No pending final guess for this session.");
        }

        var trigger = session.PendingGuessTrigger!.Value;
        var player = session.Players.First(p => p.Id == playerId);
        var correct = GameEngine.IsCorrectGuess(guess, session.WordPair!.SecretWord);

        if (correct)
        {
            var reason = trigger == GuessTrigger.SelfReveal
                ? WinReason.ImposterSelfRevealCorrect
                : WinReason.ImposterFinalGuessCorrect;
            CompleteGame(session, WinnerSide.Imposters, reason);
            await db.SaveChangesAsync(ct);
            return true;
        }

        player.IsEliminated = true;
        player.EliminatedInRound = session.CurrentRound;
        player.EliminationReason = Data.Entities.EliminationReason.SelfRevealFailed;

        session.PendingGuessPlayerId = null;
        session.PendingGuessTrigger = null;

        var attrition = GameEngine.CheckAttrition(session.Players);
        if (attrition == AttritionResult.CrewWins)
        {
            CompleteGame(session, WinnerSide.Crew, WinReason.CrewByElimination);
        }
        else if (attrition == AttritionResult.ImpostersWin)
        {
            CompleteGame(session, WinnerSide.Imposters, WinReason.ImposterFinalGuessWrongAttrition);
        }
        else
        {
            session.Phase = GamePhase.Discussion;
            if (trigger == GuessTrigger.VotedOut)
            {
                session.CurrentRound += 1;
            }
        }

        await db.SaveChangesAsync(ct);
        return false;
    }

    /// <summary>
    /// Builds the option list for the pending final guess: the real secret word plus
    /// distractors from the same category, topped up from other categories if that
    /// category doesn't have enough words on its own.
    /// </summary>
    public async Task<IReadOnlyList<string>> GetGuessOptionsAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await RequireAsync(sessionId, ct);
        var wordPair = session.WordPair!;
        var secretWord = wordPair.SecretWord;

        var pool = await db.WordPairs
            .Where(w => w.CategoryId == wordPair.CategoryId && w.SecretWord != secretWord)
            .Select(w => w.SecretWord)
            .ToListAsync(ct);

        if (pool.Count < GameRules.GuessOptionCount - 1)
        {
            var extra = await db.WordPairs
                .Where(w => w.CategoryId != wordPair.CategoryId && w.SecretWord != secretWord)
                .Select(w => w.SecretWord)
                .ToListAsync(ct);
            pool = pool.Concat(extra).Distinct().ToList();
        }

        return GameEngine.BuildGuessOptions(secretWord, pool, GameRules.GuessOptionCount, Random.Shared);
    }

    private static void CompleteGame(GameSession session, WinnerSide winner, WinReason reason)
    {
        session.Phase = GamePhase.Completed;
        session.WinnerSide = winner;
        session.WinReason = reason;
        session.CompletedUtc = DateTime.UtcNow;
        session.PendingGuessPlayerId = null;
        session.PendingGuessTrigger = null;
    }
}
