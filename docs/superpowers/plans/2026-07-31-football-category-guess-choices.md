# Football Category, Content Expansion, Multiple-Choice Guess Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans or execute inline task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ship the content/gameplay additions from the 2026-07-31 design spec: an expanded, Saudi-flavored word bank (7 categories × 30 words) including a new dedicated football category, a multiple-choice final-guess screen (6 options instead of free-text), and a randomized Saudi-dialect losing-side caption on the result page.

**Architecture:** Content lives in the existing idempotent JSON seed file (no migration). Guess-option selection is a new pure, testable function in `GameEngine` (consistent with its existing "no DbContext, no I/O" design), wrapped by one new DB-aware method on `GameSessionService`. The view/page-model changes are additive to the existing per-candidate-immediate-submit form pattern already used by `Vote.cshtml`. No changes to `GameEngine.IsCorrectGuess`, `NormalizeArabic`, or any existing test.

**Tech Stack:** ASP.NET Core Razor Pages (.NET 10), EF Core/SQLite, xUnit.

## Global Constraints

- Do not modify `GameEngine.IsCorrectGuess`, `GameEngine.NormalizeArabic`, or `GameSessionService.ProcessFinalGuessAsync`'s comparison logic — the multiple-choice UI only changes how the `guess` value is produced (button click vs. typed text), not how it's validated (from spec).
- No images/illustrations in this pass — losing-side reaction is text + emoji only (from spec, deferred by explicit user decision).
- No internet-fetched content in this pass — content is static, authored directly into `seed-words.json` (from spec, deferred by explicit user decision).
- `dotnet` is not on `PATH` by default in this environment — run `export PATH="$HOME/.dotnet:$PATH"` first.
- `DbSeeder.SeedAsync` is idempotent and additive by secret-word-name-within-category — no migration needed for content changes (existing behavior, confirmed by reading `Data/DbSeeder.cs`).

---

## Task 1: Content — expanded seed-words.json (already written)

**Files:**
- Modify: `src/WordImposter.Web/Data/SeedData/seed-words.json`

**Status:** Already completed as part of design work — the file now contains 7 categories (حيوانات، طعام، أماكن، مهن، رياضة، أدوات منزلية، كرة القدم) at 30 words each (210 total), verified programmatically for zero duplicate secret words within any category. "كرة القدم" was removed from the general "رياضة" category's word list (promoted to its own dedicated category) and replaced with "كرة السلة" as a standalone entry.

- [ ] **Step 1: Verify the content is well-formed and the counts match the spec**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
python3 -c "
import json
with open('src/WordImposter.Web/Data/SeedData/seed-words.json', encoding='utf-8') as f:
    data = json.load(f)
assert len(data) == 7, f'expected 7 categories, got {len(data)}'
for cat in data:
    secrets = [w['secret'] for w in cat['words']]
    assert len(secrets) == 30, f'{cat[\"category\"]}: expected 30 words, got {len(secrets)}'
    assert len(set(secrets)) == 30, f'{cat[\"category\"]}: duplicate secret words found'
names = {c['category'] for c in data}
assert 'كرة القدم' in names, 'football category missing'
print('OK: 7 categories x 30 words, no duplicates, football category present')
"
```

Expected: `OK: 7 categories x 30 words, no duplicates, football category present`.

- [ ] **Step 2: Build and confirm the seed data loads without error against a fresh DB**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
rm -f /tmp/wi-seed-check.db
SQLITE_DB_PATH=/tmp/wi-seed-check.db dotnet run --project src/WordImposter.Web --urls http://localhost:5098 &
sleep 5
curl -s http://localhost:5098/Game/Setup | grep -o 'كرة القدم'
kill %1
```

