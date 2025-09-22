using Microsoft.EntityFrameworkCore;
using pointr.poc.Models.Entities;

namespace pointr.poc.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Page> Pages { get; set; } = null!;
    public DbSet<PageDraft> PageDrafts { get; set; } = null!;
    public DbSet<PagePublished> PagePublished { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigurePageEntity(modelBuilder);
        ConfigurePageDraftEntity(modelBuilder);
        ConfigurePagePublishedEntity(modelBuilder);
        ApplyGlobalConfigurations(modelBuilder);
    }

    private static void ConfigurePageEntity(ModelBuilder modelBuilder)
    {
        var pageEntity = modelBuilder.Entity<Page>();

        pageEntity.HasKey(p => p.Id);

        pageEntity.Property(p => p.Slug)
            .IsRequired()
            .HasMaxLength(255)
            .HasComment("URL-friendly identifier for the page");

        pageEntity.Property(p => p.UpdatedUtc)
            .IsRequired()
            .HasComment("Last update timestamp in UTC");

        pageEntity.Property(p => p.IsArchived)
            .IsRequired()
            .HasDefaultValue(false)
            .HasComment("Soft delete flag for page archival");

        pageEntity.HasIndex(p => new { p.SiteId, p.Slug })
            .IsUnique()
            .HasDatabaseName("IX_Pages_SiteId_Slug");

        pageEntity.HasIndex(p => new { p.SiteId, p.IsArchived })
            .HasDatabaseName("IX_Pages_SiteId_IsArchived");

        pageEntity.HasMany(p => p.PageDrafts)
            .WithOne(pd => pd.Page)
            .HasForeignKey(pd => pd.PageId)
            .OnDelete(DeleteBehavior.Cascade);

        pageEntity.HasOne(p => p.PagePublished)
            .WithOne(pp => pp.Page)
            .HasForeignKey<PagePublished>(pp => pp.PageId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePageDraftEntity(ModelBuilder modelBuilder)
    {
        var pageDraftEntity = modelBuilder.Entity<PageDraft>();

        pageDraftEntity.HasKey(pd => pd.Id);

        pageDraftEntity.Property(pd => pd.Content)
            .IsRequired()
            .HasColumnType("text")
            .HasComment("Draft content body");

        pageDraftEntity.Property(pd => pd.DraftNumber)
            .IsRequired()
            .HasComment("Sequential version number within page scope");

        pageDraftEntity.Property(pd => pd.CreatedUtc)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasComment("Draft creation timestamp in UTC");

        pageDraftEntity.HasIndex(pd => new { pd.PageId, pd.DraftNumber })
            .IsUnique()
            .HasDatabaseName("IX_PageDrafts_PageId_DraftNumber");

        pageDraftEntity.HasIndex(pd => pd.PageId)
            .HasDatabaseName("IX_PageDrafts_PageId");
    }

    private static void ConfigurePagePublishedEntity(ModelBuilder modelBuilder)
    {
        var pagePublishedEntity = modelBuilder.Entity<PagePublished>();

        pagePublishedEntity.HasKey(pp => pp.PageId);

        pagePublishedEntity.Property(pp => pp.PublishedUtc)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasComment("Publication timestamp in UTC");

        pagePublishedEntity.HasOne(pp => pp.Draft)
            .WithOne(pd => pd.PagePublished)
            .HasForeignKey<PagePublished>(pp => pp.DraftId)
            .OnDelete(DeleteBehavior.Restrict);

        pagePublishedEntity.HasIndex(pp => pp.DraftId)
            .IsUnique()
            .HasDatabaseName("IX_PagePublished_DraftId");
    }

    private static void ApplyGlobalConfigurations(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                {
                    property.SetComment($"{property.Name} stored in UTC");
                }
            }
        }

        modelBuilder.HasDefaultSchema("public");
    }
}