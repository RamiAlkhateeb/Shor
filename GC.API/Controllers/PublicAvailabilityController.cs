using GlobalConnect.Application.Modules.Appointments.DTOs;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GlobalConnect.API.Controllers;

[ApiController]
[Route("api/public/provider/{providerId:int}/availability")]
public class PublicAvailabilityController(IAppointmentService appointments) : ControllerBase
{
    [HttpGet]
    public Task<List<AvailabilitySlotDto>> Get(int providerId) => appointments.GetPublicAvailabilityAsync(providerId);
}
