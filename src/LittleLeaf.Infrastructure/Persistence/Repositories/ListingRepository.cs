using System.Text;
using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Enums;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class ListingRepository : RepositoryBase, IListingRepository
{
    public ListingRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT listing_id AS ListingId, book_id AS BookId, owner_id AS OwnerId, pickup_address_id AS PickupAddressId,
               condition AS Condition, book_cost AS BookCost, rental_amount AS RentalAmount,
               rental_frequency AS RentalFrequency, deposit_amount AS DepositAmount,
               total_quantity AS TotalQuantity, available_quantity AS AvailableQuantity,
               status AS Status, created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM book_listings
        """;

    public async Task<BookListing?> GetByIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<BookListing>(new CommandDefinition(
            SelectSql + " WHERE listing_id = @listingId", new { listingId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<BookListing>> GetByOwnerIdAsync(Guid ownerId, string? status, string? search, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var sql = new StringBuilder("""
            SELECT bl.listing_id AS ListingId, bl.book_id AS BookId, bl.owner_id AS OwnerId, bl.pickup_address_id AS PickupAddressId,
                   bl.condition AS Condition, bl.book_cost AS BookCost, bl.rental_amount AS RentalAmount,
                   bl.rental_frequency AS RentalFrequency, bl.deposit_amount AS DepositAmount,
                   bl.total_quantity AS TotalQuantity, bl.available_quantity AS AvailableQuantity,
                   bl.status AS Status, bl.created_at AS CreatedAt, bl.updated_at AS UpdatedAt
            FROM book_listings bl
            INNER JOIN books b ON b.book_id = bl.book_id
            WHERE bl.owner_id = @ownerId
            """);

        if (!string.IsNullOrWhiteSpace(status))
            sql.Append(" AND bl.status = @status");
        if (!string.IsNullOrWhiteSpace(search))
            sql.Append(" AND (b.title ILIKE @search OR b.author ILIKE @search OR b.isbn ILIKE @search)");

        sql.Append(" ORDER BY bl.created_at DESC");

        var items = await conn.QueryAsync<BookListing>(new CommandDefinition(sql.ToString(), new
        {
            ownerId,
            status,
            search = $"%{search}%"
        }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<(IReadOnlyList<DiscoveryListingRow> Items, int TotalCount)> DiscoverAsync(DiscoveryQuery query, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var where = new StringBuilder(" WHERE bl.status = 'ACTIVE'");
        if (query.AvailableOnly)
            where.Append(" AND bl.available_quantity > 0");

        if (!string.IsNullOrWhiteSpace(query.Search))
            where.Append(" AND (b.title ILIKE @Search OR b.author ILIKE @Search OR b.isbn ILIKE @Search OR b.genre ILIKE @Search)");
        if (!string.IsNullOrWhiteSpace(query.Genre))
            where.Append(" AND b.genre ILIKE @Genre");
        if (!string.IsNullOrWhiteSpace(query.Condition))
            where.Append(" AND bl.condition = @Condition");
        if (!string.IsNullOrWhiteSpace(query.RentalFrequency))
            where.Append(" AND bl.rental_frequency = @RentalFrequency");
        if (query.MinRentalAmount.HasValue)
            where.Append(" AND bl.rental_amount >= @MinRentalAmount");
        if (query.MaxRentalAmount.HasValue)
            where.Append(" AND bl.rental_amount <= @MaxRentalAmount");
        if (query.MinDepositAmount.HasValue)
            where.Append(" AND bl.deposit_amount >= @MinDepositAmount");
        if (query.MaxDepositAmount.HasValue)
            where.Append(" AND bl.deposit_amount <= @MaxDepositAmount");

        var distanceSelect = "NULL::float8 AS DistanceKm";
        var joinAddress = """
            LEFT JOIN LATERAL (
                SELECT ua.latitude, ua.longitude
                FROM user_addresses ua
                WHERE ua.user_id = bl.owner_id
                ORDER BY ua.is_default DESC, ua.created_at DESC
                LIMIT 1
            ) owner_addr ON TRUE
            """;

        if (query.Latitude.HasValue && query.Longitude.HasValue && query.RadiusKm.HasValue)
        {
            distanceSelect = """
                (6371 * acos(
                    cos(radians(@Latitude)) * cos(radians(owner_addr.latitude)) *
                    cos(radians(owner_addr.longitude) - radians(@Longitude)) +
                    sin(radians(@Latitude)) * sin(radians(owner_addr.latitude))
                )) AS DistanceKm
                """;
            where.Append("""
                 AND owner_addr.latitude IS NOT NULL
                 AND owner_addr.longitude IS NOT NULL
                 AND (6371 * acos(
                    cos(radians(@Latitude)) * cos(radians(owner_addr.latitude)) *
                    cos(radians(owner_addr.longitude) - radians(@Longitude)) +
                    sin(radians(@Latitude)) * sin(radians(owner_addr.latitude))
                )) <= @RadiusKm
                """);
        }

        var orderBy = query.SortBy?.ToLowerInvariant() switch
        {
            "price_asc" => "bl.rental_amount ASC",
            "price_desc" => "bl.rental_amount DESC",
            "title" => "b.title ASC",
            "distance" when query.Latitude.HasValue => "DistanceKm ASC NULLS LAST",
            _ => "bl.created_at DESC"
        };

        var fromSql = $"""
            FROM book_listings bl
            INNER JOIN books b ON b.book_id = bl.book_id
            INNER JOIN users u ON u.user_id = bl.owner_id
            {joinAddress}
            {where}
            """;

        var countSql = "SELECT COUNT(*) " + fromSql;
        var parameters = new
        {
            Search = $"%{query.Search}%",
            Genre = $"%{query.Genre}%",
            query.Condition,
            query.RentalFrequency,
            query.MinRentalAmount,
            query.MaxRentalAmount,
            query.MinDepositAmount,
            query.MaxDepositAmount,
            query.Latitude,
            query.Longitude,
            query.RadiusKm,
            Limit = query.PageSize,
            Offset = (query.Page - 1) * query.PageSize
        };

        var total = await conn.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, tx, cancellationToken: cancellationToken));

        var dataSql = $"""
            SELECT bl.listing_id AS ListingId, bl.book_id AS BookId, b.title AS Title, b.author AS Author,
                   b.isbn AS Isbn, b.genre AS Genre, b.description AS Description, b.cover_image_url AS CoverImageUrl,
                   bl.owner_id AS OwnerId, u.first_name AS OwnerFirstName, u.last_name AS OwnerLastName,
                   u.profile_image_url AS OwnerProfileImageUrl, bl.condition AS Condition, bl.book_cost AS BookCost,
                   bl.rental_amount AS RentalAmount, bl.rental_frequency AS RentalFrequency, bl.deposit_amount AS DepositAmount,
                   bl.total_quantity AS TotalQuantity, bl.available_quantity AS AvailableQuantity, bl.status AS Status,
                   bl.created_at AS CreatedAt, {distanceSelect}
            {fromSql}
            ORDER BY {orderBy}
            LIMIT @Limit OFFSET @Offset
            """;

        var items = await conn.QueryAsync<DiscoveryListingRow>(new CommandDefinition(dataSql, parameters, tx, cancellationToken: cancellationToken));
        return (items.ToList(), total);
    }

    public async Task<DiscoveryListingRow?> GetDiscoveryByIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT bl.listing_id AS ListingId, bl.book_id AS BookId, b.title AS Title, b.author AS Author,
                   b.isbn AS Isbn, b.genre AS Genre, b.description AS Description, b.cover_image_url AS CoverImageUrl,
                   bl.owner_id AS OwnerId, u.first_name AS OwnerFirstName, u.last_name AS OwnerLastName,
                   u.profile_image_url AS OwnerProfileImageUrl, bl.condition AS Condition, bl.book_cost AS BookCost,
                   bl.rental_amount AS RentalAmount, bl.rental_frequency AS RentalFrequency, bl.deposit_amount AS DepositAmount,
                   bl.total_quantity AS TotalQuantity, bl.available_quantity AS AvailableQuantity, bl.status AS Status,
                   bl.created_at AS CreatedAt, NULL::float8 AS DistanceKm
            FROM book_listings bl
            INNER JOIN books b ON b.book_id = bl.book_id
            INNER JOIN users u ON u.user_id = bl.owner_id
            WHERE bl.listing_id = @listingId
            """;
        return await conn.QuerySingleOrDefaultAsync<DiscoveryListingRow>(
            new CommandDefinition(sql, new { listingId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<BookListing> InsertAsync(BookListing listing, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO book_listings (
                listing_id, book_id, owner_id, pickup_address_id, condition, book_cost, rental_amount,
                rental_frequency, deposit_amount, total_quantity, available_quantity, status, created_at, updated_at)
            VALUES (
                @ListingId, @BookId, @OwnerId, @PickupAddressId, @Condition, @BookCost, @RentalAmount,
                @RentalFrequency, @DepositAmount, @TotalQuantity, @AvailableQuantity, @Status, @CreatedAt, @UpdatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, listing, tx, cancellationToken: cancellationToken));
        return listing;
    }

    public async Task UpdateAsync(BookListing listing, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE book_listings SET
                pickup_address_id = @PickupAddressId,
                condition = @Condition,
                book_cost = @BookCost,
                rental_amount = @RentalAmount,
                rental_frequency = @RentalFrequency,
                deposit_amount = @DepositAmount,
                total_quantity = @TotalQuantity,
                available_quantity = @AvailableQuantity,
                status = @Status,
                updated_at = @UpdatedAt
            WHERE listing_id = @ListingId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, listing, tx, cancellationToken: cancellationToken));
    }

    public async Task DeleteAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(new CommandDefinition(
            "DELETE FROM book_listings WHERE listing_id = @listingId", new { listingId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<bool> TryReserveQuantityAsync(Guid listingId, int quantity, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE book_listings
            SET available_quantity = available_quantity - @quantity,
                updated_at = NOW()
            WHERE listing_id = @listingId
              AND available_quantity >= @quantity
            """;
        var affected = await conn.ExecuteAsync(new CommandDefinition(sql, new { listingId, quantity }, tx, cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task ReleaseQuantityAsync(Guid listingId, int quantity, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE book_listings
            SET available_quantity = LEAST(total_quantity, available_quantity + @quantity),
                updated_at = NOW()
            WHERE listing_id = @listingId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, new { listingId, quantity }, tx, cancellationToken: cancellationToken));
    }

    public async Task<bool> HasBlockingRentalsAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT EXISTS(
                SELECT 1 FROM rentals
                WHERE listing_id = @listingId
                  AND status = ANY(@statuses)
            )
            """;
        return await conn.ExecuteScalarAsync<bool>(new CommandDefinition(sql, new
        {
            listingId,
            statuses = RentalStatus.BlockingListingDelete.ToArray()
        }, tx, cancellationToken: cancellationToken));
    }

    public async Task<OwnerListingStats> GetOwnerStatsAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT
                COUNT(*)::int AS TotalListings,
                COUNT(*) FILTER (WHERE status = 'ACTIVE')::int AS ActiveListings,
                COUNT(*) FILTER (WHERE status = 'INACTIVE')::int AS InactiveListings,
                COUNT(*) FILTER (WHERE status = 'DRAFT')::int AS DraftListings
            FROM book_listings
            WHERE owner_id = @ownerId
            """;
        return await conn.QuerySingleAsync<OwnerListingStats>(
            new CommandDefinition(sql, new { ownerId }, tx, cancellationToken: cancellationToken));
    }
}
