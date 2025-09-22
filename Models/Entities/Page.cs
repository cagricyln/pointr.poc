using System.ComponentModel.DataAnnotations;

namespace pointr.poc.Models.Entities;

public class Page
{
    [Key]
    public int Id { get; set; }

    [Required]
    public Guid SiteId { get; set; }

    [Required]
    [MaxLength(255)]
    public string Slug { get; set; } = string.Empty;

    public bool IsArchived { get; set; } = false;

    [Required]
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public virtual ICollection<PageDraft> PageDrafts { get; set; } = [];
    public virtual PagePublished? PagePublished { get; set; }
}