# Gaming UI Redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Re-skin every page of the "الدخيل" (WordImposter) Razor Pages app with a dark purple/gold "Playful Cartoon" gaming look, using CSS-only motion (entrance fades, a press effect, a pop-in reveal) and Alpine.js already in the project — with zero changes to any `.cshtml.cs`, `Services/`, `Data/`, or `GameEngine` logic.

**Architecture:** Pure presentation-layer change. One shared design-token/utility layer added to `wwwroot/css/input.css` (compiled by the existing Tailwind CLI MSBuild target into `site.css`), consumed by class names across `_Layout.cshtml` and every page under `Pages/Game/`. No new npm/CDN dependency — only one additional Google Fonts family appended to the font `<link>` that's already in `_Layout.cshtml`.

**Tech Stack:** ASP.NET Core Razor Pages (.NET 10), Tailwind CSS v4 (standalone CLI, no Node), Alpine.js (CDN, already loaded), plain CSS `@keyframes`/custom properties for motion.

## Global Constraints

- Do not modify any `.cshtml.cs`, `Pages/Game/PhaseRouting.cs`, `Services/`, `Data/`, or test files — visual-only change (from spec).
- No new package, npm dependency, or CDN script. The only new network fetch is one extra Google Fonts family added to the existing font `<link>` in `_Layout.cshtml` (from spec).
- All custom animations must be disabled/simplified under `@media (prefers-reduced-motion: reduce)` (from spec).
- RTL Arabic layout (`dir="rtl"`) must be preserved on every page (from spec, existing behavior).
- `dotnet` is not on `PATH` in this environment — every command below must run with `export PATH="$HOME/.dotnet:$PATH"` first (verified: `$HOME/.dotnet/dotnet --version` → `10.0.302`).
- Since this is a markup/CSS-only change with no new business logic, there are no new unit tests to write. Each task's "test" step is: (a) `dotnet build` succeeds with zero errors/warnings, (b) the existing `dotnet test tests/WordImposter.Tests` suite stays green, (c) a `curl` of the rendered HTML for the touched page contains the expected new class names (proves the view compiled and rendered, not just parsed).

---

## Task 1: Design tokens & shared CSS utilities

**Files:**
- Modify: `src/WordImposter.Web/wwwroot/css/input.css`

**Interfaces:**
- Produces (consumed by every later task): CSS custom properties `--font-display`, `--color-bg-start`, `--color-bg-end`, `--color-gold`, `--color-gold-light`, `--color-gold-dark`, `--color-violet`, `--color-violet-border`, `--color-imposter`, `--color-imposter-dark`, `--color-crew`, `--color-crew-dark`, `--color-ink`, `--color-ink-muted`; utility classes `.font-display`, `.bg-blobs` (+ its `span` children), `.btn-game`, `.btn-game-imposter`, `.card-glow`, `.card-glow-imposter`, `.card-glow-crew`, `.input-tension`, `.animate-pop-in`, `.animate-stagger-fade`.

- [ ] **Step 1: Replace the full contents of `input.css`**

