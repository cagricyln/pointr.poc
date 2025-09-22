using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using pointr.poc.Common.Exceptions;
using pointr.poc.Data;
using pointr.poc.Models.DTOs;
using pointr.poc.Models.Entities;
using pointr.poc.Services.Interfaces;

namespace pointr.poc.Services.Implementations;

public class PageService : IPageService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<PageService> _logger;

    private static readonly TimeSpan PublishedPageCacheTtl = TimeSpan.FromSeconds(60);
    private const string PublishedPageCacheKeyPrefix = "published_page";

    public PageService(ApplicationDbContext context, IMemoryCache cache, ILogger<PageService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    #region Public Methods

    public async Task<PagedResponse<PageResponse>> GetPagesBySiteAsync(
        Guid siteId, 
        bool includeArchived = false, 
        int pageNumber = 1, 
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving pages for site {SiteId}, includeArchived: {IncludeArchived}", siteId, includeArchived);

        var query = _context.Pages
            .Where(p => p.SiteId == siteId);

        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var pages = await query
            .OrderBy(p => p.Slug)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.PagePublished)
                .ThenInclude(pp => pp!.Draft)
            .Include(p => p.PageDrafts.OrderByDescending(pd => pd.DraftNumber))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var pageResponses = pages.Select(MapToPageResponse).ToList();

        return new PagedResponse<PageResponse>
        {
            Items = pageResponses,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<PageResponse?> GetPageBySlugAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving page with slug '{Slug}' from site {SiteId}", slug, siteId);

        var page = await GetPageWithFullDetailsAsync(siteId, slug, cancellationToken);
        return page != null ? MapToPageResponse(page) : null;
    }

    public async Task<PagePublishedResponse?> GetPublishedPageAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GeneratePublishedPageCacheKey(siteId, slug);

        _logger.LogInformation("Retrieving published page '{Slug}' from site {SiteId} with cache key {CacheKey}", 
            slug, siteId, cacheKey);

        if (_cache.TryGetValue(cacheKey, out PagePublishedResponse? cachedResponse))
        {
            _logger.LogInformation("Published page cache HIT for {CacheKey}", cacheKey);
            return cachedResponse;
        }

        _logger.LogInformation("Published page cache MISS for {CacheKey}, querying database", cacheKey);

        var publishedPage = await _context.Pages
            .Where(p => p.SiteId == siteId && p.Slug == slug && !p.IsArchived)
            .Include(p => p.PagePublished)
                .ThenInclude(pp => pp!.Draft)
            .Where(p => p.PagePublished != null)
            .Select(p => new PagePublishedResponse
            {
                DraftId = p.PagePublished!.DraftId,
                DraftNumber = p.PagePublished.Draft!.DraftNumber,
                PublishedUtc = p.PagePublished.PublishedUtc,
                Content = p.PagePublished.Draft.Content
            })
            .FirstOrDefaultAsync(cancellationToken);

        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = PublishedPageCacheTtl,
            Size = 1
        };

        _cache.Set(cacheKey, publishedPage, cacheOptions);

        _logger.LogInformation("Published page stored in cache with key {CacheKey}, TTL: {TTL}s", 
            cacheKey, PublishedPageCacheTtl.TotalSeconds);

        return publishedPage;
    }

    public async Task<PageResponse> CreatePageAsync(
        CreatePageRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new page with slug '{Slug}' for site {SiteId}", request.Slug, request.SiteId);

        await ValidateSlugUniquenessAsync(request.SiteId, request.Slug, excludePageId: null, cancellationToken);

        var page = new Page
        {
            SiteId = request.SiteId,
            Slug = request.Slug,
            UpdatedUtc = DateTime.UtcNow
        };

        _context.Pages.Add(page);
        await _context.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrEmpty(request.InitialContent))
        {
            var initialDraft = new PageDraft
            {
                PageId = page.Id,
                DraftNumber = 1,
                Content = request.InitialContent,
                CreatedUtc = DateTime.UtcNow
            };

            _context.PageDrafts.Add(initialDraft);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var createdPage = await GetPageWithFullDetailsAsync(page.Id, cancellationToken);
        _logger.LogInformation("Successfully created page with ID {PageId}", page.Id);
        return MapToPageResponse(createdPage!);
    }

    public async Task<PageResponse> UpdatePageAsync(
        Guid siteId, 
        string slug, 
        UpdatePageRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating page '{Slug}' in site {SiteId}", slug, siteId);

        var page = await GetPageBasicAsync(siteId, slug, cancellationToken) 
                   ?? throw new NotFoundException("Page", $"{siteId}/{slug}");

        var providedRowVersion = Convert.FromBase64String(request.RowVersion);
        if (!page.RowVersion.SequenceEqual(providedRowVersion))
        {
            throw new ConcurrencyException("Page", page.Id);
        }

        var originalSlug = page.Slug;

        if (!string.IsNullOrEmpty(request.Slug) && request.Slug != page.Slug)
        {
            await ValidateSlugUniquenessAsync(siteId, request.Slug, excludePageId: page.Id, cancellationToken);
            page.Slug = request.Slug;
        }

        page.UpdatedUtc = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);

            InvalidatePublishedPageCache(siteId, originalSlug);
            if (request.Slug != null && request.Slug != originalSlug)
            {
                InvalidatePublishedPageCache(siteId, request.Slug);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException("Page", page.Id);
        }

        var updatedPage = await GetPageWithFullDetailsAsync(page.Id, cancellationToken);
        _logger.LogInformation("Successfully updated page with ID {PageId}", page.Id);
        return MapToPageResponse(updatedPage!);
    }

    public async Task<bool> ArchivePageAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Archiving page '{Slug}' in site {SiteId}", slug, siteId);

        var page = await GetPageBasicAsync(siteId, slug, cancellationToken)
                   ?? throw new NotFoundException("Page", $"{siteId}/{slug}");

        page.IsArchived = true;
        page.UpdatedUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        InvalidatePublishedPageCache(siteId, slug);

        _logger.LogInformation("Successfully archived page with ID {PageId}", page.Id);
        return true;
    }

    public async Task<bool> ArchiveAndMaybePublishAsync(
        Guid siteId, 
        string slug, 
        int? publishDraftId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Archiving page '{Slug}' in site {SiteId} with optional publish draft {PublishDraftId}", 
            slug, siteId, publishDraftId);

        const int maxRetryAttempts = 2;
        var currentAttempt = 0;

        while (currentAttempt <= maxRetryAttempts)
        {
            try
            {
                using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
                
                var page = await _context.Pages
                    .Where(p => p.SiteId == siteId && p.Slug == slug)
                    .Include(p => p.PagePublished)
                    .FirstOrDefaultAsync(cancellationToken);

                if (page == null)
                {
                    throw new NotFoundException("Page", $"{siteId}/{slug}");
                }

                var wasAlreadyArchived = page.IsArchived;

                page.IsArchived = true;
                page.UpdatedUtc = DateTime.UtcNow;

                if (publishDraftId.HasValue)
                {
                    var draft = await _context.PageDrafts
                        .Where(pd => pd.Id == publishDraftId.Value && pd.PageId == page.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (draft == null)
                    {
                        throw new InvalidOperationException($"Draft {publishDraftId.Value} does not belong to page {page.Id}");
                    }

                    if (page.PagePublished == null)
                    {
                        page.PagePublished = new PagePublished
                        {
                            PageId = page.Id,
                            DraftId = publishDraftId.Value,
                            PublishedUtc = DateTime.UtcNow
                        };
                        _context.PagePublished.Add(page.PagePublished);
                    }
                    else
                    {
                        page.PagePublished.DraftId = publishDraftId.Value;
                        page.PagePublished.PublishedUtc = DateTime.UtcNow;
                    }

                    _logger.LogInformation("Publishing draft {DraftId} atomically with archive for page {PageId}", 
                        publishDraftId.Value, page.Id);
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                InvalidatePublishedPageCache(siteId, slug);

                _logger.LogInformation("Successfully archived page {PageId} (was already archived: {WasAlreadyArchived})", 
                    page.Id, wasAlreadyArchived);
                
                return true;
            }
            catch (DbUpdateConcurrencyException) when (currentAttempt < maxRetryAttempts)
            {
                currentAttempt++;
                _logger.LogWarning("Concurrency exception on attempt {Attempt} for page {Slug} in site {SiteId}, retrying...", 
                    currentAttempt, slug, siteId);
                
                _context.ChangeTracker.Clear();
                
                await Task.Delay(TimeSpan.FromMilliseconds(100 * currentAttempt), cancellationToken);
            }
        }

        throw new ConcurrencyException("Page", $"{siteId}/{slug}");
    }

    public async Task<PageDraftResponse> CreatePageDraftAsync(
        Guid siteId, 
        string slug, 
        CreatePageDraftRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new draft for page '{Slug}' in site {SiteId}", slug, siteId);

        var page = await GetPageWithDraftsAsync(siteId, slug, cancellationToken)
                   ?? throw new NotFoundException("Page", $"{siteId}/{slug}");

        var nextDraftNumber = page.PageDrafts.Count > 0 
            ? page.PageDrafts.Max(pd => pd.DraftNumber) + 1 
            : 1;

        var draft = new PageDraft
        {
            PageId = page.Id,
            DraftNumber = nextDraftNumber,
            Content = request.Content,
            CreatedUtc = DateTime.UtcNow
        };

        _context.PageDrafts.Add(draft);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Successfully created draft {DraftNumber} for page {PageId}", nextDraftNumber, page.Id);
        
        return new PageDraftResponse
        {
            Id = draft.Id,
            DraftNumber = draft.DraftNumber,
            Content = draft.Content,
            CreatedUtc = draft.CreatedUtc,
            IsPublished = false
        };
    }

    public async Task<PagePublishedResponse> PublishPageDraftAsync(
        Guid siteId, 
        string slug, 
        PublishPageRequest request, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Publishing draft {DraftId} for page '{Slug}' in site {SiteId}", request.DraftId, slug, siteId);

        var page = await GetPageWithPublishedAsync(siteId, slug, cancellationToken)
                   ?? throw new NotFoundException("Page", $"{siteId}/{slug}");

        var draft = await _context.PageDrafts
            .Where(pd => pd.Id == request.DraftId && pd.PageId == page.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (draft == null)
        {
            throw new NotFoundException("PageDraft", request.DraftId);
        }

        if (page.PagePublished == null)
        {
            page.PagePublished = new PagePublished
            {
                PageId = page.Id,
                DraftId = request.DraftId,
                PublishedUtc = DateTime.UtcNow
            };
            _context.PagePublished.Add(page.PagePublished);
        }
        else
        {
            page.PagePublished.DraftId = request.DraftId;
            page.PagePublished.PublishedUtc = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);

        InvalidatePublishedPageCache(siteId, slug);

        _logger.LogInformation("Successfully published draft {DraftId} for page {PageId}", request.DraftId, page.Id);

        return new PagePublishedResponse
        {
            DraftId = request.DraftId,
            DraftNumber = draft.DraftNumber,
            PublishedUtc = page.PagePublished.PublishedUtc,
            Content = draft.Content
        };
    }

    public async Task<List<PageDraftResponse>> GetPageDraftsAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving drafts for page '{Slug}' in site {SiteId}", slug, siteId);

        var page = await GetPageWithFullDetailsAsync(siteId, slug, cancellationToken)
                   ?? throw new NotFoundException("Page", $"{siteId}/{slug}");

        return page.PageDrafts.Select(draft => new PageDraftResponse
        {
            Id = draft.Id,
            DraftNumber = draft.DraftNumber,
            Content = draft.Content,
            CreatedUtc = draft.CreatedUtc,
            IsPublished = page.PagePublished?.DraftId == draft.Id
        }).ToList();
    }

    #endregion

    #region Private Helper Methods

    /// <summary>
    /// Gets a page with full navigation properties (PagePublished, PageDrafts) for complete data retrieval
    /// </summary>
    private async Task<Page?> GetPageWithFullDetailsAsync(Guid siteId, string slug, CancellationToken cancellationToken)
    {
        return await _context.Pages
            .Where(p => p.SiteId == siteId && p.Slug == slug && !p.IsArchived)
            .Include(p => p.PagePublished)
                .ThenInclude(pp => pp!.Draft)
            .Include(p => p.PageDrafts.OrderByDescending(pd => pd.DraftNumber))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Gets a page with full navigation properties by ID for complete data retrieval
    /// </summary>
    private async Task<Page?> GetPageWithFullDetailsAsync(int pageId, CancellationToken cancellationToken)
    {
        return await _context.Pages
            .Where(p => p.Id == pageId)
            .Include(p => p.PagePublished)
                .ThenInclude(pp => pp!.Draft)
            .Include(p => p.PageDrafts.OrderByDescending(pd => pd.DraftNumber))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Gets a page with drafts for draft creation operations
    /// </summary>
    private async Task<Page?> GetPageWithDraftsAsync(Guid siteId, string slug, CancellationToken cancellationToken)
    {
        return await _context.Pages
            .Where(p => p.SiteId == siteId && p.Slug == slug && !p.IsArchived)
            .Include(p => p.PageDrafts)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Gets a page with published information for publish operations
    /// </summary>
    private async Task<Page?> GetPageWithPublishedAsync(Guid siteId, string slug, CancellationToken cancellationToken)
    {
        return await _context.Pages
            .Where(p => p.SiteId == siteId && p.Slug == slug && !p.IsArchived)
            .Include(p => p.PagePublished)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Gets a basic page entity without navigation properties for simple operations
    /// </summary>
    private async Task<Page?> GetPageBasicAsync(Guid siteId, string slug, CancellationToken cancellationToken)
    {
        return await _context.Pages
            .Where(p => p.SiteId == siteId && p.Slug == slug && !p.IsArchived)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Validates that a slug is unique within a site, optionally excluding a specific page
    /// </summary>
    private async Task ValidateSlugUniquenessAsync(Guid siteId, string slug, int? excludePageId, CancellationToken cancellationToken)
    {
        var query = _context.Pages.Where(p => p.SiteId == siteId && p.Slug == slug);
        
        if (excludePageId.HasValue)
        {
            query = query.Where(p => p.Id != excludePageId.Value);
        }

        var slugExists = await query.AnyAsync(cancellationToken);

        if (slugExists)
        {
            throw new InvalidOperationException($"A page with slug '{slug}' already exists in site {siteId}.");
        }
    }

    private static string GeneratePublishedPageCacheKey(Guid siteId, string slug)
    {
        return $"{PublishedPageCacheKeyPrefix}:{siteId}:{slug.ToLowerInvariant()}";
    }

    private void InvalidatePublishedPageCache(Guid siteId, string slug)
    {
        var cacheKey = GeneratePublishedPageCacheKey(siteId, slug);
        _cache.Remove(cacheKey);
        _logger.LogInformation("Invalidated published page cache for key {CacheKey}", cacheKey);
    }

    private static PageResponse MapToPageResponse(Page page)
    {
        return new PageResponse
        {
            Id = page.Id,
            SiteId = page.SiteId,
            Slug = page.Slug,
            IsArchived = page.IsArchived,
            UpdatedUtc = page.UpdatedUtc,
            RowVersion = Convert.ToBase64String(page.RowVersion),
            Published = page.PagePublished != null ? new PagePublishedResponse
            {
                DraftId = page.PagePublished.DraftId,
                DraftNumber = page.PagePublished.Draft?.DraftNumber ?? 0,
                PublishedUtc = page.PagePublished.PublishedUtc,
                Content = page.PagePublished.Draft?.Content ?? string.Empty
            } : null,
            Drafts = page.PageDrafts.Select(draft => new PageDraftResponse
            {
                Id = draft.Id,
                DraftNumber = draft.DraftNumber,
                Content = draft.Content,
                CreatedUtc = draft.CreatedUtc,
                IsPublished = page.PagePublished?.DraftId == draft.Id
            }).OrderByDescending(d => d.DraftNumber).ToList()
        };
    }

    #endregion
}