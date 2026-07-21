namespace WordImposter.Web.Data.Entities;

public class GameSessionPlayer
{
    public int Id { get; set; }
    public Guid GameSessionId { get; set; }
    public GameSession? GameSession { get; set; }

    public required string Name { get; set; }
    public int TurnOrder { get; set; }
    public bool IsImposter { get; set; }

    public bool HasRevealedRole { get; set; }

    public bool IsEliminated { get; set; }
    public int? EliminatedInRound { get; set; }
    public EliminationReason? EliminationReason { get; set; }
}
