using LittleLeaf.Domain.Enums;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Domain.Rentals;

public static class RentalStateMachine
{
    private static readonly Dictionary<string, HashSet<string>> AllowedTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        [RentalStatus.Requested] = new(StringComparer.OrdinalIgnoreCase)
        {
            RentalStatus.Approved, RentalStatus.Rejected, RentalStatus.Cancelled
        },
        [RentalStatus.Approved] = new(StringComparer.OrdinalIgnoreCase)
        {
            RentalStatus.Active, RentalStatus.Cancelled
        },
        [RentalStatus.Active] = new(StringComparer.OrdinalIgnoreCase)
        {
            RentalStatus.Returned, RentalStatus.Overdue
        },
        [RentalStatus.Overdue] = new(StringComparer.OrdinalIgnoreCase)
        {
            RentalStatus.Returned
        }
    };

    public static void EnsureCanTransition(string currentStatus, string newStatus)
    {
        if (!AllowedTransitions.TryGetValue(currentStatus, out var allowed) ||
            !allowed.Contains(newStatus))
        {
            throw new ConflictException(
                $"Invalid rental status transition from '{currentStatus}' to '{newStatus}'.");
        }
    }

    public static bool CanTransition(string currentStatus, string newStatus) =>
        AllowedTransitions.TryGetValue(currentStatus, out var allowed) && allowed.Contains(newStatus);
}
