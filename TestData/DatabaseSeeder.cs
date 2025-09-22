using Microsoft.EntityFrameworkCore;
using pointr.poc.Data;
using pointr.poc.Models.Entities;

namespace pointr.poc.TestData;

public static class DatabaseSeeder
{
    public static async Task SeedTestDataAsync(ApplicationDbContext context)
    {
        if (await context.Pages.AnyAsync())
        {
            Console.WriteLine("Database already contains data. Skipping seed operation.");
            return;
        }

        Console.WriteLine("Please use DatabaseSeederSafe for safer seeding operations.");
        await DatabaseSeederSafe.SeedTestDataSafeAsync(context);
    }

    public static void AddSeedingToProgram(WebApplication app)
    {
        Console.WriteLine("DatabaseSeeder is deprecated. Use DatabaseSeederSafe instead.");
    }
}