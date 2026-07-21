using WordImposter.Web.Data.Entities;

namespace WordImposter.Web.Pages.Game;

/// <summary>
/// Maps a session's current phase to its page. Used so that navigating to a stale URL
/// (back button, bookmarked link, page refresh mid-transition) always bounces the
/// player to wherever the game actually is, instead of a broken/blank page.
/// </summary>
public static class PhaseRouting
{
    public static string PageFor(GamePhase phase) => phase switch
    {
        GamePhase.Setup => "/Game/Setup",
        GamePhase.RevealingRoles => "/Game/Reveal",
        GamePhase.Discussion => "/Game/Discussion",
        GamePhase.Voting => "/Game/Vote",
        GamePhase.FinalGuess => "/Game/FinalGuess",
        GamePhase.Completed => "/Game/Result",
        _ => "/Index",
    };
}