```css
@import "tailwindcss";

@theme {
  --font-sans: "Cairo", "Tajawal", sans-serif;
  --font-display: "Baloo Bhaijaan 2", "Cairo", sans-serif;

  --color-bg-start: #120b22;
  --color-bg-end: #1e1033;

  --color-gold: #f5b942;
  --color-gold-light: #ffd374;
  --color-gold-dark: #c98a1f;

  --color-violet: #8b5cf6;
  --color-violet-border: #5b3aa8;

  --color-imposter: #ef4444;
  --color-imposter-dark: #7f1d1d;
  --color-crew: #10b981;
  --color-crew-dark: #064e3b;

  --color-ink: #f3ecff;
  --color-ink-muted: #b8a8d9;
}

html {
  font-family: var(--font-sans);
}

body {
  background:
    radial-gradient(circle at 20% -10%, color-mix(in srgb, var(--color-violet) 25%, transparent), transparent 60%),
    linear-gradient(160deg, var(--color-bg-start), var(--color-bg-end));
  background-attachment: fixed;
  color: var(--color-ink);
}

.font-display {
  font-family: var(--font-display);
}

.bg-blobs {
  position: fixed;
  inset: 0;
  overflow: hidden;
  z-index: -1;
  pointer-events: none;
}

.bg-blobs span {
  position: absolute;
  border-radius: 9999px;
  filter: blur(60px);
  opacity: 0.35;
}

.bg-blobs span:nth-child(1) {
  top: -10%;
  right: -10%;
  width: 16rem;
  height: 16rem;
  background: var(--color-violet);
  animation: float-blob 18s ease-in-out infinite;
}

.bg-blobs span:nth-child(2) {
  bottom: -15%;
  left: -10%;
  width: 20rem;
  height: 20rem;
  background: var(--color-gold);
  animation: float-blob 22s ease-in-out infinite reverse;
}

.btn-game {
  display: block;
  width: 100%;
  border-radius: 1.25rem;
  padding: 1rem 1.5rem;
  font-size: 1.125rem;
  font-weight: 800;
  text-align: center;
  color: #2a1b00;
  background: var(--color-gold);
  border-bottom: 4px solid var(--color-gold-dark);
  transition: transform 0.1s ease, border-bottom-width 0.1s ease;
}

.btn-game:active {
  transform: translateY(2px);
  border-bottom-width: 2px;
}

.btn-game-imposter {
  color: #fff;
  background: var(--color-imposter);
  border-bottom-color: var(--color-imposter-dark);
}

.card-glow {
  border-radius: 1.5rem;
  border-width: 2px;
  border-style: solid;
  border-color: var(--color-violet-border);
  background: color-mix(in srgb, var(--color-violet) 12%, #1a1030);
  box-shadow: 0 0 24px -8px color-mix(in srgb, var(--color-violet) 60%, transparent);
}

.card-glow.card-glow-imposter {
  border-color: var(--color-imposter-dark);
  background: color-mix(in srgb, var(--color-imposter) 15%, #1a1030);
  box-shadow: 0 0 24px -8px color-mix(in srgb, var(--color-imposter) 60%, transparent);
}

.card-glow.card-glow-crew {
  border-color: var(--color-crew-dark);
  background: color-mix(in srgb, var(--color-crew) 15%, #1a1030);
  box-shadow: 0 0 24px -8px color-mix(in srgb, var(--color-crew) 60%, transparent);
}

.input-tension {
  animation: gold-pulse 1.8s ease-in-out infinite;
}

@keyframes float-blob {
  0%, 100% { transform: translate(0, 0) scale(1); }
  50% { transform: translate(-20px, 30px) scale(1.1); }
}

@keyframes gold-pulse {
  0%, 100% { box-shadow: 0 0 0 0 color-mix(in srgb, var(--color-gold) 45%, transparent); }
  50% { box-shadow: 0 0 0 8px color-mix(in srgb, var(--color-gold) 0%, transparent); }
}

@keyframes pop-in {
  0% { opacity: 0; transform: scale(0.8); }
  60% { opacity: 1; transform: scale(1.05); }
  100% { opacity: 1; transform: scale(1); }
}

@keyframes stagger-fade {
  from { opacity: 0; transform: translateY(8px); }
  to { opacity: 1; transform: translateY(0); }
}

.animate-pop-in {
  animation: pop-in 0.4s ease-out both;
}

.animate-stagger-fade {
  animation: stagger-fade 0.4s ease-out both;
}

@media (prefers-reduced-motion: reduce) {
  .bg-blobs span,
  .animate-pop-in,
  .animate-stagger-fade,
  .input-tension {
    animation: none !important;
  }
}
```

- [ ] **Step 2: Build and confirm Tailwind regenerates `site.css` without error**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded.` with 0 Warning(s), 0 Error(s). Then confirm the new tokens landed in the compiled output:

```bash
grep -c "font-display" src/WordImposter.Web/wwwroot/css/site.css
```

Expected: a non-zero count (Tailwind's minifier keeps the custom property/class names as literal strings).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/wwwroot/css/input.css src/WordImposter.Web/wwwroot/css/site.css
git commit -m "style: add purple/gold gaming design tokens and motion utilities"
```

---

## Task 2: Layout shell (`_Layout.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Shared/_Layout.cshtml`

