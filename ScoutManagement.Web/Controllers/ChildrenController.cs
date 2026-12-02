using Microsoft.AspNetCore.Mvc;
using ScoutManagement.Application.Children.Interfaces;
using ScoutManagement.Application.Stages.Interfaces;

namespace ScoutManagement.Web.Controllers;

public sealed class ChildrenController : Controller
{
    private readonly IChildService _childService;
    private readonly IStageService _stageService;
    private readonly ILogger<ChildrenController> _logger;

    public ChildrenController(
        IChildService childService,
        IStageService stageService,
        ILogger<ChildrenController> logger)
    {
        _childService = childService;
        _stageService = stageService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        Guid stageId,
        string? search,
        CancellationToken cancellationToken)
    {
        if (stageId == Guid.Empty)
            return BadRequest();

        var stageResult = await _stageService.GetByIdAsync(
            stageId,
            cancellationToken);

        if (!stageResult.IsSuccess)
            return NotFound();

        ViewBag.StageId = stageId;
        ViewBag.StageName = stageResult.Value!.Name;
        ViewBag.Search = search;

        var childrenResult = await _childService.GetByStageAsync(
            stageId,
            search,
            cancellationToken);

        if (!childrenResult.IsSuccess)
        {
            _logger.LogWarning(
                "Failed to retrieve children for stage {StageId}. Error: {Error}",
                stageId,
                childrenResult.Message);

            ModelState.AddModelError(
                string.Empty,
                childrenResult.Message!);

            return View(
                Array.Empty<ScoutManagement.Application.Children.DTOs.ChildListItemDto>());
        }

        return View(childrenResult.Value);
    }
}