Expected: `Build succeeded`, and `كرة القدم` appears in the category `<select>` on the Setup page (proves the new category seeded and is selectable).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Data/SeedData/seed-words.json
git commit -m "content: add football category and expand all categories to 30 words with Saudi flavor"
```

---

## Task 2: `GameEngine.BuildGuessOptions` + `GameRules.GuessOptionCount` (TDD)

**Files:**
- Modify: `src/WordImposter.Web/Services/GameEngine.cs`
- Test: `tests/WordImposter.Tests/GameEngineTests.cs`

**Interfaces:**
- Produces (consumed by Task 3): `GameRules.GuessOptionCount` (`const int` = 6), `GameEngine.BuildGuessOptions(string correctWord, IReadOnlyList<string> distractorPool, int optionCount, Random rng) -> IReadOnlyList<string>`.

- [ ] **Step 1: Write the failing tests**

Add to `tests/WordImposter.Tests/GameEngineTests.cs` (append as new `[Fact]`/`[Theory]` methods inside the existing `GameEngineTests` class):

```csharp
    [Fact]
    public void BuildGuessOptions_always_includes_the_correct_word()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };
        var rng = new Random(1);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Contains("أسد", options);
    }

    [Fact]
    public void BuildGuessOptions_returns_requested_count_when_pool_is_large_enough()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };
        var rng = new Random(1);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Equal(6, options.Count);
    }

    [Fact]
    public void BuildGuessOptions_has_no_duplicate_options()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };
        var rng = new Random(7);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Equal(options.Count, options.Distinct().Count());
    }

    [Fact]
    public void BuildGuessOptions_shrinks_to_pool_size_plus_one_when_pool_is_smaller_than_requested()
    {
        var pool = new[] { "فيل", "قطة" };
        var rng = new Random(1);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Equal(3, options.Count); // correct word + only 2 available distractors
        Assert.Contains("أسد", options);
        Assert.Contains("فيل", options);
        Assert.Contains("قطة", options);
    }

    [Fact]
    public void BuildGuessOptions_is_deterministic_for_a_given_seed()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };

        var first = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, new Random(99));
        var second = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, new Random(99));

        Assert.Equal(first, second);
    }
```

- [ ] **Step 2: Run tests to verify they fail (compile error — method doesn't exist yet)**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet test tests/WordImposter.Tests --filter "BuildGuessOptions" 2>&1 | tail -20
```

Expected: build error, `'GameEngine' does not contain a definition for 'BuildGuessOptions'`.

- [ ] **Step 3: Implement `GuessOptionCount` and `BuildGuessOptions`**

In `src/WordImposter.Web/Services/GameEngine.cs`, add `GuessOptionCount` to the existing `GameRules` class:

```csharp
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
```

Add this method to the existing `GameEngine` static class (near `AssignRoles`, since both take a `Random rng` for testable shuffling):

```csharp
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
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet test tests/WordImposter.Tests --filter "BuildGuessOptions" 2>&1 | tail -20
```

Expected: `Passed! - Failed: 0, Passed: 5, Skipped: 0, Total: 5`.

- [ ] **Step 5: Run the full test suite to confirm nothing else broke**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet test tests/WordImposter.Tests 2>&1 | tail -6
```

Expected: all tests passing (previous count + 5 new).

- [ ] **Step 6: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Services/GameEngine.cs tests/WordImposter.Tests/GameEngineTests.cs
git commit -m "feat: add GameEngine.BuildGuessOptions for multiple-choice final guess"
```

---

## Task 3: `GameSessionService.GetGuessOptionsAsync`

**Files:**
- Modify: `src/WordImposter.Web/Services/GameSessionService.cs`

**Interfaces:**
- Consumes: `GameEngine.BuildGuessOptions`, `GameRules.GuessOptionCount` (Task 2).
- Produces (consumed by Task 4): `GameSessionService.GetGuessOptionsAsync(Guid sessionId, CancellationToken ct) -> Task<IReadOnlyList<string>>`.

- [ ] **Step 1: Add the method**

Add this public method to `GameSessionService` (e.g. directly after `ProcessFinalGuessAsync`, before the private `CompleteGame` helper):

```csharp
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
```

- [ ] **Step 2: Build**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded.` 0 Warning(s), 0 Error(s).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Services/GameSessionService.cs
git commit -m "feat: add GameSessionService.GetGuessOptionsAsync"
```

---

## Task 4: Multiple-choice `FinalGuess` page

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/FinalGuess.cshtml.cs`
- Modify: `src/WordImposter.Web/Pages/Game/FinalGuess.cshtml`

**Interfaces:**
- Consumes: `GameSessionService.GetGuessOptionsAsync` (Task 3).
- `OnPostAsync(Guid id, string guess, CancellationToken ct)` signature and body are **unchanged** — only `OnGetAsync` and the view change.

- [ ] **Step 1: Replace `FinalGuess.cshtml.cs`'s `OnGetAsync`**

Full file:

```csharp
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
```

- [ ] **Step 2: Replace `FinalGuess.cshtml`**

Full file — replaces the free-text input with one immediate-submit form per option, matching `Vote.cshtml`'s existing pattern:

```cshtml
@page "{id:guid}"
@model WordImposter.Web.Pages.Game.FinalGuessModel
@{
    ViewData["Title"] = "التخمين الأخير";
}

