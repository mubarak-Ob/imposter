namespace WordImposter.Web.Data.Entities;

public class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }

    public List<WordPair> WordPairs { get; set; } = [];
}
