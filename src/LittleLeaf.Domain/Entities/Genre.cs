namespace LittleLeaf.Domain.Entities;

public class Genre
{
    public Guid GenreId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