<div class="space-y-6 text-center">
    <p class="text-xs text-amber-300">⚠️ تأكد أن بقية اللاعبين لا يشاهدون الشاشة الآن</p>
    <h1 class="font-display text-2xl font-extrabold text-red-300">🔥 فرصتك الأخيرة يا @Model.Guesser.Name</h1>
    <p class="text-sm text-[var(--color-ink-muted)]">اختر الكلمة السرية الصحيحة من بين الخيارات لتفوز رغم انكشافك.</p>

    <div class="space-y-2">
        @foreach (var option in Model.Options)
        {
            <form method="post" asp-route-id="@Model.Session.Id">
                <input type="hidden" name="guess" value="@option" />
                <button type="submit"
                        class="w-full rounded-2xl border-2 border-[var(--color-violet-border)] bg-black/20 px-4 py-3 text-lg transition active:scale-95 active:border-[var(--color-gold)]">
                    @option
                </button>
            </form>
        }
    </div>
</div>
```

- [ ] **Step 3: Build and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build -v minimal
dotnet test tests/WordImposter.Tests 2>&1 | tail -6
```

Expected: `Build succeeded.` 0 Warning(s), 0 Error(s); all tests still passing.

- [ ] **Step 4: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/FinalGuess.cshtml src/WordImposter.Web/Pages/Game/FinalGuess.cshtml.cs
git commit -m "feat: switch final guess to multiple-choice options instead of free text"
```

---

## Task 5: Losing-side funny caption on `Result.cshtml`

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/Result.cshtml`

**Interfaces:** none (self-contained view-only change; no `.cshtml.cs` touched).

- [ ] **Step 1: Replace `Result.cshtml`**

Full file — adds a `@{ }`-block-selected random caption (Saudi dialect, one pool per losing side) rendered under the existing winner banner. Nothing else in the file changes.

```cshtml
@page "{id:guid}"
@using WordImposter.Web.Data.Entities
@model WordImposter.Web.Pages.Game.ResultModel
@{
    ViewData["Title"] = "النتيجة";
    var crewWon = Model.Session.WinnerSide == WinnerSide.Crew;

    string ReasonText(WinReason? reason) => reason switch
    {
        WinReason.CrewByElimination => "الفريق نجح في كشف كل الدخلاء عبر التصويت",
        WinReason.ImposterAttrition => "عدد الدخلاء الباقين تعادل مع الفريق، فحسم الدخلاء الفوز",
        WinReason.ImposterSelfRevealCorrect => "الدخيل كشف نفسه وخمّن الكلمة السرية بشكل صحيح",
        WinReason.ImposterFinalGuessCorrect => "الدخيل انكشف بالتصويت، لكنه خمّن الكلمة السرية بشكل صحيح",
        WinReason.ImposterFinalGuessWrongAttrition => "الدخيل أخطأ التخمين، لكن الدخلاء الباقين تعادلوا مع الفريق فحسموا الفوز",
        _ => "",
    };

    string[] crewLostCaptions =
    [
        "يا جماعة! الدخيل لعب فيكم زي الكرة 😂⚽",
        "طلعتوا أسهل من حل الواجب بالإجازة 😅",
        "الدخيل خرج من بينكم مثل السمنة من العجين 🧈",
        "شكلكم ما تصلحون للتحقيقات 🕵️‍♂️💀",
        "لو كان فيه جائزة \"أسوأ محقق\" فزتوا فيها 🏆😂",
        "الدخيل ضحك عليكم وطلع يشرب قهوته 😎☕",
        "يبدو إنكم كنتوا مشغولين بالجوال 📱😂",
        "خيبة سنة! الدخيل داخل عليكم زي زوره 🎭",
    ];

    string[] imposterLostCaptions =
    [
        "يا خيبة! انكشفت أسرع من كذبة إبريل 😂",
        "حاولت تتذاكى بس طلعت أضعف حلقة 🔗😅",
        "طلعت أوضح من الشمس يا بطل 🌞😂",
        "خمّنت غلط زي واحد يجاوب بدون ما يذاكر 📝😭",
        "الفريق كشفك أسرع مما تتوقع 😂",
        "قالوا لك تتقن التمثيل بس طلعت فاشل 🎭💀",
        "روح تتعلم شوي تمثيل من المسلسلات 📺😂",
        "خسرت يا نجم! بس لا تحزن، كلها جولة 😂🌟",
    ];

    var captionPool = crewWon ? imposterLostCaptions : crewLostCaptions;
    var caption = captionPool[Random.Shared.Next(captionPool.Length)];
}

<div class="space-y-6 text-center">
    <div class="animate-pop-in card-glow p-8 @(crewWon ? "card-glow-crew" : "card-glow-imposter")">
        <p class="text-5xl" aria-hidden="true">@(crewWon ? "🏆" : "👑")</p>
        <h1 class="font-display mt-2 text-3xl font-black @(crewWon ? "text-emerald-300" : "text-red-300")">
            @(crewWon ? "فاز الفريق!" : "فاز الدخلاء!")
        </h1>
        <p class="mt-2 text-sm text-[var(--color-ink-muted)]">@ReasonText(Model.Session.WinReason)</p>
        <p class="mt-3 text-base font-bold">@caption</p>

        <div class="mt-4 rounded-xl bg-black/30 p-4">
            <p class="text-xs text-[var(--color-ink-muted)]">الكلمة السرية كانت</p>
            <p class="text-2xl font-bold">@Model.Session.WordPair!.SecretWord</p>
        </div>
    </div>

    <div class="space-y-2 text-right">
        <h2 class="text-sm font-semibold text-[var(--color-ink-muted)]">👥 اللاعبون</h2>
        @foreach (var player in Model.Session.Players.OrderBy(p => p.TurnOrder))
        {
            <div class="card-glow flex items-center justify-between px-4 py-3">
                <span class="flex items-center gap-2">
                    @player.Name
                    @if (player.IsEliminated)
                    {
                        <span class="text-xs text-[var(--color-ink-muted)]">(أُقصي)</span>
                    }
                </span>
                @if (player.IsImposter)
                {
                    <span class="rounded-full bg-red-900/60 px-3 py-1 text-xs font-bold text-red-300">🕵️ دخيل</span>
                }
                else
                {
                    <span class="rounded-full bg-emerald-900/60 px-3 py-1 text-xs font-bold text-emerald-300">🎭 فريق</span>
                }
            </div>
        }
    </div>

    <a asp-page="/Game/Setup" class="btn-game">
        🔁 لعبة جديدة
    </a>
</div>
```

