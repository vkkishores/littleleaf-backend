namespace LittleLeaf.Domain.Entities;

public class ListingImage
{
    public Guid ImageId { get; set; }
    public Guid ListingId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? StorageKey { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsCover { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