**Interfaces:**
- Consumes: `.bg-blobs`, `.font-display`, CSS vars from Task 1.
- Produces: nothing new consumed by later tasks (later tasks only rely on Task 1's classes, not on layout internals).

- [ ] **Step 1: Replace the full contents of `_Layout.cshtml`**

```cshtml
<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0" />
    <title>@ViewData["Title"] - الدخيل</title>
    <link rel="preconnect" href="https://fonts.googleapis.com" />
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
    <link href="https://fonts.googleapis.com/css2?family=Baloo+Bhaijaan+2:wght@600;700;800&family=Cairo:wght@400;600;700;800&display=swap" rel="stylesheet" />
    <link rel="stylesheet" href="~/css/site.css" asp-append-version="true" />
    <script defer src="https://cdn.jsdelivr.net/npm/alpinejs@3.x.x/dist/cdn.min.js"></script>
</head>
<body class="relative min-h-screen antialiased">
    <div class="bg-blobs" aria-hidden="true"><span></span><span></span></div>

    <div class="mx-auto flex min-h-screen max-w-md flex-col px-4 py-6">
        <header class="mb-6 flex items-center justify-between">
            <a class="font-display flex items-center gap-2 text-2xl font-extrabold tracking-tight" asp-area="" asp-page="/Index">
                <span aria-hidden="true">🎭</span>
                <span class="bg-gradient-to-l from-[var(--color-gold-light)] to-[var(--color-violet)] bg-clip-text text-transparent">الدخيل</span>
            </a>
        </header>

        <main class="flex-1">
            @RenderBody()
        </main>

        <footer class="mt-10 pt-4 text-center text-xs text-[var(--color-ink-muted)]">
            <span class="rounded-full border border-[var(--color-violet-border)]/50 px-3 py-1">لعبة استنتاج اجتماعي لمجموعة واحدة، على جهاز واحد</span>
        </footer>
    </div>

    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

- [ ] **Step 2: Build, run, and verify the rendered home page carries the new shell**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
dotnet run --project src/WordImposter.Web --urls http://localhost:5099 &
sleep 4
curl -s http://localhost:5099/ | grep -o 'bg-blobs\|font-display\|Baloo+Bhaijaan' | sort -u
kill %1
```

Expected: `Build succeeded`, and the grep prints all three of `bg-blobs`, `font-display`, `Baloo+Bhaijaan` (proves the layout rendered and the font link is present).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Shared/_Layout.cshtml
git commit -m "style: restyle shared layout shell with gaming header and background"
```

---

## Task 3: Home page (`Index.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Index.cshtml`

**Interfaces:**
- Consumes: `.btn-game`, `.card-glow`, `.animate-stagger-fade`, `--color-gold-light`, `--color-ink-muted` from Task 1.

- [ ] **Step 1: Replace the full contents of `Index.cshtml`**

```cshtml
@page
@model IndexModel
@{
    ViewData["Title"] = "الرئيسية";
}

<div class="flex flex-col items-center gap-8 pt-6 text-center">
    <div class="animate-stagger-fade space-y-3">
        <h1 class="font-display text-4xl font-extrabold text-[var(--color-gold-light)] drop-shadow-[0_0_18px_rgba(245,185,66,0.35)]">مين الدخيل؟ 🎭</h1>
        <p class="text-[var(--color-ink-muted)]">
            الجميع يعرف الكلمة السرية، إلا "الدخيل". تحدثوا بتلميحات، اكتشفوا من بينكم لا يعرف الكلمة،
            وحاول الدخيل الاندماج... أو خمّن الكلمة وافز فورًا.
        </p>
    </div>

    <a asp-page="/Game/Setup" class="btn-game animate-stagger-fade" style="animation-delay: 0.1s">
        🕹️ ابدأ لعبة جديدة
    </a>

    <ul class="w-full space-y-2 text-right text-sm">
        <li class="card-glow animate-stagger-fade flex items-center gap-3 p-3" style="animation-delay: 0.2s">
            <span class="text-xl" aria-hidden="true">📱</span>
            <span>مررّوا جهازًا واحدًا بينكم — لا حاجة لإنترنت أو أجهزة متعددة</span>
        </li>
        <li class="card-glow animate-stagger-fade flex items-center gap-3 p-3" style="animation-delay: 0.3s">
            <span class="text-xl" aria-hidden="true">👥</span>
            <span>٤ لاعبين على الأقل، وعدد دخلاء تختارونه بأنفسكم</span>
        </li>
        <li class="card-glow animate-stagger-fade flex items-center gap-3 p-3" style="animation-delay: 0.4s">
            <span class="text-xl" aria-hidden="true">🕵️</span>
            <span>الدخيل يقدر يكشف نفسه في أي وقت ويخمّن الكلمة للفوز الفوري</span>
        </li>
    </ul>
</div>
```

- [ ] **Step 2: Build, run, and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
dotnet run --project src/WordImposter.Web --urls http://localhost:5099 &
sleep 4
curl -s http://localhost:5099/ | grep -o 'btn-game\|card-glow' | sort -u
kill %1
```

Expected: `Build succeeded`, grep prints both `btn-game` and `card-glow`.

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Index.cshtml
git commit -m "style: restyle home page with gaming CTA and feature cards"
```

---

## Task 4: Setup page (`Setup.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/Setup.cshtml`

**Interfaces:**
- Consumes: `.btn-game`, `.card-glow`, `.card-glow-imposter` (used together as `class="card-glow card-glow-imposter"`), CSS vars from Task 1.
- Preserves: the existing `setupForm(initialPlayers, initialImposters)` Alpine component and its `@page`/handler wiring — logic untouched, only class attributes and copy (emoji prefixes on headings) change.

- [ ] **Step 1: Replace the full contents of `Setup.cshtml`**

```cshtml
@page
@model WordImposter.Web.Pages.Game.SetupModel
@{
    ViewData["Title"] = "لعبة جديدة";
}

<div x-data='setupForm(@Html.Raw(System.Text.Json.JsonSerializer.Serialize(Model.PlayerNames)), @Model.ImposterCount)' class="space-y-6">
    <h1 class="font-display text-2xl font-extrabold text-[var(--color-gold-light)]">لعبة جديدة 🎮</h1>

    @if (!ModelState.IsValid)
    {
        <div class="card-glow card-glow-imposter p-3 text-sm text-red-200">
            @foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                <p>@error.ErrorMessage</p>
            }
        </div>
    }

    <form method="post" class="space-y-6">
        <section class="space-y-2">
            <h2 class="text-sm font-semibold text-[var(--color-ink-muted)]">👥 اللاعبون</h2>

            <template x-for="(name, index) in players" :key="index">
                <div class="flex items-center gap-2">
                    <input :name="'PlayerNames[' + index + ']'" x-model="players[index]" type="text"
                           :placeholder="'اللاعب ' + (index + 1)"
                           class="w-full rounded-2xl border-2 border-[var(--color-violet-border)] bg-black/20 px-4 py-3 text-right placeholder:text-[var(--color-ink-muted)] focus:border-[var(--color-gold)] focus:outline-none" />
                    <button type="button" @@click="removePlayer(index)" x-show="players.length > 4"
                            class="shrink-0 rounded-2xl border-2 border-[var(--color-violet-border)] px-3 py-3 text-[var(--color-ink-muted)]">✕</button>
                </div>
            </template>

            <button type="button" @@click="addPlayer()" x-show="players.length < 16"
                    class="w-full rounded-2xl border-2 border-dashed border-[var(--color-violet-border)] py-3 text-sm text-[var(--color-ink-muted)]">
                + إضافة لاعب
            </button>
        </section>

        <section class="space-y-2">
            <h2 class="text-sm font-semibold text-[var(--color-ink-muted)]">🕵️ عدد الدخلاء</h2>
            <div class="flex items-center gap-3">
                <button type="button" @@click="imposterCount = Math.max(1, imposterCount - 1)"
                        class="h-12 w-12 rounded-full border-2 border-[var(--color-violet-border)] text-xl font-bold text-[var(--color-gold-light)] active:scale-90">−</button>
                <input name="ImposterCount" type="number" x-model.number="imposterCount" readonly
                       class="w-16 rounded-2xl border-2 border-[var(--color-violet-border)] bg-black/20 py-3 text-center text-lg font-bold" />
                <button type="button" @@click="imposterCount = Math.min(maxImposters, imposterCount + 1)"
                        class="h-12 w-12 rounded-full border-2 border-[var(--color-violet-border)] text-xl font-bold text-[var(--color-gold-light)] active:scale-90">+</button>
                <span class="text-xs text-[var(--color-ink-muted)]">الحد الأقصى: <span x-text="maxImposters"></span></span>
            </div>
        </section>

        <section class="space-y-2">
            <h2 class="text-sm font-semibold text-[var(--color-ink-muted)]">🎯 الفئة</h2>
            <select name="CategoryId" asp-items="Model.Categories"
                    class="w-full rounded-2xl border-2 border-[var(--color-violet-border)] bg-black/20 px-4 py-3">
                <option value="">عشوائي</option>
            </select>
        </section>

        <label class="card-glow flex items-center justify-between px-4 py-3">
            <span class="text-sm">💡 تلميح للدخيل في الجولة الأولى</span>
            <input type="checkbox" name="HintEnabled" value="true" class="h-5 w-5" />
        </label>

        <button type="submit" class="btn-game">
            🚀 بدء اللعبة
        </button>
    </form>
