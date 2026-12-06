using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface IUserAddressRepository
{
    Task<UserAddress?> GetByIdAsync(Guid addressId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserAddress>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserAddress?> GetDefaultByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserAddress> InsertAsync(UserAddress address, CancellationToken cancellationToken = default);
    Task UpdateAsync(UserAddress address, CancellationToken cancellationToken = default);
    Task ClearDefaultAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid addressId, CancellationToken cancellationToken = default);
}
