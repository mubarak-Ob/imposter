namespace WordImposter.Web.Data.Entities;

public class Vote
{
    public int Id { get; set; }
    public Guid GameSessionId { get; set; }
    public GameSession? GameSession { get; set; }

    public int Round { get; set; }
    public int VoterPlayerId { get; set; }
    public int VotedForPlayerId { get; set; }
}
