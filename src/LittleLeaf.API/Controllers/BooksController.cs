using LittleLeaf.Application.Books;
using LittleLeaf.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleLeaf.API.Controllers;

[ApiController]
[Authorize]
[Route("api/books")]
public sealed class BooksController : ControllerBase
{
    private readonly IBookService _bookService;

    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    [HttpPost]
    public async Task<ActionResult<BookDto>> Create([FromBody] CreateBookRequest request, CancellationToken cancellationToken)
        => Ok(await _bookService.CreateAsync(request, cancellationToken));

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PagedResult<BookDto>>> Get(
        [FromQuery] string? search,
        [FromQuery] string? genre,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _bookService.GetAsync(search, genre, page, pageSize, cancellationToken));

    [AllowAnonymous]
    [HttpGet("{bookId:guid}")]
    public async Task<ActionResult<BookDto>> GetById(Guid bookId, CancellationToken cancellationToken)
        => Ok(await _bookService.GetByIdAsync(bookId, cancellationToken));

    [HttpPut("{bookId:guid}")]
    public async Task<ActionResult<BookDto>> Update(Guid bookId, [FromBody] UpdateBookRequest request, CancellationToken cancellationToken)
        => Ok(await _bookService.UpdateAsync(bookId, request, cancellationToken));

    [HttpDelete("{bookId:guid}")]
    public async Task<IActionResult> Delete(Guid bookId, CancellationToken cancellationToken)
    {
        await _bookService.DeleteAsync(bookId, cancellationToken);
        return NoContent();
    }
}
