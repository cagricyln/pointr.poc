using pointr.poc.Models.DTOs;
using pointr.poc.Models.Entities;

namespace pointr.poc.Services.Interfaces;

public interface IPageService
{
    Task<PagedResponse<PageResponse>> GetPagesBySiteAsync(
        Guid siteId, 
        bool includeArchived = false, 
        int pageNumber = 1, 
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<PageResponse?> GetPageBySlugAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default);

    Task<PagePublishedResponse?> GetPublishedPageAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default);

    Task<PageResponse> CreatePageAsync(
        CreatePageRequest request, 
        CancellationToken cancellationToken = default);

    Task<PageResponse> UpdatePageAsync(
        Guid siteId, 
        string slug, 
        UpdatePageRequest request, 
        CancellationToken cancellationToken = default);

    Task<bool> ArchivePageAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default);

    Task<bool> ArchiveAndMaybePublishAsync(
        Guid siteId, 
        string slug, 
        int? publishDraftId = null,
        CancellationToken cancellationToken = default);

    Task<PageDraftResponse> CreatePageDraftAsync(
        Guid siteId, 
        string slug, 
        CreatePageDraftRequest request, 
        CancellationToken cancellationToken = default);

    Task<PagePublishedResponse> PublishPageDraftAsync(
        Guid siteId, 
        string slug, 
        PublishPageRequest request, 
        CancellationToken cancellationToken = default);

    Task<List<PageDraftResponse>> GetPageDraftsAsync(
        Guid siteId, 
        string slug, 
        CancellationToken cancellationToken = default);
}