</div>

@section Scripts {
    <script>
        function setupForm(initialPlayers, initialImposters) {
            return {
                players: initialPlayers && initialPlayers.length >= 4 ? initialPlayers : ['', '', '', ''],
                imposterCount: initialImposters || 1,
                get maxImposters() {
                    return Math.max(1, Math.floor((this.players.length - 1) / 2));
                },
                addPlayer() { this.players.push(''); },
                removePlayer(i) { if (this.players.length > 4) this.players.splice(i, 1); },
            };
        }
    </script>
}
```

- [ ] **Step 2: Build, run, and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
dotnet run --project src/WordImposter.Web --urls http://localhost:5099 &
sleep 4
curl -s http://localhost:5099/Game/Setup | grep -o 'btn-game\|setupForm' | sort -u
kill %1
```

Expected: `Build succeeded`, grep prints both `btn-game` and `setupForm` (the Alpine component name — confirms the interactive form logic still wired).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/Setup.cshtml
git commit -m "style: restyle game setup page with stepper controls"
```

---

## Task 5: Self-reveal chooser page (`SelfReveal.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/SelfReveal.cshtml`

**Interfaces:**
- Consumes: `.card-glow` from Task 1.
- Note: this page is the "pick your name if you're outing yourself as the imposter" menu — not the role-reveal card (that's `Reveal.cshtml`, handled in Task 8). It gets the standard card treatment, no flip/pop-in.

- [ ] **Step 1: Replace the full contents of `SelfReveal.cshtml`**

```cshtml
@page "{id:guid}"
@model WordImposter.Web.Pages.Game.SelfRevealModel
@{
    ViewData["Title"] = "كشف الدخيل";
}

