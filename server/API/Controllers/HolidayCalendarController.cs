using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HolidayCalendarController(
    HolidayCalendarService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SharedHolidayCalendarDto>> GetCalendar(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate)
    {
        return Ok(await service.GetCalendarAsync(
            startDate,
            endDate));
    }
}