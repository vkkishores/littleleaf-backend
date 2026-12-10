using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Exceptions;
using Microsoft.Extensions.Options;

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

public sealed record CommunityNameCheckDto(
    bool Exists,
    CommunityDto? Community);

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

public sealed record CommunityRequestDto(
    Guid RequestId,
    Guid RequestedByUserId,
    string Name,
    string? Description,
    string AddressLine1,
    string City,
    string? State,
    string? PostalCode,
    string Country,
    decimal? Latitude,
    decimal? Longitude,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt,
    Guid? ReviewedByUserId);

public interface ICommunityService
{
    Task<IReadOnlyList<CommunityDto>> GetActiveAsync(string? search = null, CancellationToken cancellationToken = default);
    Task<CommunityDto> GetByIdAsync(Guid communityId, CancellationToken cancellationToken = default);
    Task<CommunityNameCheckDto> CheckNameAsync(string name, CancellationToken cancellationToken = default);
    Task<CommunityDto> CreateAsync(CreateCommunityRequest request, CancellationToken cancellationToken = default);
    Task<CommunityRequestDto> RequestCommunityAsync(CreateCommunityRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CommunityRequestDto>> GetRequestsAsync(string? status = null, CancellationToken cancellationToken = default);
    Task<CommunityDto> ApproveRequestAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<CommunityRequestDto> RejectRequestAsync(Guid requestId, CancellationToken cancellationToken = default);
}

public sealed class CommunityService : ICommunityService
{
    private const string DefaultAdminEmail = "vkkishore.s@gmail.com";

    private readonly ICommunityRepository _communityRepository;
    private readonly ICommunityRequestRepository _requestRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IEmailSender _emailSender;
    private readonly string _adminNotificationEmail;

    public CommunityService(
        ICommunityRepository communityRepository,
        ICommunityRequestRepository requestRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUser,
        IEmailSender emailSender,
        IOptions<EmailOptions> emailOptions)
    {
        _communityRepository = communityRepository;
        _requestRepository = requestRepository;
        _userRepository = userRepository;
        _currentUser = currentUser;
        _emailSender = emailSender;
        _adminNotificationEmail = string.IsNullOrWhiteSpace(emailOptions.Value.AdminNotificationTo)
            ? DefaultAdminEmail
            : emailOptions.Value.AdminNotificationTo.Trim();
    }

    public async Task<IReadOnlyList<CommunityDto>> GetActiveAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var items = await _communityRepository.GetActiveAsync(search, cancellationToken);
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

    public async Task<CommunityNameCheckDto> CheckNameAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new CommunityNameCheckDto(false, null);

        var existing = await _communityRepository.GetByNameAsync(name.Trim(), cancellationToken);
        if (existing is null || !existing.IsActive)
            return new CommunityNameCheckDto(false, null);

        return new CommunityNameCheckDto(true, ToDto(existing));
    }

    public async Task<CommunityDto> CreateAsync(CreateCommunityRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);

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

    public async Task<CommunityRequestDto> RequestCommunityAsync(CreateCommunityRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);

        var name = request.Name.Trim();
        var existing = await _communityRepository.GetByNameAsync(name, cancellationToken);
        if (existing is not null)
            throw new ConflictException($"Community '{existing.Name}' already exists.");

        var userId = _currentUser.GetRequiredUserId();
        var requester = await _userRepository.GetByIdAsync(userId, cancellationToken);

        var entity = new CommunityRequest
        {
            RequestId = Guid.NewGuid(),
            RequestedByUserId = userId,
            Name = name,
            Description = request.Description?.Trim(),
            AddressLine1 = request.AddressLine1.Trim(),
            City = request.City.Trim(),
            State = request.State?.Trim(),
            PostalCode = request.PostalCode?.Trim(),
            Country = string.IsNullOrWhiteSpace(request.Country) ? "India" : request.Country.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Status = "PENDING",
            CreatedAt = DateTimeOffset.UtcNow
        };

        entity = await _requestRepository.InsertAsync(entity, cancellationToken);

        var requesterInfo = requester is null ? userId.ToString() : $"{requester.FirstName} {requester.LastName} ({requester.Email})".Trim();
        var subject = $"[LittleLeaf] New Community Request: {entity.Name}";
        var body =
            $"A user has requested to add a new community on LittleLeaf.\n\n" +
            $"Requested By: {requesterInfo}\n" +
            $"Community Name: {entity.Name}\n" +
            $"Address: {entity.AddressLine1}, {entity.City}, {entity.State} {entity.PostalCode}, {entity.Country}\n" +
            $"Coordinates: {entity.Latitude}, {entity.Longitude}\n" +
            $"Request ID: {entity.RequestId}\n";

        await _emailSender.SendAsync(_adminNotificationEmail, subject, body, cancellationToken);

        return ToRequestDto(entity);
    }

    public async Task<IReadOnlyList<CommunityRequestDto>> GetRequestsAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        var items = await _requestRepository.GetAllAsync(status, cancellationToken);
        return items.Select(ToRequestDto).ToList();
    }

    public async Task<CommunityDto> ApproveRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        var req = await _requestRepository.GetByIdAsync(requestId, cancellationToken)
                  ?? throw new NotFoundException("Community request not found.");

        if (!string.Equals(req.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException($"Community request is already {req.Status}.");

        var existing = await _communityRepository.GetByNameAsync(req.Name, cancellationToken);
        if (existing is not null)
            throw new ConflictException($"Community '{existing.Name}' already exists.");

        var community = new Community
        {
            CommunityId = Guid.NewGuid(),
            Name = req.Name,
            Description = req.Description,
            AddressLine1 = req.AddressLine1,
            City = req.City,
            State = req.State,
            PostalCode = req.PostalCode,
            Country = req.Country,
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        community = await _communityRepository.InsertAsync(community, cancellationToken);

        req.Status = "APPROVED";
        req.ReviewedAt = DateTimeOffset.UtcNow;
        req.ReviewedByUserId = _currentUser.GetRequiredUserId();
        await _requestRepository.UpdateAsync(req, cancellationToken);

        return ToDto(community);
    }

    public async Task<CommunityRequestDto> RejectRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        var req = await _requestRepository.GetByIdAsync(requestId, cancellationToken)
                  ?? throw new NotFoundException("Community request not found.");

        if (!string.Equals(req.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException($"Community request is already {req.Status}.");

        req.Status = "REJECTED";
        req.ReviewedAt = DateTimeOffset.UtcNow;
        req.ReviewedByUserId = _currentUser.GetRequiredUserId();
        await _requestRepository.UpdateAsync(req, cancellationToken);

        return ToRequestDto(req);
    }

    private static void ValidateRequest(CreateCommunityRequest request)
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

    private static CommunityRequestDto ToRequestDto(CommunityRequest req) => new(
        req.RequestId,
        req.RequestedByUserId,
        req.Name,
        req.Description,
        req.AddressLine1,
        req.City,
        req.State,
        req.PostalCode,
        req.Country,
        req.Latitude,
        req.Longitude,
        req.Status,
        req.CreatedAt,
        req.ReviewedAt,
        req.ReviewedByUserId);
}
