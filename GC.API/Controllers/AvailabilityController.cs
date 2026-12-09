using System.Security.Claims;
using GlobalConnect.Application.Modules.Appointments.DTOs;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using GlobalConnect.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GlobalConnect.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoles.Provider)]
[Route("api/availability")]
public class AvailabilityController(IAppointmentService appointments) : ControllerBase
{
    [HttpGet]
    public Task<List<AvailabilitySlotDto>> Mine() => appointments.GetProviderAvailabilityAsync(GetUserId());

    [HttpPost]
    public async Task<ActionResult<AvailabilitySlotDto>> Create(CreateAvailabilitySlotDto dto) =>
        Ok(await appointments.CreateAvailabilityAsync(GetUserId(), dto));

    [HttpDelete("{slotId:int}")]
    public async Task<IActionResult> Delete(int slotId)
    {
        await appointments.DeleteAvailabilityAsync(GetUserId(), slotId);
        return NoContent();
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
