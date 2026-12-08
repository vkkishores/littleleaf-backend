using LittleLeaf.Application.Abstractions.Persistence;

namespace LittleLeaf.Application.Genres;

public sealed record GenreDto(
    Guid GenreId,
    string Name,
    int DisplayOrder);

public interface IGenreService
{
    Task<IReadOnlyList<GenreDto>> GetActiveAsync(CancellationToken cancellationToken = default);
}

public sealed class GenreService : IGenreService
{
    private readonly IGenreRepository _genreRepository;

    public GenreService(IGenreRepository genreRepository)
    {
        _genreRepository = genreRepository;
    }

    public async Task<IReadOnlyList<GenreDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var genres = await _genreRepository.GetActiveAsync(cancellationToken);
        return genres
            .Select(g => new GenreDto(g.GenreId, g.Name, g.DisplayOrder))
            .ToList();
    }
}
