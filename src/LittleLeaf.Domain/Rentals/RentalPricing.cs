using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Domain.Rentals;

public sealed record RentalPriceBreakdown(
    int PeriodCount,
    decimal RentalAmountPerPeriod,
    decimal DepositPerCopy,
    decimal RentalTotal,
    decimal DepositTotal,
    decimal TotalPayable,
    DateOnly ExpectedReturnDate);

public static class RentalPricing
{
    public static RentalPriceBreakdown Calculate(
        decimal rentalAmountPerPeriod,
        decimal depositPerCopy,
        string rentalFrequency,
        int quantity,
        DateOnly rentalStartDate,
        DateOnly? expectedReturnDate = null,
        int? rentalPeriodCount = null)
    {
        if (rentalAmountPerPeriod <= 0)
            throw new ValidationException("Rental amount per period must be greater than zero.");

        if (depositPerCopy < 0)
            throw new ValidationException("Deposit amount cannot be negative.");

        if (quantity <= 0)
            throw new ValidationException("Requested quantity must be greater than zero.");

        if (!RentalFrequency.IsValid(rentalFrequency))
            throw new ValidationException($"Unsupported rental frequency: {rentalFrequency}");

        var periodCount = rentalPeriodCount ?? DerivePeriodCount(rentalFrequency, rentalStartDate, expectedReturnDate);
        if (periodCount <= 0)
            throw new ValidationException("Rental period count must be greater than zero.");

        var daysPerPeriod = RentalFrequency.DaysPerPeriod(rentalFrequency);
        var calculatedReturnDate = expectedReturnDate ?? rentalStartDate.AddDays(daysPerPeriod * periodCount);

        if (calculatedReturnDate <= rentalStartDate)
            throw new ValidationException("Expected return date must be after rental start date.");

        var rentalTotal = decimal.Round(rentalAmountPerPeriod * periodCount * quantity, 2, MidpointRounding.AwayFromZero);
        var depositTotal = decimal.Round(depositPerCopy * quantity, 2, MidpointRounding.AwayFromZero);
        var totalPayable = rentalTotal + depositTotal;

        return new RentalPriceBreakdown(
            periodCount,
            rentalAmountPerPeriod,
            depositPerCopy,
            rentalTotal,
            depositTotal,
            totalPayable,
            calculatedReturnDate);
    }

    public static int DerivePeriodCount(string rentalFrequency, DateOnly startDate, DateOnly? endDate)
    {
        if (endDate is null)
            throw new ValidationException("Either expected return date or rental period count is required.");

        if (endDate.Value <= startDate)
            throw new ValidationException("Expected return date must be after rental start date.");

        var totalDays = endDate.Value.DayNumber - startDate.DayNumber;
        var daysPerPeriod = RentalFrequency.DaysPerPeriod(rentalFrequency);
        var periods = (int)Math.Ceiling(totalDays / (double)daysPerPeriod);
        return Math.Max(periods, 1);
    }
}
