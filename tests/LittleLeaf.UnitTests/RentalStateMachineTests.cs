using FluentAssertions;
using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;
using LittleLeaf.Domain.Rentals;

namespace LittleLeaf.UnitTests;

public class RentalStateMachineTests
{
    [Theory]
    [InlineData(RentalStatus.Requested, RentalStatus.Approved)]
    [InlineData(RentalStatus.Requested, RentalStatus.Rejected)]
    [InlineData(RentalStatus.Requested, RentalStatus.Cancelled)]
    [InlineData(RentalStatus.Approved, RentalStatus.Active)]
    [InlineData(RentalStatus.Approved, RentalStatus.Cancelled)]
    [InlineData(RentalStatus.Active, RentalStatus.Returned)]
    [InlineData(RentalStatus.Active, RentalStatus.Overdue)]
    [InlineData(RentalStatus.Overdue, RentalStatus.Returned)]
    public void AllowedTransitions_Succeed(string from, string to)
    {
        var act = () => RentalStateMachine.EnsureCanTransition(from, to);
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(RentalStatus.Requested, RentalStatus.Active)]
    [InlineData(RentalStatus.Returned, RentalStatus.Active)]
    [InlineData(RentalStatus.Rejected, RentalStatus.Approved)]
    [InlineData(RentalStatus.Cancelled, RentalStatus.Requested)]
    public void InvalidTransitions_Throw(string from, string to)
    {
        var act = () => RentalStateMachine.EnsureCanTransition(from, to);
        act.Should().Throw<ConflictException>();
    }
}
