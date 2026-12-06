using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Books;

public interface IBookService
{
    Task<BookDto> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<BookDto>> GetAsync(string? search, string? genre, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<BookDto> GetByIdAsync(Guid bookId, CancellationToken cancellationToken = default);
    Task<BookDto> UpdateAsync(Guid bookId, UpdateBookRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid bookId, CancellationToken cancellationToken = default);
}

public sealed class BookService : IBookService
{
    private readonly IBookRepository _bookRepository;

    public BookService(IBookRepository bookRepository)
    {
        _bookRepository = bookRepository;
    }

    public async Task<BookDto> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request.Title, request.Author);
        var book = new Book
        {
            BookId = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Author = request.Author.Trim(),
            Isbn = request.Isbn?.Trim(),
            Genre = request.Genre?.Trim(),
            Description = request.Description?.Trim(),
            CoverImageUrl = request.CoverImageUrl,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        book = await _bookRepository.InsertAsync(book, cancellationToken);
        return ToDto(book);
    }

    public async Task<PagedResult<BookDto>> GetAsync(string? search, string? genre, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var (items, total) = await _bookRepository.SearchAsync(search, genre, page, pageSize, cancellationToken);
        return new PagedResult<BookDto>
        {
            Items = items.Select(ToDto).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<BookDto> GetByIdAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var book = await _bookRepository.GetByIdAsync(bookId, cancellationToken)
                   ?? throw new NotFoundException("Book not found.");
        return ToDto(book);
    }

    public async Task<BookDto> UpdateAsync(Guid bookId, UpdateBookRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request.Title, request.Author);
        var book = await _bookRepository.GetByIdAsync(bookId, cancellationToken)
                   ?? throw new NotFoundException("Book not found.");

        book.Title = request.Title.Trim();
        book.Author = request.Author.Trim();
        book.Isbn = request.Isbn?.Trim();
        book.Genre = request.Genre?.Trim();
        book.Description = request.Description?.Trim();
        book.CoverImageUrl = request.CoverImageUrl;
        book.UpdatedAt = DateTimeOffset.UtcNow;
        await _bookRepository.UpdateAsync(book, cancellationToken);
        return ToDto(book);
    }

    public async Task DeleteAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        _ = await _bookRepository.GetByIdAsync(bookId, cancellationToken)
            ?? throw new NotFoundException("Book not found.");
        await _bookRepository.DeleteAsync(bookId, cancellationToken);
    }

    private static void Validate(string title, string author)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ValidationException("Title is required.");
        if (string.IsNullOrWhiteSpace(author))
            throw new ValidationException("Author is required.");
    }

    private static BookDto ToDto(Book book) => new(
        book.BookId,
        book.Title,
        book.Author,
        book.Isbn,
        book.Genre,
        book.Description,
        book.CoverImageUrl,
        book.CreatedAt,
        book.UpdatedAt);
}
