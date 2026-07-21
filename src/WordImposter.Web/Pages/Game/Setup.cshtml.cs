using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WordImposter.Web.Data;
using WordImposter.Web.Services;

namespace WordImposter.Web.Pages.Game;

public class SetupModel(WordImposterDbContext db, GameSessionService gameSessionService) : PageModel
{
    [BindProperty]
    public List<string> PlayerNames { get; set; } = ["", "", "", ""];

    [BindProperty]
    public int ImposterCount { get; set; } = 1;

    [BindProperty]
    public bool HintEnabled { get; set; }

    [BindProperty]
    public int? CategoryId { get; set; }

    public List<SelectListItem> Categories { get; set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        await LoadCategoriesAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var names = PlayerNames
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .ToList();

        if (!GameRules.IsValidSetup(names.Count, ImposterCount))
        {
            ModelState.AddModelError(string.Empty,
                $"عدد اللاعبين يجب أن يكون {GameRules.MinPlayers} على الأقل، وعدد الدخلاء بين ١ و {GameRules.MaxImposters(Math.Max(names.Count, GameRules.MinPlayers))}.");
            await LoadCategoriesAsync(ct);
            return Page();
        }

        try
        {
            var session = await gameSessionService.CreateGameAsync(names, ImposterCount, HintEnabled, CategoryId, ct);
            return RedirectToPage("/Game/Reveal", new { id = session.Id });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadCategoriesAsync(ct);
            return Page();
        }
    }

    private async Task LoadCategoriesAsync(CancellationToken ct)
    {
        Categories = await db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync(ct);
    }
}
