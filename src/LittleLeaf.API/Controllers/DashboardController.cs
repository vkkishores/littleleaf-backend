using LittleLeaf.Application.Dashboards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("owner")]
    public async Task<ActionResult<OwnerDashboardDto>> Owner(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetOwnerAsync(cancellationToken));

    [HttpGet("renter")]
    public async Task<ActionResult<RenterDashboardDto>> Renter(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetRenterAsync(cancellationToken));

    [HttpGet("admin")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<object>> Admin(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetAdminAsync(cancellationToken));
}
