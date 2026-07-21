using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WordImposter.Web.Data.Entities;
using WordImposter.Web.Services;

namespace WordImposter.Web.Pages.Game;

public class SelfRevealModel(GameSessionService gameSessionService) : PageModel
{
    public GameSession Session { get; private set; } = default!;
    public IReadOnlyList<GameSessionPlayer> ActivePlayers { get; private set; } = [];
    public bool ShowNotImposterMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        var session = await gameSessionService.GetAsync(id, ct);
        if (session is null)
        {
            return NotFound();
        }

        if (session.Phase != GamePhase.Discussion)
        {
            return RedirectToPage(PhaseRouting.PageFor(session.Phase), new { id });
        }

        Session = session;
        ActivePlayers = GameEngine.ActivePlayers(session.Players);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, int playerId, CancellationToken ct)
    {
        var isImposter = await gameSessionService.TriggerSelfRevealAsync(id, playerId, ct);
        if (isImposter)
        {
            return RedirectToPage("/Game/FinalGuess", new { id });
        }

        var session = await gameSessionService.GetAsync(id, ct);
        if (session is null)
        {
            return NotFound();
        }

        Session = session;
        ActivePlayers = GameEngine.ActivePlayers(session.Players);
        ShowNotImposterMessage = true;
        return Page();
    }
}
