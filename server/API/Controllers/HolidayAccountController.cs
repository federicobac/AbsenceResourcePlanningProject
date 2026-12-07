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
    AutomaticHolidayAccrualService automaticAccrualService,
    HolidayBalanceProjectionService projectionService) : ControllerBase
{
    [HttpGet("me")]
    public ActionResult<List<HolidayAccountDto>> GetMyAccounts()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        
        automaticAccrualService.EnsureEmployee(userId);
        
        return Ok(service.GetAccounts(userId));
    }

    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.Accountant)]
    [HttpGet("user/{userId}")]
    public List<HolidayAccountDto> GetEmployeeAccounts(string userId)
    {
        automaticAccrualService.EnsureEmployee(userId);
        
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

    [Authorize(Roles = UserRoles.Employee)]
    [HttpGet("overview/me")]
    public ActionResult<HolidayBalanceOverviewDto> GetMyOverview(
        [FromQuery] DateOnly? projectionDate = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Unauthorized();
        
        automaticAccrualService.EnsureEmployee(userId);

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
        automaticAccrualService.EnsureEmployee(userId);
        
        return Ok(projectionService.GetOverview(
            userId,
            projectionDate));
    }
}