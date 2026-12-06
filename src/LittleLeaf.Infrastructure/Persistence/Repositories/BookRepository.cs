using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class BookRepository : RepositoryBase, IBookRepository
{
    public BookRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT book_id AS BookId, title AS Title, author AS Author, isbn AS Isbn, genre AS Genre,
               description AS Description, cover_image_url AS CoverImageUrl, created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM books
        """;

    public async Task<Book?> GetByIdAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Book>(
            new CommandDefinition(SelectSql + " WHERE book_id = @bookId", new { bookId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<(IReadOnlyList<Book> Items, int TotalCount)> SearchAsync(
        string? search, string? genre, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var where = " WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(search))
            where += " AND (title ILIKE @search OR author ILIKE @search OR isbn ILIKE @search)";
        if (!string.IsNullOrWhiteSpace(genre))
            where += " AND genre ILIKE @genre";

        var countSql = "SELECT COUNT(*) FROM books" + where;
        var total = await conn.ExecuteScalarAsync<int>(new CommandDefinition(countSql, new
        {
            search = $"%{search}%",
            genre = $"%{genre}%"
        }, tx, cancellationToken: cancellationToken));

        var sql = SelectSql + where + " ORDER BY created_at DESC LIMIT @limit OFFSET @offset";
        var items = await conn.QueryAsync<Book>(new CommandDefinition(sql, new
        {
            search = $"%{search}%",
            genre = $"%{genre}%",
            limit = pageSize,
            offset = (page - 1) * pageSize
        }, tx, cancellationToken: cancellationToken));

        return (items.ToList(), total);
    }

    public async Task<Book> InsertAsync(Book book, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO books (book_id, title, author, isbn, genre, description, cover_image_url, created_at, updated_at)
            VALUES (@BookId, @Title, @Author, @Isbn, @Genre, @Description, @CoverImageUrl, @CreatedAt, @UpdatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, book, tx, cancellationToken: cancellationToken));
        return book;
    }

    public async Task UpdateAsync(Book book, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE books SET title = @Title, author = @Author, isbn = @Isbn, genre = @Genre,
                             description = @Description, cover_image_url = @CoverImageUrl, updated_at = @UpdatedAt
            WHERE book_id = @BookId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, book, tx, cancellationToken: cancellationToken));
    }

    public async Task DeleteAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(new CommandDefinition("DELETE FROM books WHERE book_id = @bookId", new { bookId }, tx, cancellationToken: cancellationToken));
    }
}
