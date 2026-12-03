
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using ScoutManagement.Application.Common.Results;
using ScoutManagement.Application.Activities.DTOs;
using ScoutManagement.Application.Activities.Interfaces;
using ScoutManagement.Application.Sessions.DTOs;
using ScoutManagement.Application.Sessions.Interfaces;
using ScoutManagement.Application.Stages.Interfaces;
using ScoutManagement.Domain.Entities;
using ScoutManagement.Web.Extensions;
using ScoutManagement.Web.Models.Common;
using ScoutManagement.Web.Models.Sessions;

namespace ScoutManagement.Web.Controllers;

public sealed class SessionsController : Controller
{
    private readonly ISessionService _sessionService;
    private readonly IStageService _stageService;
    private readonly IStringLocalizer<SharedResource> _localizer;
    private readonly ILogger<SessionsController> _logger;
    private readonly ISessionAttendanceService _sessionAttendanceService;
    private readonly IActivityService _activityService;
    private readonly ISessionActivityService _sessionActivityService;

    public SessionsController(
        ISessionService sessionService,
        IStageService stageService,
        ISessionAttendanceService sessionAttendanceService,
        IActivityService activityService,
        ISessionActivityService sessionActivityService,
        IStringLocalizer<SharedResource> localizer,
        ILogger<SessionsController> logger)
    {
        _sessionService = sessionService;
        _stageService = stageService;
        _sessionAttendanceService = sessionAttendanceService;
        _activityService = activityService;
        _sessionActivityService = sessionActivityService;
        _localizer = localizer;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        Guid? stageId,
        SessionStatus? status,
        CancellationToken cancellationToken)
    {
        var stagesResult = await _stageService.GetAllAsync(
            cancellationToken);

        if (!stagesResult.IsSuccess || stagesResult.Value is null)
        {
            _logger.LogError(
                "Failed to retrieve sectors for sessions page.");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                _localizer["OperationFailed"].Value);
        }

        var sessionsResult = await _sessionService.GetAllAsync(
            stageId,
            status,
            cancellationToken);

        if (!sessionsResult.IsSuccess || sessionsResult.Value is null)
        {
            _logger.LogError(
                "Failed to retrieve sessions. Error: {Error}",
                sessionsResult.Message);

            ModelState.AddModelError(
                string.Empty,
                _localizer["OperationFailed"].Value);
        }

        ViewBag.Stages = stagesResult.Value;
        ViewBag.StageId = stageId;
        ViewBag.Status = status;

        return View(
            sessionsResult.Value ?? Array.Empty<SessionDto>());
    }


    [HttpGet]
    public async Task<IActionResult> Details(
    Guid id,
    CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest();

        var result = await _sessionService.GetByIdAsync(
            id,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
            return HandleFailure(result.Error);

        var attendanceResult = await _sessionAttendanceService.GetSessionRosterAsync(
            id,
            cancellationToken);

        if (!attendanceResult.IsSuccess || attendanceResult.Value is null)
            return HandleFailure(attendanceResult.Error);

        ViewBag.AttendanceRoster = attendanceResult.Value;

        var activitiesResult = await _activityService.GetAllAsync(
            true,
            cancellationToken);

        if (!activitiesResult.IsSuccess || activitiesResult.Value is null)
            return HandleFailure(activitiesResult.Error);

        var sessionActivitiesResult = await _sessionActivityService.GetBySessionAsync(
            id,
            cancellationToken);

        if (!sessionActivitiesResult.IsSuccess || sessionActivitiesResult.Value is null)
            return HandleFailure(sessionActivitiesResult.Error);

        ViewBag.ActiveActivities = activitiesResult.Value;
        ViewBag.SessionActivities = sessionActivitiesResult.Value;

        var referenceTime = result.Value.CompletedAt ?? DateTime.Now;

        ViewBag.SessionElapsedSeconds = (long)Math.Max(
            0,
            Math.Floor((referenceTime - result.Value.StartedAt).TotalSeconds));

        return View(result.Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(
        OpenSessionRequest request,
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

        if (request.StageId == Guid.Empty)
        {
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Message = _localizer["Sessions.SectorRequired"].Value
            });
        }

        var result = await _sessionService.OpenAsync(
            request.StageId.Value,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["Sessions.Opened"].Value,
            Data = new
            {
                id = result.Value
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest();

        var result = await _sessionService.CompleteAsync(
            id,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["Sessions.Completed"].Value
        });
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordActivity(
        Guid id,
        Guid childId,
        Guid activityId,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty || childId == Guid.Empty || activityId == Guid.Empty)
        {
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Message = _localizer["OperationFailed"].Value
            });
        }

        var result = await _sessionActivityService.RecordAsync(
            id,
            childId,
            activityId,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["SessionActivities.Recorded"].Value,
            Data = result.Value
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveActivity(
        Guid id,
        Guid recordId,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty || recordId == Guid.Empty)
        {
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Message = _localizer["OperationFailed"].Value
            });
        }

        var result = await _sessionActivityService.RemoveAsync(
            id,
            recordId,
            cancellationToken);

        if (!result.IsSuccess)
            return HandleFailure(result.Error);

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer["SessionActivities.Removed"].Value
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAttendance(
    Guid id,
    Guid childId,
    bool isPresent,
    CancellationToken cancellationToken)
    {
        if (id == Guid.Empty || childId == Guid.Empty)
            return BadRequest(new AjaxResponse
            {
                IsSuccess = false,
                Message = _localizer["OperationFailed"].Value
            });

        var result = await _sessionAttendanceService.SetAttendanceAsync(
            id,
            childId,
            isPresent,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            if (!isPresent && result.Error == ResultError.Conflict)
            {
                return StatusCode(StatusCodes.Status409Conflict, new AjaxResponse
                {
                    IsSuccess = false,
                    Message = _localizer["Attendance.RemoveActivitiesFirst"].Value
                });
            }

            return HandleFailure(result.Error);
        }

        return Ok(new AjaxResponse
        {
            IsSuccess = true,
            Message = _localizer[
                isPresent
                    ? "Attendance.MarkedPresent"
                    : "Attendance.MarkedAbsent"
            ].Value,
            Data = result.Value
        });
    }
    private IActionResult HandleFailure(ResultError error)
    {
        var (statusCode, message) = error switch
        {
            ResultError.NotFound =>
                (StatusCodes.Status404NotFound,
                    _localizer["Sessions.NotFound"].Value),

            ResultError.Validation =>
                (StatusCodes.Status400BadRequest,
                    _localizer["OperationFailed"].Value),

            ResultError.Conflict =>
                (StatusCodes.Status409Conflict,
                    _localizer["Sessions.Conflict"].Value),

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
