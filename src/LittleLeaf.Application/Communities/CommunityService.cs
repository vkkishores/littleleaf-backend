using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Communities;

public sealed record CommunityDto(
    Guid CommunityId,
    string Name,
    string? Description,
    string AddressLine1,
    string City,
    string? State,
    string? PostalCode,
    string Country,
    decimal? Latitude,
    decimal? Longitude);

public sealed record CreateCommunityRequest(
    string Name,
    string? Description,
    string AddressLine1,
    string City,
    string? State,
    string? PostalCode,
    string? Country,
    decimal? Latitude,
    decimal? Longitude);

public interface ICommunityService
{
    Task<IReadOnlyList<CommunityDto>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<CommunityDto> GetByIdAsync(Guid communityId, CancellationToken cancellationToken = default);
    Task<CommunityDto> CreateAsync(CreateCommunityRequest request, CancellationToken cancellationToken = default);
}

public sealed class CommunityService : ICommunityService
{
    private readonly ICommunityRepository _communityRepository;

    public CommunityService(ICommunityRepository communityRepository)
    {
        _communityRepository = communityRepository;
    }

    public async Task<IReadOnlyList<CommunityDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var items = await _communityRepository.GetActiveAsync(cancellationToken);
        return items.Select(ToDto).ToList();
    }

    public async Task<CommunityDto> GetByIdAsync(Guid communityId, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.GetByIdAsync(communityId, cancellationToken)
                        ?? throw new NotFoundException("Community not found.");

        if (!community.IsActive)
            throw new NotFoundException("Community not found.");

        return ToDto(community);
    }

    public async Task<CommunityDto> CreateAsync(CreateCommunityRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ValidationException("Community name is required.");
        if (string.IsNullOrWhiteSpace(request.AddressLine1))
            throw new ValidationException("Address line 1 is required.");
        if (string.IsNullOrWhiteSpace(request.City))
            throw new ValidationException("City is required.");
        if (request.Latitude is < -90 or > 90)
            throw new ValidationException("Latitude must be between -90 and 90.");
        if (request.Longitude is < -180 or > 180)
            throw new ValidationException("Longitude must be between -180 and 180.");

        var name = request.Name.Trim();
        var existing = await _communityRepository.GetByNameAsync(name, cancellationToken);
        if (existing is not null)
            throw new ConflictException("A community with this name already exists.");

        var community = new Community
        {
            CommunityId = Guid.NewGuid(),
            Name = name,
            Description = request.Description?.Trim(),
            AddressLine1 = request.AddressLine1.Trim(),
            City = request.City.Trim(),
            State = request.State?.Trim(),
            PostalCode = request.PostalCode?.Trim(),
            Country = string.IsNullOrWhiteSpace(request.Country) ? "India" : request.Country.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        community = await _communityRepository.InsertAsync(community, cancellationToken);
        return ToDto(community);
    }

    private static CommunityDto ToDto(Community community) => new(
        community.CommunityId,
        community.Name,
        community.Description,
        community.AddressLine1,
        community.City,
        community.State,
        community.PostalCode,
        community.Country,
        community.Latitude,
        community.Longitude);
}
