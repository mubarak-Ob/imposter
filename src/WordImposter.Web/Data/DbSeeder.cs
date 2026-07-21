using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WordImposter.Web.Data.Entities;

namespace WordImposter.Web.Data;

public static class DbSeeder
{
    private sealed record SeedWord(string Secret, string? Hint);
    private sealed record SeedCategory(string Category, List<SeedWord> Words);

    /// <summary>
    /// Idempotent: only inserts categories/word pairs that aren't already present by name,
    /// so re-running on every startup is safe and word-list edits don't need a migration.
    /// </summary>
    public static async Task SeedAsync(WordImposterDbContext db, CancellationToken ct = default)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "SeedData", "seed-words.json");
        if (!File.Exists(path))
        {
            return;
        }

        var json = await File.ReadAllTextAsync(path, ct);
        var seedCategories = JsonSerializer.Deserialize<List<SeedCategory>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        }) ?? [];

        var existingCategories = await db.Categories
            .Include(c => c.WordPairs)
            .ToDictionaryAsync(c => c.Name, ct);

        foreach (var seedCategory in seedCategories)
        {
            if (!existingCategories.TryGetValue(seedCategory.Category, out var category))
            {
                category = new Category { Name = seedCategory.Category };
                db.Categories.Add(category);
                existingCategories[seedCategory.Category] = category;
            }

            var existingWords = category.WordPairs.Select(w => w.SecretWord).ToHashSet();

            foreach (var word in seedCategory.Words)
            {
                if (existingWords.Contains(word.Secret))
                {
                    continue;
                }

                category.WordPairs.Add(new WordPair
                {
                    SecretWord = word.Secret,
                    HintWord = word.Hint,
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
