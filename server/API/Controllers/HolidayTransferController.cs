using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;
using Service.RequestDtos;
using Service.Security;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Employee)]
public class HolidayTransferController(
    HolidayTransferService service) : ControllerBase
{
    [HttpGet("preview/{sourceAccountId}")]
    public ActionResult<HolidayTransferPreviewDto> PreviewTransfer(
        string sourceAccountId)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();

        return Ok(service.PreviewTransfer(
            userId,
            sourceAccountId));
    }

    [HttpPost("submit")]
    public ActionResult<HolidayTransferRequestDto> SubmitTransfer(
        CreateHolidayTransferRequestRequestDto dto)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();

        return Ok(service.CreateTransferRequest(
            userId,
            dto));
    }

    [HttpGet("me")]
    public ActionResult<List<HolidayTransferRequestDto>> GetMyTransfers()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();

        return Ok(service.GetMyTransfers(userId));
    }
}