<div class="space-y-6 text-center">
    <h1 class="font-display text-2xl font-extrabold text-[var(--color-gold-light)]">من أنت؟ 🎭</h1>
    <p class="text-sm text-[var(--color-ink-muted)]">اختر اسمك فقط إن كنت الدخيل وتريد الكشف عن نفسك وتخمين الكلمة.</p>

    @if (Model.ShowNotImposterMessage)
    {
        <div class="card-glow p-3 text-sm text-amber-200">
            أنت لست الدخيل! عد إلى النقاش.
        </div>
    }

    <div class="space-y-2">
        @foreach (var player in Model.ActivePlayers)
        {
            <form method="post" asp-route-id="@Model.Session.Id">
                <input type="hidden" name="playerId" value="@player.Id" />
                <button type="submit" class="card-glow w-full px-4 py-3 text-right active:scale-[0.98]">
                    @player.Name
                </button>
            </form>
        }
    </div>

    <a asp-page="/Game/Discussion" asp-route-id="@Model.Session.Id" class="block text-sm text-[var(--color-ink-muted)]">
        ← رجوع للنقاش
    </a>
</div>
```

- [ ] **Step 2: Build and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded` with 0 Warning(s), 0 Error(s). (This page requires a live game session GUID to render behind routing, so it's checked by successful Razor compilation here; Task 11 exercises it live via a full played-through session.)

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/SelfReveal.cshtml
git commit -m "style: restyle self-reveal chooser page"
```

---

## Task 6: Discussion page (`Discussion.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/Discussion.cshtml`

**Interfaces:**
- Consumes: `.btn-game`, `.card-glow`, `.animate-stagger-fade`, CSS vars from Task 1.

- [ ] **Step 1: Replace the full contents of `Discussion.cshtml`**

```cshtml
@page "{id:guid}"
@model WordImposter.Web.Pages.Game.DiscussionModel
@{
    ViewData["Title"] = "النقاش";
}

<div class="space-y-6">
    <div class="animate-stagger-fade text-center">
        <p class="text-sm text-[var(--color-ink-muted)]">الجولة @Model.Session.CurrentRound</p>
        <h1 class="font-display text-2xl font-extrabold text-[var(--color-gold-light)]">🔥 وقت النقاش</h1>
        <p class="mt-1 text-sm text-[var(--color-ink-muted)]">كل لاعب يقول كلمة مرتبطة بالكلمة السرية دون أن يفضحها.</p>
    </div>

    <ol class="space-y-2">
        @foreach (var player in Model.ActivePlayers)
        {
            <li class="card-glow flex items-center gap-3 px-4 py-3">
                <span class="flex h-7 w-7 items-center justify-center rounded-full bg-[var(--color-violet)] text-xs font-bold text-white">@(player.TurnOrder + 1)</span>
                <span>@player.Name</span>
            </li>
        }
    </ol>

    <form method="post" asp-page-handler="StartVoting" asp-route-id="@Model.Session.Id">
        <button type="submit" class="btn-game">
            🗳️ بدء التصويت
        </button>
    </form>

    <a asp-page="/Game/SelfReveal" asp-route-id="@Model.Session.Id"
       class="block w-full rounded-2xl border-2 border-[var(--color-imposter-dark)] px-6 py-4 text-center font-bold text-red-300">
        🕵️ أنا الدخيل وأريد الكشف عن نفسي
    </a>
</div>
```

- [ ] **Step 2: Build and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded` with 0 Warning(s), 0 Error(s).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/Discussion.cshtml
git commit -m "style: restyle discussion page with numbered turn cards"
```

---

## Task 7: Vote page (`Vote.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/Vote.cshtml`

**Interfaces:**
- Consumes: `.card-glow`, `.card-glow-imposter`, CSS vars from Task 1.
- Note: each candidate button already submits its own `<form>` immediately (no separate "confirm" step exists in the current handler) — kept as-is; only visual/press feedback added (`active:scale-95` + gold border flash), no restructuring of the vote submission flow.

- [ ] **Step 1: Replace the full contents of `Vote.cshtml`**

```cshtml
@page "{id:guid}"
@model WordImposter.Web.Pages.Game.VoteModel
@{
    ViewData["Title"] = "التصويت";
    var totalActive = WordImposter.Web.Services.GameEngine.ActivePlayers(Model.Session.Players).Count;
}

<div class="space-y-6 text-center">
    <p class="text-sm text-[var(--color-ink-muted)]">صوّت @Model.VotedCount من @totalActive</p>
    <h1 class="font-display text-2xl font-extrabold text-[var(--color-gold-light)]">🗳️ من هو الدخيل برأيك؟</h1>

    @if (Model.Error is not null)
    {
        <div class="card-glow card-glow-imposter p-3 text-sm text-red-200">@Model.Error</div>
    }

    @if (Model.CurrentVoter is null)
    {
        <p>جارٍ الحساب...</p>
    }
    else
    {
        <div class="card-glow space-y-4 p-6">
            <p class="text-xs text-amber-300">⚠️ تأكد أن بقية اللاعبين لا يشاهدون الشاشة الآن</p>
            <p class="text-sm text-[var(--color-ink-muted)]">دور التصويت</p>
            <p class="font-display text-2xl font-black text-[var(--color-gold-light)]">@Model.CurrentVoter.Name</p>

            <div class="space-y-2 pt-2">
                @foreach (var candidate in Model.Candidates)
                {
                    <form method="post" asp-route-id="@Model.Session.Id">
                        <input type="hidden" name="voterId" value="@Model.CurrentVoter.Id" />
                        <input type="hidden" name="votedForId" value="@candidate.Id" />
                        <button type="submit"
                                class="w-full rounded-2xl border-2 border-[var(--color-violet-border)] bg-black/20 px-4 py-3 transition active:scale-95 active:border-[var(--color-gold)]">
                            @candidate.Name
                        </button>
                    </form>
                }
            </div>
        </div>
    }
</div>
```

- [ ] **Step 2: Build and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded` with 0 Warning(s), 0 Error(s).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/Vote.cshtml
git commit -m "style: restyle voting page with press feedback on candidate buttons"
```

---

## Task 8: Role-reveal page (`Reveal.cshtml`) — flagship reveal moment

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/Reveal.cshtml`

**Interfaces:**
- Consumes: `.btn-game`, `.card-glow`, `.card-glow-imposter`, `.card-glow-crew`, `.animate-pop-in`, CSS vars from Task 1.
- Note: the front (locked, "pass the device") and back (revealed role) states are two separate server-rendered responses (a full POST via `asp-page-handler="Reveal"`, not a client-side toggle) — so the "reveal" is delivered as a `.animate-pop-in` entrance on the freshly-rendered colored card, not a CSS 3D flip (a flip needs both faces in the same DOM at once, which isn't how this handler works — this is a deliberate simplification from the initial spec).

- [ ] **Step 1: Replace the full contents of `Reveal.cshtml`**

```cshtml
@page "{id:guid}"
@model WordImposter.Web.Pages.Game.RevealModel
@{
    ViewData["Title"] = "كشف الأدوار";
    var revealedCount = Model.Session.Players.Count(p => p.HasRevealedRole);
}

<div class="space-y-6 text-center">
    <p class="text-sm text-[var(--color-ink-muted)]">لاعب @(revealedCount + 1) من @Model.Session.Players.Count</p>

    @if (Model.CurrentPlayer is null)
    {
        <p>جارٍ التحميل...</p>
    }
    else if (!Model.Revealed)
    {
        <div class="card-glow space-y-6 p-8">
            <p class="text-xs text-amber-300">⚠️ تأكد أن بقية اللاعبين لا يشاهدون الشاشة الآن</p>
            <h2 class="font-display text-2xl font-extrabold">🤫 مرر الجهاز إلى</h2>
            <p class="font-display text-3xl font-black text-[var(--color-gold-light)]">@Model.CurrentPlayer.Name</p>

            <form method="post" asp-page-handler="Reveal" asp-route-id="@Model.Session.Id">
                <button type="submit" class="btn-game">
                    👁️ اضغط للكشف عن دورك
                </button>
            </form>
        </div>
    }
    else
    {
        var player = Model.CurrentPlayer;
        var wordPair = Model.Session.WordPair!;

        <div class="animate-pop-in card-glow space-y-6 p-8 @(player.IsImposter ? "card-glow-imposter" : "card-glow-crew")">
            @if (player.IsImposter)
            {
                <h2 class="font-display text-3xl font-black text-red-300">🕵️ أنت الدخيل!</h2>
                <p class="text-[var(--color-ink-muted)]">أنت لا تعرف الكلمة السرية. حاول الاندماج مع البقية دون أن يكتشفوك.</p>

                @if (Model.Session.HintEnabled && !string.IsNullOrWhiteSpace(wordPair.HintWord))
                {
                    <div class="rounded-xl bg-black/30 p-4">
                        <p class="text-xs text-[var(--color-ink-muted)]">تلميحك للجولة الأولى</p>
                        <p class="text-xl font-bold">@wordPair.HintWord</p>
                    </div>
                }
            }
            else
            {
                <h2 class="text-lg text-[var(--color-ink-muted)]">🎭 الكلمة السرية</h2>
                <p class="font-display text-3xl font-black text-emerald-300">@wordPair.SecretWord</p>
                <p class="text-sm text-[var(--color-ink-muted)]">تحدث عنها بتلميحات دون أن تفضح الدخيل.</p>
            }

            <form method="post" asp-page-handler="Advance" asp-route-id="@Model.Session.Id">
                <button type="submit" class="btn-game">
                    ➡️ أخفِ ومرر للاعب التالي
                </button>
            </form>
        </div>
    }
</div>
```

- [ ] **Step 2: Build and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded` with 0 Warning(s), 0 Error(s).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/Reveal.cshtml
git commit -m "style: restyle role-reveal page with pop-in glow card"
```

---

## Task 9: Final guess page (`FinalGuess.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/FinalGuess.cshtml`

**Interfaces:**
- Consumes: `.btn-game`, `.btn-game-imposter`, `.input-tension`, CSS vars from Task 1.

- [ ] **Step 1: Replace the full contents of `FinalGuess.cshtml`**

```cshtml
@page "{id:guid}"
@model WordImposter.Web.Pages.Game.FinalGuessModel
@{
    ViewData["Title"] = "التخمين الأخير";
}

<div class="space-y-6 text-center">
    <p class="text-xs text-amber-300">⚠️ تأكد أن بقية اللاعبين لا يشاهدون الشاشة الآن</p>
    <h1 class="font-display text-2xl font-extrabold text-red-300">🔥 فرصتك الأخيرة يا @Model.Guesser.Name</h1>
    <p class="text-sm text-[var(--color-ink-muted)]">خمّن الكلمة السرية بدقة لتفوز رغم انكشافك.</p>

    <form method="post" asp-route-id="@Model.Session.Id" class="space-y-4">
        <input name="guess" type="text" autofocus
               class="input-tension w-full rounded-2xl border-2 border-[var(--color-gold)] bg-black/20 px-4 py-4 text-center text-xl focus:border-[var(--color-gold-light)] focus:outline-none"
               placeholder="اكتب تخمينك هنا" />
        <button type="submit" class="btn-game btn-game-imposter">
            🕵️ تأكيد التخمين
        </button>
    </form>
</div>
```

- [ ] **Step 2: Build and verify**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded` with 0 Warning(s), 0 Error(s).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/FinalGuess.cshtml
git commit -m "style: restyle final-guess page with tension-pulse input"
```

---

## Task 10: Result page (`Result.cshtml`)

**Files:**
- Modify: `src/WordImposter.Web/Pages/Game/Result.cshtml`

**Interfaces:**
- Consumes: `.btn-game`, `.card-glow`, `.card-glow-imposter`, `.card-glow-crew`, `.animate-pop-in`, CSS vars from Task 1.

- [ ] **Step 1: Replace the full contents of `Result.cshtml`**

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
}

<div class="space-y-6 text-center">
    <div class="animate-pop-in card-glow p-8 @(crewWon ? "card-glow-crew" : "card-glow-imposter")">
        <p class="text-5xl" aria-hidden="true">@(crewWon ? "🏆" : "👑")</p>
        <h1 class="font-display mt-2 text-3xl font-black @(crewWon ? "text-emerald-300" : "text-red-300")">
            @(crewWon ? "فاز الفريق!" : "فاز الدخلاء!")
        </h1>
        <p class="mt-2 text-sm text-[var(--color-ink-muted)]">@ReasonText(Model.Session.WinReason)</p>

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
dotnet build src/WordImposter.Web -v minimal
```

Expected: `Build succeeded` with 0 Warning(s), 0 Error(s).

- [ ] **Step 3: Commit**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git add src/WordImposter.Web/Pages/Game/Result.cshtml
git commit -m "style: restyle result page with trophy pop-in banner"
```

---

## Task 11: Full verification pass

**Files:** none (verification only).

**Interfaces:** none — this task exercises everything built in Tasks 1–10 end to end.

- [ ] **Step 1: Full clean build**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet build -v minimal
```

Expected: `Build succeeded.` 0 Warning(s), 0 Error(s), across both `WordImposter.Web` and `WordImposter.Tests`.

- [ ] **Step 2: Run the existing test suite (proves no logic regressed)**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet test tests/WordImposter.Tests
```

Expected: all tests pass (same count as before this redesign — this change touches no file under test).

- [ ] **Step 3: Play a full game end-to-end against the running app**

```bash
export PATH="$HOME/.dotnet:$PATH"
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
dotnet run --project src/WordImposter.Web --urls http://localhost:5099 &
sleep 5
curl -s -c /tmp/wi-cookies.txt http://localhost:5099/Game/Setup | grep -o 'btn-game' | head -1
kill %1
```

Expected: `btn-game` printed (page reachable). Then manually open `http://localhost:5099` in a browser and walk the real flow once: Home → New Game (add 4+ names, pick imposter count) → Start → tap through Reveal for each player (confirm the colored pop-in card shows the right role/word with correct contrast) → Discussion → Vote (confirm press feedback) → Result (confirm trophy banner and color swap for both a crew-win and an imposter-win scenario if time allows). Confirm no layout overflow/clipping on a narrow (375px) mobile viewport, and that toggling "prefers reduced motion" in devtools removes the blob/pop-in/pulse animations.

- [ ] **Step 4: Final review commit (only if any stray fixes were needed during the walkthrough)**

```bash
cd /Users/mubarakalobathani/Desktop/Projects/WordImposter
git status --short
```

If the walkthrough required no fixes, there is nothing to commit here — Tasks 1–10 already cover every file. If a fix was needed, stage only the specific file(s) changed and commit with a message describing the visual bug fixed.

---

## Self-Review Notes

- **Spec coverage:** every page listed in the spec's page table (Layout, Index, Setup, SelfReveal, Discussion, Vote, Reveal, FinalGuess, Result) has its own task. Design tokens task covers the full palette/typography/shape/motion-utility spec section.
- **Deviation from spec (documented in Task 8):** the spec described a client-side 3D "flip card" for the role reveal. Reading `RevealModel`'s handler shows the locked and revealed states are two separate server-rendered POST responses, not a single-page client toggle — a real CSS flip needs both faces in the DOM simultaneously, which doesn't match this control flow. Substituted a `.animate-pop-in` entrance on the revealed card, which delivers the same "moment of reveal" feeling without inventing new client-side state management. `SelfReveal.cshtml` (the self-outing chooser menu) never needed the flip in the first place — it's a plain list of buttons, corrected in Task 5.
- **Deviation from spec (documented in Task 7):** the spec described a "select then confirm" voting interaction. The existing `Vote.cshtml` submits each candidate's vote immediately via its own `<form>` (no separate confirm button in the handler). Kept the immediate-submit behavior intact and limited the change to press/hover feedback, to honor the "no `.cshtml.cs`/logic changes" constraint.
- **Deviation from spec (found in final review):** the spec described a small CSS-only emoji celebration burst on the Result win screen (a handful of emoji spans with staggered keyframes, no confetti library). The Task 10 implementation ships only the single 🏆/👑 trophy emoji with `.animate-pop-in` — the extra celebration animation was dropped as an unnecessary embellishment on top of the pop-in already delivering the "win moment," and to avoid the layout-overflow risk of absolutely-positioned decorative elements inside a `max-w-md` mobile-first card without a live browser to iterate against.
- **Deviation from spec (found in final review):** the spec described the Setup page's player-name fields as "numbered cards." The Task 4 implementation uses violet-bordered text inputs with an "اللاعب N" placeholder instead of a visible number badge — functionally equivalent (each field's position and placeholder already convey its order) and simpler to implement without changing the existing Alpine `x-for` template structure.
- **Placeholder scan:** no TBD/TODO; every task step has literal, complete file contents or a runnable command.
- **Type/name consistency:** class names introduced in Task 1 (`btn-game`, `btn-game-imposter`, `card-glow`, `card-glow-imposter`, `card-glow-crew`, `animate-pop-in`, `animate-stagger-fade`, `input-tension`, `font-display`, `bg-blobs`) are the only custom classes referenced by Tasks 2–10, and every one of them is defined in Task 1 — checked name-by-name against each task's markup.
