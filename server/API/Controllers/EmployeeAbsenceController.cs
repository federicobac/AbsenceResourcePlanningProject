using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;
using Service.RequestDtos;
using Service.Security;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Accountant)]
public class EmployeeAbsenceController(
    EmployeeAbsenceService service) : ControllerBase
{
    [HttpPost("user/{userId}")]
    public ActionResult<EmployeeAbsenceDto> RecordAbsence(
        string userId,
        CreateEmployeeAbsenceRequestDto dto)
    {
        var accountantId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (accountantId is null)
            return Unauthorized();

        return Ok(service.RecordAbsence(
            userId,
            accountantId,
            dto));
    }

    [HttpGet("user/{userId}")]
    public ActionResult<List<EmployeeAbsenceDto>>
        GetEmployeeAbsences(string userId)
    {
        return Ok(service.GetEmployeeAbsences(userId));
    }
}