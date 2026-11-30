using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;
using Service.RequestDtos;
using Service.Security;

namespace API.Controllers;

[ApiController]
[Route("api/HolidayTransfer/review")]
[Authorize(Roles = UserRoles.Accountant)]
public class AccountantHolidayTransferController(
    HolidayTransferService service) : ControllerBase
{
    [HttpGet("pending")]
    public ActionResult<List<HolidayTransferRequestDto>>
        GetPendingTransfers()
    {
        return Ok(service.GetPendingTransfers());
    }

    [HttpPost("{transferId}/reject")]
    public ActionResult<HolidayTransferRequestDto> RejectTransfer(
        string transferId,
        RejectHolidayTransferRequestDto dto)
    {
        var accountantId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(service.RejectTransfer(
            transferId,
            accountantId,
            dto));
    }

    [HttpPost("{transferId}/approve")]
    public ActionResult<HolidayTransferRequestDto> ApproveTransfer(
        string transferId,
        ApproveHolidayTransferRequestDto dto)
    {
        var accountantId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(service.ApproveTransfer(
            transferId,
            accountantId,
            dto));
    }
}