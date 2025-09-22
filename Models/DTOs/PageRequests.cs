using System.ComponentModel.DataAnnotations;

namespace pointr.poc.Models.DTOs;

public class CreatePageRequest
{
    [Required(ErrorMessage = "SiteId is required")]
    public Guid SiteId { get; set; }

    [Required(ErrorMessage = "Slug is required")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Slug must be between 1 and 255 characters")]
    [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", 
        ErrorMessage = "Slug must contain only lowercase letters, numbers, and hyphens")]
    public string Slug { get; set; } = string.Empty;

    public string? InitialContent { get; set; }
}

public class UpdatePageRequest
{
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Slug must be between 1 and 255 characters")]
    [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", 
        ErrorMessage = "Slug must contain only lowercase letters, numbers, and hyphens")]
    public string? Slug { get; set; }

    [Required(ErrorMessage = "RowVersion is required for updates")]
    public string RowVersion { get; set; } = string.Empty;
}

public class CreatePageDraftRequest
{
    [Required(ErrorMessage = "Content is required")]
    public string Content { get; set; } = string.Empty;
}

public class PublishPageRequest
{
    [Required(ErrorMessage = "DraftId is required")]
    [Range(1, int.MaxValue, ErrorMessage = "DraftId must be a positive integer")]
    public int DraftId { get; set; }
}