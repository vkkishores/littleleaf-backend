namespace LittleLeaf.Application.Email;

/// <summary>Keys of the templates seeded in email_templates (001_schema.sql).</summary>
public static class EmailTemplateKeys
{
    public const string WelcomeUser = "WELCOME_USER";
    public const string RentalRequested = "RENTAL_REQUESTED";
    public const string RentalApproved = "RENTAL_APPROVED";
    public const string RentalRejected = "RENTAL_REJECTED";
}
