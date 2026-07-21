using Microsoft.EntityFrameworkCore;
using WordImposter.Web.Data.Entities;

namespace WordImposter.Web.Data;

public class WordImposterDbContext(DbContextOptions<WordImposterDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<WordPair> WordPairs => Set<WordPair>();
    public DbSet<GameSession> GameSessions => Set<GameSession>();
    public DbSet<GameSessionPlayer> GameSessionPlayers => Set<GameSessionPlayer>();
    public DbSet<Vote> Votes => Set<Vote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(e =>
        {
            e.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<WordPair>(e =>
        {
            e.HasOne(w => w.Category)
                .WithMany(c => c.WordPairs)
                .HasForeignKey(w => w.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GameSession>(e =>
        {
            e.Property(g => g.Phase).HasConversion<string>();
            e.Property(g => g.WinnerSide).HasConversion<string>();
            e.Property(g => g.WinReason).HasConversion<string>();
            e.Property(g => g.PendingGuessTrigger).HasConversion<string>();

            e.HasOne(g => g.WordPair)
                .WithMany()
                .HasForeignKey(g => g.WordPairId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(g => g.Players)
                .WithOne(p => p.GameSession)
                .HasForeignKey(p => p.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(g => g.Votes)
                .WithOne(v => v.GameSession)
                .HasForeignKey(v => v.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GameSessionPlayer>(e =>
        {
            e.Property(p => p.EliminationReason).HasConversion<string>();
        });

        modelBuilder.Entity<Vote>(e =>
        {
            e.HasIndex(v => new { v.GameSessionId, v.Round, v.VoterPlayerId }).IsUnique();
        });
    }
}
