#nullable enable

using Microsoft.AspNetCore.Mvc;
using TilesGarden.Application.Services;
using TilesGarden.Application.Strategies;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;

namespace TilesGarden.Api.Controllers;

public sealed record LevelDto(int LevelNumber, string ExpandedExpression, int ExpectedXSquared, int ExpectedX, int ExpectedUnits);

[ApiController]
[Route("api/levels")]
public sealed class LevelsController : ControllerBase
{
    private readonly LevelStrategyResolver _strategyResolver;

    public LevelsController(LevelStrategyResolver strategyResolver)
    {
        _strategyResolver = strategyResolver;
    }

    [HttpGet("story/{levelNumber:int}")]
    public ActionResult<LevelDto> GetStoryLevel(int levelNumber)
    {
        AlgebraLevelModel level = _strategyResolver.Resolve(DomainGameMode.Story).GenerateLevel(levelNumber);
        return Ok(ToDto(level));
    }

    [HttpGet("endless/{levelNumber:int}")]
    public ActionResult<LevelDto> GetEndlessLevel(int levelNumber)
    {
        AlgebraLevelModel level = _strategyResolver.Resolve(DomainGameMode.Endless).GenerateLevel(levelNumber);
        return Ok(ToDto(level));
    }

    private static LevelDto ToDto(AlgebraLevelModel level) =>
        new(level.LevelNumber, PolynomialFormatter.FormatExpanded(level),
            level.ExpectedXSquared, level.ExpectedX, level.ExpectedUnits);
}