- [ ] **Step 2: Build and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build -v minimal
```

Expected: `Build succeeded.` 0 Warning(s), 0 Error(s).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/Result.cshtml
git commit -m "feat: add randomized Saudi-dialect losing-side caption to result page"
```

---

## Task 6: Full verification pass

**Files:** none (verification only).

- [ ] **Step 1: Full build + test**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build -v minimal
dotnet test tests/WordImposter.Tests
```

Expected: `Build succeeded.` 0 Warning(s), 0 Error(s); all tests passing (original count + 5 new `BuildGuessOptions` tests).

- [ ] **Step 2: Manual end-to-end playthrough**

Run the app (`dotnet run --project src/WordImposter.Web`), start a game selecting the "كرة القدم" category, play through to a final-guess scenario (self-reveal as imposter, or get voted out as the imposter), and confirm: (a) 6 distinct button options appear, one of which is the real secret word; (b) picking the correct one shows the imposter-win result with a randomized caption from the imposter-won pool; (c) picking wrong and losing shows a caption from the crew-won pool (or continues the round if attrition doesn't trigger yet). Confirm the football category's words feel coherent (Saudi + international mix) and no category shows fewer than 6 distinct options.

- [ ] **Step 3: If everything passes, nothing further to commit** — Tasks 1–5 already cover every file changed.

---

## Self-Review Notes

- **Spec coverage:** every section of the design spec (content expansion, football category, `BuildGuessOptions`, `GetGuessOptionsAsync`, FinalGuess page, Result page caption) has a corresponding task.
- **Placeholder scan:** no TBD/TODO; all code blocks are complete, runnable, and the content task's data was already written and verified (7×30, no dupes) rather than described abstractly.
- **Type/name consistency:** `GameRules.GuessOptionCount` and `GameEngine.BuildGuessOptions` (Task 2) are the only new symbols, and Tasks 3–4 reference them with matching names/signatures throughout.
- **Constraint check:** `IsCorrectGuess`/`NormalizeArabic`/`ProcessFinalGuessAsync` are untouched in every task — confirmed by re-reading each task's diff scope against the Global Constraints.
