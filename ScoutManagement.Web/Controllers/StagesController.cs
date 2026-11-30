using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Stages.DTOs;
using ScoutManagement.Application.Stages.Interfaces;
using ScoutManagement.Web.Extensions;
using ScoutManagement.Web.Models.Common;
using ScoutManagement.Web.Models.Stages;
using ScoutManagement.Web;

namespace ScoutManagement.Web.Controllers;

public sealed class StagesController : Controller
{
    private readonly IStageService _stageService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public StagesController(
        IStageService stageService,
        IStringLocalizer<SharedResource> localizer)
    {
        _stageService = stageService;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var result = await _stageService.GetAllAsync(cancellationToken);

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
        CreateStageRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Errors = ModelState.ToErrorDictionary()
            });
        }

        var result = await _stageService.CreateAsync(
            request.Name,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["SectorCreated"].Value,
            Data = new
            {
                id = result.Value,
                name = request.Name.Trim()
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateStageRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Errors = ModelState.ToErrorDictionary()
            });
        }

        var result = await _stageService.UpdateAsync(
            id,
            request.Name,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["SectorUpdated"].Value,
            Data = new
            {
                id,
                name = request.Name.Trim()
            }
        });
    }

    private IActionResult HandleFailure(ResultError error)
    {
        var (statusCode, message) = error switch
        {
            ResultError.NotFound =>
                (StatusCodes.Status404NotFound,
                    _localizer["SectorNotFound"].Value),

            ResultError.Duplicate =>
                (StatusCodes.Status409Conflict,
                    _localizer["SectorAlreadyExists"].Value),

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