using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface IGenreRepository
{
    Task<IReadOnlyList<Genre>> GetActiveAsync(CancellationToken cancellationToken = default);
}
