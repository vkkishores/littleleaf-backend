using System.Globalization;
using System.Net;
using System.Text;
using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Rentals;

public sealed record RentalEmailParty(
    string FullName,
    string Email,
    string? MobileNumber,
    string? CommunityName,
    IReadOnlyList<string> AddressLines);

public sealed record RentalRequestEmailData(
    Guid RentalId,
    DateTimeOffset RequestedAt,
    string BookTitle,
    string BookAuthor,
    string Condition,
    decimal BookCost,
    decimal RentalAmount,
    string RentalFrequency,
    decimal DepositAmount,
    int Quantity,
    DateOnly RentalStartDate,
    DateOnly ExpectedReturnDate,
    RentalEmailParty Owner,
    RentalEmailParty Renter);

/// <summary>
/// Builds the "New Rental Request" email (plain text + HTML). All user-supplied values are HTML-encoded.
/// </summary>
public static class RentalRequestEmailComposer
{
    private const string Rupee = "\u20B9";
    private const string NotProvided = "Not provided";

    public static RentalEmailParty BuildParty(User user, Community? community, UserAddress? address)
    {
        var fullName = string.IsNullOrWhiteSpace(user.LastName)
            ? user.FirstName
            : $"{user.FirstName} {user.LastName}";

        var city = FirstNonBlank(address?.City, community?.City);
        var state = FirstNonBlank(address?.State, community?.State);
        var postal = FirstNonBlank(address?.PostalCode, community?.PostalCode);

        var lines = new List<string>();
        if (address is not null)
        {
            AddIfPresent(lines, address.AddressLine1);
            AddIfPresent(lines, address.AddressLine2);
        }
        else if (community is not null)
        {
            // No personal address on file: fall back to the community's address.
            AddIfPresent(lines, community.AddressLine1);
        }

        var cityLine = JoinNonBlank(", ", city, state);
        cityLine = JoinNonBlank(" ", cityLine, postal);
        AddIfPresent(lines, cityLine);

        return new RentalEmailParty(
            fullName,
            user.Email,
            string.IsNullOrWhiteSpace(user.MobileNumber) ? null : user.MobileNumber.Trim(),
            string.IsNullOrWhiteSpace(community?.Name) ? null : community!.Name,
            lines);
    }

    public static EmailMessage Compose(RentalRequestEmailData data)
    {
        var subject = $"LittleLeaf: New Rental Request for \"{data.BookTitle}\"";
        var cc = string.Equals(data.Renter.Email, data.Owner.Email, StringComparison.OrdinalIgnoreCase)
            ? Array.Empty<string>()
            : new[] { data.Renter.Email };

        return new EmailMessage(
            data.Owner.Email,
            cc,
            subject,
            BuildText(data),
            BuildHtml(data));
    }

    private static string BuildText(RentalRequestEmailData d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Hello,");
        sb.AppendLine();
        sb.AppendLine($"{d.Renter.FullName} has requested to rent \"{d.BookTitle}\" on LittleLeaf.");
        sb.AppendLine();

        sb.AppendLine("BOOK DETAILS");
        sb.AppendLine($"Title: {d.BookTitle}");
        sb.AppendLine($"Author: {d.BookAuthor}");
        sb.AppendLine($"Condition: {FormatCondition(d.Condition)}");
        sb.AppendLine();

        sb.AppendLine("PRICING DETAILS");
        sb.AppendLine($"Book cost: {Money(d.BookCost)}");
        sb.AppendLine($"Rental: {RentalText(d.RentalAmount, d.RentalFrequency)}");
        sb.AppendLine($"Deposit: {Money(d.DepositAmount)}");
        sb.AppendLine($"Quantity: {d.Quantity}");
        sb.AppendLine($"Rental period: {FormatDate(d.RentalStartDate)} to {FormatDate(d.ExpectedReturnDate)}");
        sb.AppendLine();

        AppendPartyText(sb, "BOOK OWNER", d.Owner);
        AppendPartyText(sb, "REQUESTER (BORROWER)", d.Renter);

        sb.AppendLine("RENTAL REFERENCE");
        sb.AppendLine($"Rental ID: {d.RentalId}");
        sb.AppendLine($"Request date: {FormatDateTime(d.RequestedAt)}");
        sb.AppendLine();
        sb.AppendLine("Thank you,");
        sb.AppendLine("LittleLeaf Team");
        return sb.ToString();
    }

    private static void AppendPartyText(StringBuilder sb, string heading, RentalEmailParty party)
    {
        sb.AppendLine(heading);
        sb.AppendLine($"Full name: {party.FullName}");
        sb.AppendLine($"Email: {party.Email}");
        sb.AppendLine($"Mobile: {party.MobileNumber ?? NotProvided}");
        sb.AppendLine($"Community: {party.CommunityName ?? NotProvided}");
        sb.AppendLine($"Address: {(party.AddressLines.Count == 0 ? NotProvided : string.Join(", ", party.AddressLines))}");
        sb.AppendLine();
    }

