using FluentAssertions;
using LittleLeaf.Domain.Rentals;
using LittleLeaf.Domain.Enums;

namespace LittleLeaf.IntegrationTests;

public class SmokeTests
{
    [Fact]
    public void Solution_Compiles_AndDomainWorks()
    {
        var price = RentalPricing.Calculate(10m, 5m, RentalFrequency.Daily, 1, new DateOnly(2026, 1, 1), rentalPeriodCount: 3);
        price.TotalPayable.Should().Be(35m);
    }
}
