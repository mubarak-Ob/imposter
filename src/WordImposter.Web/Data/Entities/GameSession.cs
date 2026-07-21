namespace WordImposter.Web.Data.Entities;

public class GameSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedUtc { get; set; }

    public GamePhase Phase { get; set; } = GamePhase.Setup;
    public int PlayerCount { get; set; }
    public int ImposterCount { get; set; }
    public bool HintEnabled { get; set; }
    public int CurrentRound { get; set; } = 1;

    public int WordPairId { get; set; }
    public WordPair? WordPair { get; set; }

    public WinnerSide? WinnerSide { get; set; }
    public WinReason? WinReason { get; set; }

    public int? PendingGuessPlayerId { get; set; }
    public GuessTrigger? PendingGuessTrigger { get; set; }

    public List<GameSessionPlayer> Players { get; set; } = [];
    public List<Vote> Votes { get; set; } = [];
}
