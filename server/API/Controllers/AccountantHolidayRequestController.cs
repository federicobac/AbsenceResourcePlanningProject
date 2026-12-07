using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;
using Service.RequestDtos;
using Service.Security;

namespace API.Controllers;

[ApiController]
[Route("api/HolidayRequest/review")]
[Authorize(Roles = UserRoles.Accountant)]
public class AccountantHolidayRequestController(
    HolidayRequestService service,
    HolidayCancellationService cancellationService) : ControllerBase
{
    [HttpGet("pending")]
    public ActionResult<List<HolidayRequestDto>> GetPendingRequests()
    {
        return Ok(service.GetPendingRequests());
    }

    [HttpPost("{requestId}/reject")]
    public ActionResult<HolidayRequestDto> RejectRequest(
        string requestId,
        RejectHolidayRequestRequestDto dto)
    {
        var accountantId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(service.RejectRequest(
            requestId,
            accountantId,
            dto));
    }
    
    [HttpGet("{requestId}/funding-preview")]
    public async Task<ActionResult<HolidayFundingPreviewDto>> GetFundingPreview(
        string requestId)
    {
        var accountantId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(await service.GetPendingRequestFundingAsync(
            requestId,
            accountantId));
    }
    
    [HttpPost("{requestId}/approve")]
    public async Task<ActionResult<HolidayRequestDto>> ApproveRequest(
        string requestId,
        ApproveHolidayRequestRequestDto dto)
    {
        var accountantId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(await service.ApproveRequestAsync(
            requestId,
            accountantId,
            dto));
    }
    
    [HttpGet("cancellations/pending")]
    public ActionResult<List<HolidayCancellationRequestDto>> GetPendingCancellations()
    {
        return Ok(cancellationService.GetPendingCancellations());
    }
    
    [HttpPost("cancellations/{cancellationId}/reject")]
    public ActionResult<HolidayCancellationRequestDto> RejectCancellation(
        string cancellationId,
        ReviewHolidayCancellationRequestDto dto)
    {
        var accountantId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(cancellationService.RejectCancellation(
            cancellationId,
            accountantId,
            dto));
    }
    
    [HttpPost("cancellations/{cancellationId}/approve")]
    public ActionResult<HolidayCancellationRequestDto> ApproveCancellation(
        string cancellationId,
        ReviewHolidayCancellationRequestDto dto)
    {
        var accountantId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(cancellationService.ApproveCancellation(
            cancellationId,
            accountantId,
            dto));
    }
}