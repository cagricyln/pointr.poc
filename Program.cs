using Microsoft.EntityFrameworkCore;
using pointr.poc.Data;
using pointr.poc.Services.Interfaces;
using pointr.poc.Services.Implementations;
using pointr.poc.Common.Middleware;
using pointr.poc.TestData;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Database Configuration with better error handling
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(connectionString))
    {
        throw new InvalidOperationException("DefaultConnection string is missing from configuration.");
    }

    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(30), errorCodesToAdd: null);
        npgsqlOptions.CommandTimeout(60);
        npgsqlOptions.MigrationsAssembly("pointr.poc");
    });

    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
        options.LogTo(Console.WriteLine, LogLevel.Information);
    }

    options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
});

builder.Services.AddMemoryCache(options =>
{
    options.SizeLimit = 1000;
});

builder.Services.AddScoped<IPageService, PageService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers(options =>
{
    options.SuppressAsyncSuffixInActionNames = false;
})
.ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problemDetails = new Microsoft.AspNetCore.Mvc.ValidationProblemDetails(context.ModelState)
        {
            Title = "Validation failed",
            Status = StatusCodes.Status400BadRequest,
            Detail = "Please correct the specified validation errors and try again.",
            Instance = context.HttpContext.Request.Path
        };

        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(problemDetails);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Pointr POC API",
        Version = "v1",
        Description = "RESTful API for page management with content versioning and publication workflows",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Development Team",
            Email = "dev@pointr.com"
        }
    });

    var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    options.UseInlineDefinitionsForEnums();
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("ApiCorsPolicy", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins("https://your-frontend-domain.com")
                  .AllowCredentials()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});

// Health checks with better error handling
try
{
    builder.Services.AddHealthChecks()
        .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!);
}
catch (Exception ex)
{
    Console.WriteLine($"??  Health check configuration failed: {ex.Message}");
}

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

if (builder.Environment.IsDevelopment())
{
    builder.Logging.AddDebug();
    builder.Logging.SetMinimumLevel(LogLevel.Information);
}
else
{
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
}

var app = builder.Build();

// Global exception handler
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseSecurityHeaders();
app.UseCors("ApiCorsPolicy");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Pointr POC API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "Pointr POC API Documentation";
        options.EnableDeepLinking();
        options.EnableValidator();
        options.EnableFilter();
        options.ShowExtensions();
    });

    // Safe database initialization for development
    await InitializeDatabaseAsync(app);
}

app.UseHttpsRedirection();
app.MapControllers();

// Health check endpoint with error handling
try
{
    app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";
            var response = new
            {
                status = report.Status.ToString(),
                checks = report.Entries.Select(entry => new
                {
                    name = entry.Key,
                    status = entry.Value.Status.ToString(),
                    exception = entry.Value.Exception?.Message,
                    duration = entry.Value.Duration.ToString()
                }),
                timestamp = DateTime.UtcNow
            };
            await context.Response.WriteAsJsonAsync(response);
        }
    });
}
catch (Exception ex)
{
    Console.WriteLine($"??  Health check endpoint setup failed: {ex.Message}");
}

Console.WriteLine("?? Application starting...");
Console.WriteLine($"?? Environment: {app.Environment.EnvironmentName}");
Console.WriteLine("?? Available endpoints:");
Console.WriteLine("   • Swagger UI: https://localhost:7280/swagger");
Console.WriteLine("   • Health Check: https://localhost:7280/health");

app.Run();

// Separate method for database initialization
static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    try
    {
        logger.LogInformation("?? Starting database initialization...");
        
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        // Test database connection
        logger.LogInformation("?? Testing database connection...");
        var canConnect = await context.Database.CanConnectAsync();
        if (!canConnect)
        {
            logger.LogWarning("??  Cannot connect to database. Migration may fail.");
        }

        // Apply migrations
        logger.LogInformation("?? Applying database migrations...");
        var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
        if (pendingMigrations.Any())
        {
            logger.LogInformation("?? Found {Count} pending migrations: {Migrations}", 
                pendingMigrations.Count(), string.Join(", ", pendingMigrations));
            await context.Database.MigrateAsync();
            logger.LogInformation("? Database migrations applied successfully");
        }
        else
        {
            logger.LogInformation("??  No pending migrations found");
        }

        // Seed test data
        logger.LogInformation("?? Starting database seeding...");
        await DatabaseSeederSafe.SeedTestDataSafeAsync(context);
        
        logger.LogInformation("?? Database initialization completed successfully!");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "? Database initialization failed");
        Console.WriteLine($"\n? Database Error: {ex.Message}");
        
        if (ex.InnerException != null)
        {
            Console.WriteLine($"   ?? Details: {ex.InnerException.Message}");
        }

        Console.WriteLine("\n?? Troubleshooting tips:");
        Console.WriteLine("   1. Check PostgreSQL service is running");
        Console.WriteLine("   2. Verify connection string in appsettings.json");
        Console.WriteLine("   3. Ensure database 'casestudy' exists");
        Console.WriteLine("   4. Verify credentials: postgres/P057gres");
        Console.WriteLine("   5. Check if port 5433 is correct");
    }
}

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder builder)
    {
        return builder.Use(async (context, next) =>
        {
            context.Response.Headers.Remove("Server");

            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

            await next();
        });
    }
}
