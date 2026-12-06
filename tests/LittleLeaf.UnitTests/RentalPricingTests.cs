using FluentAssertions;
using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;
using LittleLeaf.Domain.Rentals;

namespace LittleLeaf.UnitTests;

public class RentalPricingTests
{
    [Fact]
    public void Calculate_DailyRental_MatchesExample()
    {
        // ₹20/day × 5 days × 2 copies = ₹200 rental; ₹100 deposit × 2 = ₹200; total ₹400
        var result = RentalPricing.Calculate(
            rentalAmountPerPeriod: 20m,
            depositPerCopy: 100m,
            rentalFrequency: RentalFrequency.Daily,
            quantity: 2,
            rentalStartDate: new DateOnly(2026, 1, 1),
            expectedReturnDate: new DateOnly(2026, 1, 6));

        result.PeriodCount.Should().Be(5);
        result.RentalTotal.Should().Be(200m);
        result.DepositTotal.Should().Be(200m);
        result.TotalPayable.Should().Be(400m);
    }

    [Fact]
    public void Calculate_WithPeriodCount_ComputesReturnDate()
    {
        var result = RentalPricing.Calculate(
            50m,
            25m,
            RentalFrequency.Weekly,
            1,
            new DateOnly(2026, 2, 1),
            rentalPeriodCount: 2);

        result.PeriodCount.Should().Be(2);
        result.ExpectedReturnDate.Should().Be(new DateOnly(2026, 2, 15));
        result.RentalTotal.Should().Be(100m);
        result.DepositTotal.Should().Be(25m);
        result.TotalPayable.Should().Be(125m);
    }

    [Fact]
    public void Calculate_InvalidQuantity_Throws()
    {
        var act = () => RentalPricing.Calculate(10m, 0m, RentalFrequency.Daily, 0, new DateOnly(2026, 1, 1), rentalPeriodCount: 1);
        act.Should().Throw<ValidationException>();
    }
}
