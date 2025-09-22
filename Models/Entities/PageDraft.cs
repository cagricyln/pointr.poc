using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pointr.poc.Models.Entities;

public class PageDraft
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int PageId { get; set; }

    [Required]
    public int DraftNumber { get; set; }

    [Required]
    [Column(TypeName = "text")]
    public string Content { get; set; } = string.Empty;

    [Required]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(PageId))]
    public virtual Page Page { get; set; } = null!;
    public virtual PagePublished? PagePublished { get; set; }
}