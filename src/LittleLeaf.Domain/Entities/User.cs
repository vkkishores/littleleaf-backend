namespace LittleLeaf.Domain.Entities;

public class User
{
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? GoogleSubject { get; set; }
    public string? ProfileImageUrl { get; set; }
    public Guid? CommunityId { get; set; }
    public bool WhatsappNotificationsEnabled { get; set; }
    public string Role { get; set; } = "USER";
    public string AccountStatus { get; set; } = "ACTIVE";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
