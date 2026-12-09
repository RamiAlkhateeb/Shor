using System.Security.Claims;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using GlobalConnect.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GlobalConnect.API.Controllers;

[ApiController]
[Route("api/calendar")]
public class CalendarController(IGoogleCalendarService calendar) : ControllerBase
{
    [HttpGet("connection")]
    [Authorize(Roles = UserRoles.Provider)]
    public Task<object> Connection() => GetConnectionAsync();

    [HttpPost("connect")]
    [Authorize(Roles = UserRoles.Provider)]
    public ActionResult<string> Connect() => Ok(calendar.GetAuthorizationUrl(GetUserId()));

    [HttpGet("callback")]
    [AllowAnonymous]
    public async Task<IActionResult> Callback([FromQuery] string state, [FromQuery] string code, [FromQuery] string? error)
    {
        if (!string.IsNullOrWhiteSpace(error)) return BadRequest($"Google Calendar authorization failed: {error}");
        await calendar.HandleAuthorizationCallbackAsync(state, code);
        return Content("Google Calendar connected. You can close this window and return to GlobalConnect.", "text/html");
    }

    private async Task<object> GetConnectionAsync() => await calendar.GetConnectionStatusAsync(GetUserId());
    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
