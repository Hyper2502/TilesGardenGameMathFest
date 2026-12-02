#nullable enable

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using TilesGarden.Api.Middleware;
using TilesGarden.Infrastructure.DependencyInjection;
using TilesGarden.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string connString = builder.Configuration["ConnectionStrings:TilesGarden"] ?? "Data Source=tiles_garden.db";

builder.Services.AddTilesGardenCore(connString);
builder.Services.AddControllers();

WebApplication app = builder.Build();
EnsureDatabaseInitialized(app);

app.UseMiddleware<GlobalExceptionMiddleware>();
app.MapControllers();
app.Run();

static void EnsureDatabaseInitialized(WebApplication application)
{
    using IServiceScope scope = application.Services.CreateScope();
    TilesGardenDbContext db = scope.ServiceProvider.GetRequiredService<TilesGardenDbContext>();
    db.Database.EnsureCreated();
}

/// <summary>Partial entry point exposed for WebApplicationFactory integration tests.</summary>
public partial class Program { }
