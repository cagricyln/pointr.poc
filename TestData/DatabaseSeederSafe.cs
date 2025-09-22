using Microsoft.EntityFrameworkCore;
using pointr.poc.Data;
using pointr.poc.Models.Entities;

namespace pointr.poc.TestData;

public static class DatabaseSeederSafe
{
    public static async Task SeedTestDataSafeAsync(ApplicationDbContext context)
    {
        try
        {
            Console.WriteLine("Starting safe database seeding...");

            if (await context.Pages.AnyAsync())
            {
                Console.WriteLine("Database already contains data. Skipping seed operation.");
                return;
            }

            var testSiteId1 = Guid.Parse("123e4567-e89b-12d3-a456-426614174001");
            var testSiteId2 = Guid.Parse("123e4567-e89b-12d3-a456-426614174002");

            // Step 1: Create Pages
            var pages = new List<Page>
            {
                new() { SiteId = testSiteId1, Slug = "home", IsArchived = false, UpdatedUtc = DateTime.UtcNow.AddHours(-2) },
                new() { SiteId = testSiteId1, Slug = "about-us", IsArchived = false, UpdatedUtc = DateTime.UtcNow.AddHours(-1.5) },
                new() { SiteId = testSiteId2, Slug = "contact", IsArchived = false, UpdatedUtc = DateTime.UtcNow.AddHours(-1) }
            };

            context.Pages.AddRange(pages);
            await context.SaveChangesAsync();
            Console.WriteLine($"? Created {pages.Count} pages");

            // Step 2: Create PageDrafts
            var drafts = new List<PageDraft>();
            
            // Home page drafts
            for (int i = 1; i <= 3; i++)
            {
                drafts.Add(new PageDraft
                {
                    PageId = pages[0].Id,
                    DraftNumber = i,
                    Content = $"<h1>Home Page Content - Draft {i}</h1><p>This is draft #{i} for the home page.</p>",
                    CreatedUtc = DateTime.UtcNow.AddMinutes(-120 + (i * 30))
                });
            }

            // About page drafts
            for (int i = 1; i <= 3; i++)
            {
                drafts.Add(new PageDraft
                {
                    PageId = pages[1].Id,
                    DraftNumber = i,
                    Content = $"<h1>About Us - Draft {i}</h1><p>This is draft #{i} for the about us page.</p>",
                    CreatedUtc = DateTime.UtcNow.AddMinutes(-100 + (i * 25))
                });
            }

            // Contact page drafts
            for (int i = 1; i <= 3; i++)
            {
                drafts.Add(new PageDraft
                {
                    PageId = pages[2].Id,
                    DraftNumber = i,
                    Content = $"<h1>Contact Us - Draft {i}</h1><p>This is draft #{i} for the contact page.</p>",
                    CreatedUtc = DateTime.UtcNow.AddMinutes(-80 + (i * 20))
                });
            }

            context.PageDrafts.AddRange(drafts);
            await context.SaveChangesAsync();
            Console.WriteLine($"? Created {drafts.Count} drafts");

            // Step 3: Create Published Pages
            var published = new List<PagePublished>
            {
                new() { PageId = pages[0].Id, DraftId = drafts[2].Id, PublishedUtc = DateTime.UtcNow.AddMinutes(-5) },   // Home: Draft 3
                new() { PageId = pages[1].Id, DraftId = drafts[4].Id, PublishedUtc = DateTime.UtcNow.AddMinutes(-10) },  // About: Draft 2
                new() { PageId = pages[2].Id, DraftId = drafts[8].Id, PublishedUtc = DateTime.UtcNow.AddMinutes(-2) }    // Contact: Draft 3
            };

            context.PagePublished.AddRange(published);
            await context.SaveChangesAsync();
            Console.WriteLine($"? Created {published.Count} published pages");

            Console.WriteLine("?? Safe database seeding completed successfully!");
            Console.WriteLine("\n?? Summary:");
            Console.WriteLine($"   • {pages.Count} Pages created");
            Console.WriteLine($"   • {drafts.Count} Drafts created");
            Console.WriteLine($"   • {published.Count} Published records created");

            Console.WriteLine("\n?? Test these endpoints:");
            Console.WriteLine($"   GET /api/v1/sites/{testSiteId1}/pages");
            Console.WriteLine($"   GET /api/v1/sites/{testSiteId1}/pages/home");
            Console.WriteLine($"   GET /api/v1/sites/{testSiteId1}/pages/home/published");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"? Seeding failed: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"   Inner exception: {ex.InnerException.Message}");
            }
            throw;
        }
    }
}