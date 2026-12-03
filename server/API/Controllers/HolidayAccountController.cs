using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;
using Service.RequestDtos;
using Service.Security;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HolidayAccountController(
    HolidayAccountService service,
    HolidayDeductionService deductionService,
    HolidayAccrualService accrualService,
    HolidayBalanceProjectionService projectionService) : ControllerBase
{
    [HttpGet("me")]
    public ActionResult<List<HolidayAccountDto>> GetMyAccounts()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        return Ok(service.GetAccounts(userId));
    }

    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    [HttpGet("user/{userId}")]
    public List<HolidayAccountDto> GetEmployeeAccounts(string userId)
    {
        return service.GetAccounts(userId);
    }

    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    [HttpPost("deduction-preview/user/{userId}")]
    public async Task<ActionResult<HolidayDeductionPreviewDto>> PreviewDeduction(
        string userId,
        PreviewHolidayDeductionRequestDto dto)
    {
        return Ok(await deductionService.PreviewDeductionAsync(
            userId,
            dto.StartDate,
            dto.EndDate));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost("accrual/user/{userId}/{monthStart}")]
    public List<HolidayAccountEntryDto> PostMonthlyAccrual(
        string userId,
        DateOnly monthStart)
    {
        return accrualService.PostCompletedMonth(userId, monthStart);
    }

    [Authorize(Roles = UserRoles.Employee)]
    [HttpGet("overview/me")]
    public ActionResult<HolidayBalanceOverviewDto> GetMyOverview(
        [FromQuery] DateOnly? projectionDate = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();

        return Ok(projectionService.GetOverview(
            userId,
            projectionDate));
    }

    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    [HttpGet("overview/user/{userId}")]
    public ActionResult<HolidayBalanceOverviewDto> GetEmployeeOverview(
        string userId,
        [FromQuery] DateOnly? projectionDate = null)
    {
        return Ok(projectionService.GetOverview(
            userId,
            projectionDate));
    }
}