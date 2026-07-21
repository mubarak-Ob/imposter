namespace WordImposter.Web.Data.Entities;

public class WordPair
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public required string SecretWord { get; set; }
    public string? HintWord { get; set; }
    public DateTime? LastUsedUtc { get; set; }
}
