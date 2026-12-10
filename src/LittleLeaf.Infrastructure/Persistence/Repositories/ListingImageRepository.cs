using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class ListingImageRepository : RepositoryBase, IListingImageRepository
{
    public ListingImageRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT image_id AS ImageId, listing_id AS ListingId, image_url AS ImageUrl, storage_key AS StorageKey,
               display_order AS DisplayOrder, is_cover AS IsCover, created_at AS CreatedAt
        FROM listing_images
        """;

    public async Task<IReadOnlyList<ListingImage>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var items = await conn.QueryAsync<ListingImage>(new CommandDefinition(
            SelectSql + " WHERE listing_id = @listingId ORDER BY is_cover DESC, display_order, created_at",
            new { listingId }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<ListingImage?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<ListingImage>(new CommandDefinition(
            SelectSql + " WHERE image_id = @imageId", new { imageId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<ListingImage> InsertAsync(ListingImage image, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO listing_images (image_id, listing_id, image_url, storage_key, display_order, is_cover, created_at)
            VALUES (@ImageId, @ListingId, @ImageUrl, @StorageKey, @DisplayOrder, @IsCover, @CreatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, image, tx, cancellationToken: cancellationToken));
        return image;
    }

    public async Task DeleteAsync(Guid imageId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM listing_images WHERE image_id = @imageId", new { imageId }, tx, cancellationToken: cancellationToken));
    }

    public async Task SetCoverAsync(Guid listingId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);

        await conn.ExecuteAsync(new CommandDefinition(
            """
            UPDATE listing_images
            SET is_cover = FALSE
            WHERE listing_id = @listingId
            """,
            new { listingId }, tx, cancellationToken: cancellationToken));

        var affected = await conn.ExecuteAsync(new CommandDefinition(
            """
            UPDATE listing_images
            SET is_cover = TRUE
            WHERE image_id = @imageId
              AND listing_id = @listingId
            """,
            new { listingId, imageId }, tx, cancellationToken: cancellationToken));

        if (affected == 0)
            throw new NotFoundException("Image not found for listing.");
    }
}
