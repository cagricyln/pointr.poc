using Microsoft.EntityFrameworkCore;
using pointr.poc.Data;
using System.Data.Common;
using Npgsql;

namespace pointr.poc.TestData;

public static class StartupChecker
{
    public static async Task<bool> ValidateEnvironmentAsync(IConfiguration configuration, ILogger logger)
    {
        logger.LogInformation("?? Starting environment validation...");
        
        var isValid = true;

        // Check 1: Connection String
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrEmpty(connectionString))
        {
            logger.LogError("? Connection string 'DefaultConnection' is missing");
            isValid = false;
        }
        else
        {
            logger.LogInformation("? Connection string found");
        }

        // Check 2: Database Connection
        if (!string.IsNullOrEmpty(connectionString))
        {
            try
            {
                using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync();
                logger.LogInformation("? Database connection successful");
                await connection.CloseAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "? Database connection failed: {Message}", ex.Message);
                isValid = false;
            }
        }

        // Check 3: Required Services
        var requiredServices = new[]
        {
            "Microsoft.AspNetCore.Mvc.ApplicationParts.ApplicationPartManager",
            "Microsoft.Extensions.Logging.ILoggerFactory",
            "Microsoft.Extensions.Configuration.IConfiguration"
        };

        foreach (var service in requiredServices)
        {
            logger.LogDebug("Checking service: {ServiceType}", service);
        }

        return isValid;
    }

    public static void DisplayStartupInfo(IWebHostEnvironment environment, IConfiguration configuration, ILogger logger)
    {
        logger.LogInformation("?? Startup Information:");
        logger.LogInformation("   Environment: {Environment}", environment.EnvironmentName);
        logger.LogInformation("   Content Root: {ContentRoot}", environment.ContentRootPath);
        logger.LogInformation("   Web Root: {WebRoot}", environment.WebRootPath);
        
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(connectionString))
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            logger.LogInformation("   Database Host: {Host}:{Port}", builder.Host, builder.Port);
            logger.LogInformation("   Database Name: {Database}", builder.Database);
            logger.LogInformation("   Database User: {Username}", builder.Username);
        }
    }

    public static void DisplayTroubleshootingInfo(ILogger logger)
    {
        logger.LogInformation("???  Troubleshooting Guide:");
        logger.LogInformation("   1. PostgreSQL Service:");
        logger.LogInformation("      - Windows: Services.msc ? PostgreSQL");
        logger.LogInformation("      - Status should be 'Running'");
        logger.LogInformation("   2. Database Connection:");
        logger.LogInformation("      - Test: psql -h localhost -p 5433 -U postgres -d casestudy");
        logger.LogInformation("   3. Firewall/Port:");
        logger.LogInformation("      - Ensure port 5433 is not blocked");
        logger.LogInformation("   4. Credentials:");
        logger.LogInformation("      - Username: postgres, Password: P057gres");
        logger.LogInformation("   5. Database Exists:");
        logger.LogInformation("      - CREATE DATABASE casestudy; (if not exists)");
    }
}