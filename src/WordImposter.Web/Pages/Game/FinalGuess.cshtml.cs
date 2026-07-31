using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WordImposter.Web.Data.Entities;
using WordImposter.Web.Services;

namespace WordImposter.Web.Pages.Game;

public class FinalGuessModel(GameSessionService gameSessionService) : PageModel
{
    public GameSession Session { get; private set; } = default!;
    public GameSessionPlayer Guesser { get; private set; } = default!;
    public IReadOnlyList<string> Options { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        var session = await gameSessionService.GetAsync(id, ct);
        if (session is null)
        {
            return NotFound();
        }

        if (session.Phase != GamePhase.FinalGuess || session.PendingGuessPlayerId is not int playerId)
        {
            return RedirectToPage(PhaseRouting.PageFor(session.Phase), new { id });
        }

        Session = session;
        Guesser = session.Players.First(p => p.Id == playerId);
        Options = await gameSessionService.GetGuessOptionsAsync(id, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, string guess, CancellationToken ct)
    {
        await gameSessionService.ProcessFinalGuessAsync(id, guess, ct);

        var session = await gameSessionService.GetAsync(id, ct);
        if (session is null)
        {
            return NotFound();
        }

        return RedirectToPage(PhaseRouting.PageFor(session.Phase), new { id });
    }
}
