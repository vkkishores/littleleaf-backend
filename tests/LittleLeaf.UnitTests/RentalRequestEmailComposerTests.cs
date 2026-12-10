using FluentAssertions;
using LittleLeaf.Application.Rentals;

namespace LittleLeaf.UnitTests;

public class RentalRequestEmailComposerTests
{
    private static RentalRequestEmailData BuildData(
        decimal rentalAmount = 30m,
        string renterEmail = "borrower@example.com",
        string renterName = "Ravi <Script>") =>
        new(
            RentalId: Guid.Parse("11111111-2222-3333-4444-555555555555"),
            RequestedAt: new DateTimeOffset(2026, 12, 10, 12, 30, 0, TimeSpan.Zero),
            BookTitle: "Atlas & Shrugged",
            BookAuthor: "Ayn Rand",
            Condition: "LIKE_NEW",
            BookCost: 450m,
            RentalAmount: rentalAmount,
            RentalFrequency: "WEEKLY",
            DepositAmount: 100m,
            Quantity: 1,
            RentalStartDate: new DateOnly(2026, 12, 10),
            ExpectedReturnDate: new DateOnly(2026, 12, 17),
            Owner: new RentalEmailParty(
                "Priya Owner", "owner@example.com", "9999999999", "The Regent",
                new[] { "Flat 12B", "Old Mumbai Highway", "Hyderabad, Telangana 500019" }),
            Renter: new RentalEmailParty(
                renterName, renterEmail, null, null, Array.Empty<string>()));

    [Fact]
    public void Compose_SendsToOwner_AndCcsBorrower()
    {
        var message = RentalRequestEmailComposer.Compose(BuildData());

        message.To.Should().Be("owner@example.com");
        message.Cc.Should().ContainSingle().Which.Should().Be("borrower@example.com");
        message.Subject.Should().Be("LittleLeaf: New Rental Request for \"Atlas & Shrugged\"");
    }

    [Fact]
    public void Compose_DoesNotCcOwnerWhenSameAsBorrower()
    {
        var message = RentalRequestEmailComposer.Compose(BuildData(renterEmail: "owner@example.com"));

        message.Cc.Should().BeEmpty();
    }

    [Fact]
    public void Compose_HtmlEncodesUserSuppliedValues()
    {
        var message = RentalRequestEmailComposer.Compose(BuildData());

        message.HtmlBody.Should().NotBeNull();
        message.HtmlBody!.Should().Contain("Ravi &lt;Script&gt;");
        message.HtmlBody!.Should().Contain("Atlas &amp; Shrugged");
        message.HtmlBody!.Should().NotContain("<Script>");
    }

    [Fact]
    public void Compose_IncludesBookPricingPartiesAndReference()
    {
        var message = RentalRequestEmailComposer.Compose(BuildData());

        message.TextBody.Should().Contain("Author: Ayn Rand");
        message.TextBody.Should().Contain("Condition: Like New");
        message.TextBody.Should().Contain("Book cost: \u20B9450");
        message.TextBody.Should().Contain("Rental: \u20B930 per week");
        message.TextBody.Should().Contain("Deposit: \u20B9100");
        message.TextBody.Should().Contain("Community: The Regent");
        message.TextBody.Should().Contain("Flat 12B");
        message.TextBody.Should().Contain("Address: Not provided");
        message.TextBody.Should().Contain("Rental ID: 11111111-2222-3333-4444-555555555555");
        message.TextBody.Should().Contain("Request date: 10 Dec 2026, 12:30 UTC");
    }

    [Fact]
    public void Compose_ShowsFreeWhenRentalAmountIsZero()
    {
        var message = RentalRequestEmailComposer.Compose(BuildData(rentalAmount: 0m));

        message.TextBody.Should().Contain("Rental: Free");
        message.HtmlBody!.Should().Contain("Free");
    }

    [Fact]
    public void BuildParty_FallsBackToCommunityCityWhenAddressMissing()
    {
        var user = new LittleLeaf.Domain.Entities.User
        {
            FirstName = "Anita",
            LastName = "Rao",
            Email = "anita@example.com"
        };
        var community = new LittleLeaf.Domain.Entities.Community
        {
            Name = "The Regent",
            AddressLine1 = "Opp New Muncipal Office",
            City = "Hyderabad",
            State = "Telangana",
            PostalCode = "500019"
        };

        var party = RentalRequestEmailComposer.BuildParty(user, community, null);

        party.FullName.Should().Be("Anita Rao");
        party.CommunityName.Should().Be("The Regent");
        party.AddressLines.Should().Equal("Opp New Muncipal Office", "Hyderabad, Telangana 500019");
    }
}
