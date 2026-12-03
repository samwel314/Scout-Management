
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using ScoutManagement.Application.Activities.Interfaces;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Web.Extensions;
using ScoutManagement.Web.Models.Activities;
using ScoutManagement.Web.Models.Common;

namespace ScoutManagement.Web.Controllers;

public sealed class ActivitiesController : Controller
{
    private readonly IActivityService _activityService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public ActivitiesController(
        IActivityService activityService,
        IStringLocalizer<SharedResource> localizer)
    {
        _activityService = activityService;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        bool? isActive,
        CancellationToken cancellationToken)
    {
        var result = await _activityService.GetAllAsync(
            isActive,
            cancellationToken);
        ViewBag.IsActive = isActive;
        if (!result.IsSuccess || result.Value is null)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                _localizer["OperationFailed"].Value);
        }

        return View(result.Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateActivityRequest request,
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

        var result = await _activityService.CreateAsync(
            request.Name,
            request.Points,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["ActivityCreated"].Value,
            Data = new
            {
                id = result.Value,
                name = request.Name.Trim(),
                points = request.Points,
                isActive = true
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateActivityRequest request,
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

        var result = await _activityService.UpdateAsync(
            id,
            request.Name,
            request.Points,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["ActivityUpdated"].Value,
            Data = new
            {
                id,
                name = request.Name.Trim(),
                points = request.Points
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var result = await _activityService.SetActiveAsync(
            id,
            isActive,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer[
                isActive ? "ActivityActivated" : "ActivityDeactivated"
            ].Value,
            Data = new
            {
                id,
                isActive
            }
        });
    }

    private IActionResult HandleFailure(ResultError error)
    {
        var (statusCode, message) = error switch
        {
            ResultError.NotFound =>
                (StatusCodes.Status404NotFound,
                    _localizer["ActivityNotFound"].Value),

            ResultError.Duplicate =>
                (StatusCodes.Status409Conflict,
                    _localizer["ActivityAlreadyExists"].Value),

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
