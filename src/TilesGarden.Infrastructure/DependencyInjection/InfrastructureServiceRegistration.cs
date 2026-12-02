#nullable enable

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TilesGarden.Application.Factories;
using TilesGarden.Application.Interfaces;
using TilesGarden.Application.Services;
using TilesGarden.Application.Strategies;
using TilesGarden.Infrastructure.ErrorHandling;
using TilesGarden.Infrastructure.Persistence;
using TilesGarden.Infrastructure.Security;

namespace TilesGarden.Infrastructure.DependencyInjection;

/// <summary>Registers Clean Architecture layers into .NET DI containers.</summary>
public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddTilesGardenCore(
        this IServiceCollection services,
        string sqliteConnectionString)
    {
        services.AddDbContext<TilesGardenDbContext>(opt => opt.UseSqlite(sqliteConnectionString));
        services.AddScoped<IProfileRepository, SqliteProfileRepository>();
        services.AddScoped<ProfileService>();

        services.AddSingleton<ITileFactory, AlgebraTileFactory>();
        services.AddSingleton<IGeometryValidationService, GeometryValidationService>();
        services.AddSingleton<ILevelGenerationStrategy, StoryLevelGenerationStrategy>();
        services.AddSingleton<ILevelGenerationStrategy, EndlessLevelGenerationStrategy>();
        services.AddSingleton<LevelStrategyResolver>();

        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IAdminAuthService, AdminAuthService>();
        services.AddSingleton<IGlobalExceptionHandler, GlobalExceptionHandler>();
        return services;
    }
}
