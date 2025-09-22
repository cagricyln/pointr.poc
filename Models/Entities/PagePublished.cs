using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pointr.poc.Models.Entities;

public class PagePublished
{
    [Key]
    [ForeignKey(nameof(Page))]
    public int PageId { get; set; }

    [Required]
    public int DraftId { get; set; }

    [Required]
    public DateTime PublishedUtc { get; set; } = DateTime.UtcNow;

    public virtual Page Page { get; set; } = null!;

    [ForeignKey(nameof(DraftId))]
    public virtual PageDraft Draft { get; set; } = null!;
}