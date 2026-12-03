
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using ScoutManagement.Application.Children.DTOs;
using ScoutManagement.Application.Children.Interfaces;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Stages.Interfaces;
using ScoutManagement.Web;
using ScoutManagement.Web.Extensions;
using ScoutManagement.Web.Models.Common;
using CreateChildWebRequest = ScoutManagement.Web.Models.Children.CreateChildRequest;
using UpdateChildWebRequest = ScoutManagement.Web.Models.Children.UpdateChildRequest;

namespace ScoutManagement.Web.Controllers;

public sealed class ChildrenController : Controller
{
    private readonly IChildService _childService;
    private readonly IStageService _stageService;
    private readonly IStringLocalizer<SharedResource> _localizer;
    private readonly ILogger<ChildrenController> _logger;

    public ChildrenController(
        IChildService childService,
        IStageService stageService,
        IStringLocalizer<SharedResource> localizer,
        ILogger<ChildrenController> logger)
    {
        _childService = childService;
        _stageService = stageService;
        _localizer = localizer;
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

        if (!stageResult.IsSuccess || stageResult.Value is null)
            return NotFound(_localizer["SectorNotFound"].Value);

        ViewBag.StageId = stageId;
        ViewBag.StageName = stageResult.Value.Name;
        ViewBag.Search = search;

        var childrenResult = await _childService.GetByStageAsync(
            stageId,
            search,
            cancellationToken);

        if (!childrenResult.IsSuccess || childrenResult.Value is null)
        {
            _logger.LogError(
                "Failed to retrieve children for stage {StageId}. Error: {Error}",
                stageId,
                childrenResult.Message);

            ModelState.AddModelError(
                string.Empty,
                _localizer["OperationFailed"].Value);

            return View(
                Array.Empty<ChildListItemDto>());
        }

        return View(childrenResult.Value);
    }

    [HttpGet]
    public async Task<IActionResult> Profile(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest();

        var childResult = await _childService.GetDetailsAsync(
            id,
            cancellationToken);

        if (!childResult.IsSuccess || childResult.Value is null)
            return NotFound(_localizer["Children.NotFound"].Value);

        var performance = await _childService.GetPerformanceAsync(
            id,
            cancellationToken);

        if (performance is null)
            return NotFound(_localizer["Children.NotFound"].Value);

        var sessionHistory = await _childService.GetSessionHistoryAsync(
            id,
            cancellationToken);

        var pointHistory = await _childService.GetPointHistoryAsync(
            id,
            cancellationToken);

        var model = new ScoutManagement.Web.Models.Children.ChildProfileViewModel(
            childResult.Value,
            performance,
            sessionHistory,
            pointHistory);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest();

        var result = await _childService.GetDetailsAsync(
            id,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Data = result.Value
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateChildWebRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Errors = ModelState.ToErrorDictionary(_localizer)
            });
        }

        var stageResult = await _stageService.GetByIdAsync(
            request.StageId,
            cancellationToken);

        if (!stageResult.IsSuccess || stageResult.Value is null)
        {
            return NotFound(new AjaxResponse
            {
                IsSuccess = false,
                Message = _localizer["Children.StageNotFound"].Value
            });
        }

        var appRequest = new ScoutManagement.Application.Children.DTOs.CreateChildRequest(
            request.Name,
            request.StageId,
            request.Address,
            request.SchoolStage,
            request.DateOfBirth,
            request.PersonalPhoneNumber,
            request.GuardianPhoneNumber,
            request.Notes);

        var result = await _childService.CreateAsync(
            appRequest,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["Children.Created"].Value,
            Data = result.Value
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateChildWebRequest request,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Errors = ModelState.ToErrorDictionary(_localizer)
            });
        }

        var stageResult = await _stageService.GetByIdAsync(
            request.StageId,
            cancellationToken);

        if (!stageResult.IsSuccess || stageResult.Value is null)
        {
            return NotFound(new AjaxResponse
            {
                IsSuccess = false,
                Message = _localizer["Children.StageNotFound"].Value
            });
        }

        var appRequest = new ScoutManagement.Application.Children.DTOs.UpdateChildRequest(
            request.Name,
            request.StageId,
            request.Address,
            request.SchoolStage,
            request.DateOfBirth,
            request.PersonalPhoneNumber,
            request.GuardianPhoneNumber,
            request.Notes);

        var result = await _childService.UpdateAsync(
            id,
            appRequest,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["Children.Updated"].Value,
            Data = result.Value
        });
    }

    private IActionResult HandleFailure(ResultError error)
    {
        var (statusCode, message) = error switch
        {
            ResultError.NotFound =>
                (StatusCodes.Status404NotFound,
                    _localizer["Children.NotFound"].Value),

            ResultError.Duplicate =>
                (StatusCodes.Status409Conflict,
                    _localizer["OperationFailed"].Value),

            ResultError.Validation =>
                (StatusCodes.Status400BadRequest,
                    _localizer["OperationFailed"].Value),

            ResultError.Conflict =>
                (StatusCodes.Status409Conflict,
                    _localizer["OperationFailed"].Value),

            _ =>
                (StatusCodes.Status500InternalServerError,
                    _localizer["OperationFailed"].Value)
        };

        return StatusCode(statusCode, new AjaxResponse
        {
            IsSuccess = false,
            Message = message
        });
    }
}
