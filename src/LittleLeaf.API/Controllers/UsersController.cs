using LittleLeaf.Application.Auth;
using LittleLeaf.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetMe(CancellationToken cancellationToken)
        => Ok(await _userService.GetMeAsync(cancellationToken));

    [HttpPut("me")]
    public async Task<ActionResult<UserDto>> UpdateMe([FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
        => Ok(await _userService.UpdateMeAsync(request, cancellationToken));

    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<UserDto>> GetById(Guid userId, CancellationToken cancellationToken)
        => Ok(await _userService.GetByIdAsync(userId, cancellationToken));

    [HttpGet("me/addresses")]
    public async Task<ActionResult<IReadOnlyList<AddressDto>>> GetAddresses(CancellationToken cancellationToken)
        => Ok(await _userService.GetMyAddressesAsync(cancellationToken));

    [HttpPost("me/addresses")]
    public async Task<ActionResult<AddressDto>> AddAddress([FromBody] UpsertAddressRequest request, CancellationToken cancellationToken)
        => Ok(await _userService.AddAddressAsync(request, cancellationToken));

    [HttpPut("me/addresses/{addressId:guid}")]
    public async Task<ActionResult<AddressDto>> UpdateAddress(Guid addressId, [FromBody] UpsertAddressRequest request, CancellationToken cancellationToken)
        => Ok(await _userService.UpdateAddressAsync(addressId, request, cancellationToken));

    [HttpDelete("me/addresses/{addressId:guid}")]
    public async Task<IActionResult> DeleteAddress(Guid addressId, CancellationToken cancellationToken)
    {
        await _userService.DeleteAddressAsync(addressId, cancellationToken);
        return NoContent();
    }
}
