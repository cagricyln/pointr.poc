using Microsoft.AspNetCore.Mvc;
using pointr.poc.Models.DTOs;
using pointr.poc.Services.Interfaces;

namespace pointr.poc.Controllers;

[ApiController]
[Route("api/v1/sites/{siteId:guid}/pages")]
[Produces("application/json")]
public class PagesController : ControllerBase
{
    private readonly IPageService _pageService;
    private readonly ILogger<PagesController> _logger;

    public PagesController(IPageService pageService, ILogger<PagesController> logger)
    {
        _pageService = pageService ?? throw new ArgumentNullException(nameof(pageService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<PageResponse>>> GetPages(
        [FromRoute] Guid siteId,
        [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("GET /api/v1/sites/{SiteId}/pages - PageNumber: {PageNumber}, PageSize: {PageSize}, IncludeArchived: {IncludeArchived}", 
            siteId, pageNumber, pageSize, includeArchived);

        if (pageNumber < 1)
            throw new ArgumentException("Page number must be greater than 0", nameof(pageNumber));

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentException("Page size must be between 1 and 100", nameof(pageSize));

        var result = await _pageService.GetPagesBySiteAsync(
            siteId, includeArchived, pageNumber, pageSize, cancellationToken);

        return Ok(result);
    }

    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(PageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse>> GetPage(
        [FromRoute] Guid siteId,
        [FromRoute] string slug,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("GET /api/v1/sites/{SiteId}/pages/{Slug}", siteId, slug);

        var page = await _pageService.GetPageBySlugAsync(siteId, slug, cancellationToken);
        
        return page != null ? Ok(page) : NotFound();
    }

    [HttpGet("{slug}/published")]
    [ProducesResponseType(typeof(PagePublishedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagePublishedResponse>> GetPublishedPage(
        [FromRoute] Guid siteId,
        [FromRoute] string slug,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("GET /api/v1/sites/{SiteId}/pages/{Slug}/published", siteId, slug);

        var publishedPage = await _pageService.GetPublishedPageAsync(siteId, slug, cancellationToken);
        
        return publishedPage != null ? Ok(publishedPage) : NotFound();
    }

    [HttpPost]
    [ProducesResponseType(typeof(PageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PageResponse>> CreatePage(
        [FromRoute] Guid siteId,
        [FromBody] CreatePageRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("POST /api/v1/sites/{SiteId}/pages - Creating page with slug '{Slug}'", siteId, request.Slug);

        request.SiteId = siteId;

        var createdPage = await _pageService.CreatePageAsync(request, cancellationToken);

        return CreatedAtAction(
            nameof(GetPage),
            new { siteId = createdPage.SiteId, slug = createdPage.Slug },
            createdPage);
    }

    [HttpPut("{slug}")]
    [ProducesResponseType(typeof(PageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PageResponse>> UpdatePage(
        [FromRoute] Guid siteId,
        [FromRoute] string slug,
        [FromBody] UpdatePageRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("PUT /api/v1/sites/{SiteId}/pages/{Slug}", siteId, slug);

        var updatedPage = await _pageService.UpdatePageAsync(siteId, slug, request, cancellationToken);
        return Ok(updatedPage);
    }

    [HttpDelete("{slug}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAndMaybePublish(
        [FromRoute] Guid siteId,
        [FromRoute] string slug,
        [FromQuery] int? publishDraft = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("DELETE /api/v1/sites/{SiteId}/pages/{Slug} - Archiving page with publishDraft: {PublishDraft}", 
            siteId, slug, publishDraft);

        await _pageService.ArchiveAndMaybePublishAsync(siteId, slug, publishDraft, cancellationToken);
        
        return NoContent();
    }

    [HttpPost("{slug}/drafts")]
    [ProducesResponseType(typeof(PageDraftResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageDraftResponse>> CreatePageDraft(
        [FromRoute] Guid siteId,
        [FromRoute] string slug,
        [FromBody] CreatePageDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("POST /api/v1/sites/{SiteId}/pages/{Slug}/drafts", siteId, slug);

        var createdDraft = await _pageService.CreatePageDraftAsync(siteId, slug, request, cancellationToken);

        return CreatedAtAction(
            nameof(GetPageDrafts),
            new { siteId, slug },
            createdDraft);
    }

    [HttpGet("{slug}/drafts")]
    [ProducesResponseType(typeof(List<PageDraftResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PageDraftResponse>>> GetPageDrafts(
        [FromRoute] Guid siteId,
        [FromRoute] string slug,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("GET /api/v1/sites/{SiteId}/pages/{Slug}/drafts", siteId, slug);

        var drafts = await _pageService.GetPageDraftsAsync(siteId, slug, cancellationToken);
        return Ok(drafts);
    }

    [HttpPost("{slug}/publish")]
    [ProducesResponseType(typeof(PagePublishedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagePublishedResponse>> PublishPageDraft(
        [FromRoute] Guid siteId,
        [FromRoute] string slug,
        [FromBody] PublishPageRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("POST /api/v1/sites/{SiteId}/pages/{Slug}/publish - Publishing draft {DraftId}", siteId, slug, request.DraftId);

        var publishedResult = await _pageService.PublishPageDraftAsync(siteId, slug, request, cancellationToken);
        return Ok(publishedResult);
    }
}