    private static string BuildHtml(RentalRequestEmailData d)
    {
        var sb = new StringBuilder();
        sb.Append("<div style=\"font-family:Arial,Helvetica,sans-serif;color:#222;max-width:640px\">");
        sb.Append("<p>Hello,</p>");
        sb.Append($"<p><strong>{Enc(d.Renter.FullName)}</strong> has requested to rent <strong>&quot;{Enc(d.BookTitle)}&quot;</strong> on LittleLeaf.</p>");

        sb.Append(Heading("Book details"));
        sb.Append(TableStart());
        sb.Append(Row("Title", Enc(d.BookTitle)));
        sb.Append(Row("Author", Enc(d.BookAuthor)));
        sb.Append(Row("Condition", Enc(FormatCondition(d.Condition))));
        sb.Append(TableEnd());

        sb.Append(Heading("Pricing details"));
        sb.Append(TableStart());
        sb.Append(Row("Book cost", Enc(Money(d.BookCost))));
        sb.Append(Row("Rental", Enc(RentalText(d.RentalAmount, d.RentalFrequency))));
        sb.Append(Row("Deposit", Enc(Money(d.DepositAmount))));
        sb.Append(Row("Quantity", Enc(d.Quantity.ToString(CultureInfo.InvariantCulture))));
        sb.Append(Row("Rental period", Enc($"{FormatDate(d.RentalStartDate)} to {FormatDate(d.ExpectedReturnDate)}")));
        sb.Append(TableEnd());

        sb.Append(PartyHtml("Book owner", d.Owner));
        sb.Append(PartyHtml("Requester (borrower)", d.Renter));

        sb.Append(Heading("Rental reference"));
        sb.Append(TableStart());
        sb.Append(Row("Rental ID", Enc(d.RentalId.ToString())));
        sb.Append(Row("Request date", Enc(FormatDateTime(d.RequestedAt))));
        sb.Append(TableEnd());

        sb.Append("<p style=\"margin-top:24px\">Thank you,<br/>LittleLeaf Team</p>");
        sb.Append("</div>");
        return sb.ToString();
    }

    private static string PartyHtml(string heading, RentalEmailParty party)
    {
        var address = party.AddressLines.Count == 0
            ? NotProvided
            : string.Join("<br/>", party.AddressLines.Select(Enc));

        var sb = new StringBuilder();
        sb.Append(Heading(heading));
        sb.Append(TableStart());
        sb.Append(Row("Full name", Enc(party.FullName)));
        sb.Append(Row("Email", Enc(party.Email)));
        sb.Append(Row("Mobile", Enc(party.MobileNumber ?? NotProvided)));
        sb.Append(Row("Community", Enc(party.CommunityName ?? NotProvided)));
        sb.Append(Row("Address", party.AddressLines.Count == 0 ? NotProvided : address));
        sb.Append(TableEnd());
        return sb.ToString();
    }

    private static string Heading(string text) =>
        $"<h3 style=\"color:#2e7d32;margin:20px 0 8px\">{Enc(text)}</h3>";

    private static string TableStart() =>
        "<table style=\"border-collapse:collapse;width:100%\" cellpadding=\"0\" cellspacing=\"0\">";

    private static string TableEnd() => "</table>";

    // Values passed in must already be HTML-encoded (or be trusted markup such as <br/>).
    private static string Row(string label, string valueHtml) =>
        "<tr>" +
        $"<td style=\"padding:4px 16px 4px 0;color:#555;vertical-align:top;white-space:nowrap\">{Enc(label)}</td>" +
        $"<td style=\"padding:4px 0;vertical-align:top\">{valueHtml}</td>" +
        "</tr>";

    private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string Money(decimal amount) =>
        Rupee + amount.ToString("#,0.##", CultureInfo.InvariantCulture);

    private static string RentalText(decimal amount, string frequency) =>
        amount <= 0 ? "Free" : $"{Money(amount)} per {FrequencyLabel(frequency)}";

    private static string FrequencyLabel(string frequency) => frequency.ToUpperInvariant() switch
    {
        "DAILY" => "day",
        "WEEKLY" => "week",
        "BI_WEEKLY" => "2 weeks",
        "MONTHLY" => "month",
        _ => frequency.ToLowerInvariant()
    };

    private static string FormatCondition(string condition) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(condition.Replace('_', ' ').ToLowerInvariant());

    private static string FormatDate(DateOnly date) => date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    private static string FormatDateTime(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture) + " UTC";

    private static string? FirstNonBlank(string? first, string? second) =>
        !string.IsNullOrWhiteSpace(first) ? first.Trim() : (string.IsNullOrWhiteSpace(second) ? null : second.Trim());

    private static void AddIfPresent(List<string> lines, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            lines.Add(value.Trim());
    }

    private static string JoinNonBlank(string separator, params string?[] parts) =>
        string.Join(separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));
}
