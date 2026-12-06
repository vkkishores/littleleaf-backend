namespace LittleLeaf.Application.Books;

public sealed record BookDto(
    Guid BookId,
    string Title,
    string Author,
    string? Isbn,
    string? Genre,
    string? Description,
    string? CoverImageUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateBookRequest(
    string Title,
    string Author,
    string? Isbn,
    string? Genre,
    string? Description,
    string? CoverImageUrl);

public sealed record UpdateBookRequest(
    string Title,
    string Author,
    string? Isbn,
    string? Genre,
    string? Description,
    string? CoverImageUrl);
