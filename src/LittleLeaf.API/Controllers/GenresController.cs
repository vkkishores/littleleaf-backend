using LittleLeaf.Application.Genres;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/genres")]
public sealed class GenresController : ControllerBase
{
    private readonly IGenreService _genreService;

    public GenresController(IGenreService genreService)
    {
        _genreService = genreService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GenreDto>>> GetActive(CancellationToken cancellationToken)
        => Ok(await _genreService.GetActiveAsync(cancellationToken));
}
