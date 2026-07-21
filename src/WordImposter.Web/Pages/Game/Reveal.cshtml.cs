using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WordImposter.Web.Data.Entities;
using WordImposter.Web.Services;

namespace WordImposter.Web.Pages.Game;

public class RevealModel(GameSessionService gameSessionService) : PageModel
{
    public GameSession Session { get; private set; } = default!;
    public GameSessionPlayer? CurrentPlayer { get; private set; }
    public bool Revealed { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        var session = await gameSessionService.GetAsync(id, ct);
        if (session is null)
        {
            return NotFound();
        }

        if (session.Phase != GamePhase.RevealingRoles)
        {
            return RedirectToPage(PhaseRouting.PageFor(session.Phase), new { id });
        }

        Session = session;
        CurrentPlayer = GameEngine.NextPlayerToReveal(session.Players);
        Revealed = false;
        return Page();
    }

    /// <summary>Shows the current player's role without mutating any state yet.</summary>
    public async Task<IActionResult> OnPostRevealAsync(Guid id, CancellationToken ct)
    {
        var session = await gameSessionService.GetAsync(id, ct);
        if (session is null)
        {
            return NotFound();
        }

        Session = session;
        CurrentPlayer = GameEngine.NextPlayerToReveal(session.Players);
        Revealed = true;
        return Page();
    }

    /// <summary>Marks the current player as having seen their role and passes to the next one.</summary>
    public async Task<IActionResult> OnPostAdvanceAsync(Guid id, CancellationToken ct)
    {
        await gameSessionService.RevealCurrentPlayerAsync(id, ct);
        return RedirectToPage(new { id });
    }
}
