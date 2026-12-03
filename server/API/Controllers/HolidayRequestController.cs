using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;
using Service.RequestDtos;
using Service.Security;
using Service.Utils;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Employee)]
public class HolidayRequestController(
    HolidayRequestService service,
    HolidayBalanceProjectionService projectionService,
    HolidayCancellationService cancellationService) : ControllerBase
{
    [HttpPost("preview")]
    public async Task<ActionResult<HolidayDeductionPreviewDto>> PreviewRequest(CreateHolidayRequestRequestDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        
        return Ok( await service.PreviewRequestAsync(userId, dto));
    }

    [HttpGet("balance-preview/{accountType}/{date}")]
    public ActionResult<ProjectedHolidayBalanceDto> GetProjectedBalance(
        string accountType,
        DateOnly date)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        
        DanishDate.ValidateHolidayDate(date);

        return Ok(projectionService.GetProjectedBalance(
            userId,
            accountType,
            date));
    }

    [HttpPost("funding-preview")]
    public async Task<ActionResult<HolidayFundingPreviewDto>> PreviewFunding(CreateHolidayRequestRequestDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        
        return Ok(await service.PreviewFundingAsync(userId, dto));
    }

    [HttpPost("submit")]
    public async Task<ActionResult<HolidayRequestDto>> SubmitRequest(CreateHolidayRequestRequestDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        
        return Ok( await service.CreateRequestAsync(userId, dto));
    }
    
    [HttpGet("me")]
    public ActionResult<List<HolidayRequestDto>> GetMyRequests()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        
        return Ok(service.GetMyRequests(userId));
    }

    [HttpPost("{requestId}/cancellation")]
    public ActionResult<HolidayCancellationRequestDto> RequestCancellation(
        string requestId,
        CreateHolidayCancellationRequestRequestDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();

        return Ok(cancellationService.CreateCancellationRequest(
            userId,
            requestId,
            dto));
    }

    [HttpGet("cancellations/me")]
    public ActionResult<List<HolidayCancellationRequestDto>> GetMyCancellations()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();

        return Ok(cancellationService.GetMyCancellations(userId));
    }
}