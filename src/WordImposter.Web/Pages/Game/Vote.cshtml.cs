using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WordImposter.Web.Data.Entities;
using WordImposter.Web.Services;

namespace WordImposter.Web.Pages.Game;

public class VoteModel(GameSessionService gameSessionService) : PageModel
{
    public GameSession Session { get; private set; } = default!;
    public GameSessionPlayer? CurrentVoter { get; private set; }
    public IReadOnlyList<GameSessionPlayer> Candidates { get; private set; } = [];
    public int VotedCount { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        var session = await gameSessionService.GetAsync(id, ct);
        if (session is null)
        {
            return NotFound();
        }

        if (session.Phase != GamePhase.Voting)
        {
            return RedirectToPage(PhaseRouting.PageFor(session.Phase), new { id });
        }

        LoadViewState(session);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, int voterId, int votedForId, CancellationToken ct)
    {
        try
        {
            await gameSessionService.CastVoteAsync(id, voterId, votedForId, ct);
        }
        catch (InvalidOperationException ex)
        {
            var session = await gameSessionService.GetAsync(id, ct);
            if (session is null)
            {
                return NotFound();
            }

            LoadViewState(session);
            Error = ex.Message;
            return Page();
        }

        var updated = await gameSessionService.GetAsync(id, ct);
        if (updated is null)
        {
            return NotFound();
        }

        return updated.Phase == GamePhase.Voting
            ? RedirectToPage(new { id })
            : RedirectToPage(PhaseRouting.PageFor(updated.Phase), new { id });
    }

    private void LoadViewState(GameSession session)
    {
        Session = session;
        var active = GameEngine.ActivePlayers(session.Players);
        var roundVotes = session.Votes.Where(v => v.Round == session.CurrentRound).ToList();

        CurrentVoter = GameEngine.NextPlayerToVote(active, roundVotes);
        Candidates = CurrentVoter is null
            ? []
            : active.Where(p => p.Id != CurrentVoter.Id).ToList();
        VotedCount = roundVotes.Count;
    }
}
