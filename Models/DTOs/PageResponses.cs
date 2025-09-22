namespace pointr.poc.Models.DTOs;

public class PageResponse
{
    public int Id { get; set; }
    public Guid SiteId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public bool IsArchived { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public string RowVersion { get; set; } = string.Empty;
    public PagePublishedResponse? Published { get; set; }
    public List<PageDraftResponse> Drafts { get; set; } = [];
}

public class PageDraftResponse
{
    public int Id { get; set; }
    public int DraftNumber { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
    public bool IsPublished { get; set; }
}

public class PagePublishedResponse
{
    public int DraftId { get; set; }
    public int DraftNumber { get; set; }
    public DateTime PublishedUtc { get; set; }
    public string Content { get; set; } = string.Empty;
}

public class PagedResponse<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}