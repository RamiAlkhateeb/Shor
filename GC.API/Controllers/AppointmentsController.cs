using System.Security.Claims;
using GlobalConnect.Application.Modules.Appointments.DTOs;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using GlobalConnect.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GlobalConnect.API.Controllers;

[ApiController]
[Authorize]
[Route("api/appointments")]
public class AppointmentsController(IAppointmentService appointments) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = UserRoles.Patient)]
    public async Task<ActionResult<AppointmentSummaryDto>> Create(CreateAppointmentDto dto) =>
        Ok(await appointments.CreateAppointmentAsync(GetUserId(), dto));

    [HttpPost("{appointmentId:int}/payment-submitted")]
    [Authorize(Roles = UserRoles.Patient)]
    public async Task<IActionResult> SubmitPayment(int appointmentId)
    {
        await appointments.MarkPaymentSubmittedAsync(GetUserId(), appointmentId);
        return NoContent();
    }

    [HttpGet("mine")]
    [Authorize(Roles = UserRoles.Patient)]
    public Task<List<AppointmentSummaryDto>> PatientSchedule() => appointments.GetPatientScheduleAsync(GetUserId());

    [HttpGet("doctor")]
    [Authorize(Roles = UserRoles.Provider)]
    public Task<List<AppointmentSummaryDto>> ProviderSchedule() => appointments.GetProviderScheduleAsync(GetUserId());

    [HttpPost("{appointmentId:int}/decision")]
    [Authorize(Roles = UserRoles.Provider)]
    public async Task<IActionResult> Decide(int appointmentId, AppointmentDecisionDto dto)
    {
        await appointments.DecidePaymentAsync(GetUserId(), appointmentId, dto.ConfirmPayment);
        return NoContent();
    }

    [HttpPost("{appointmentId:int}/retry-calendar")]
    [Authorize(Roles = UserRoles.Provider)]
    public async Task<IActionResult> RetryCalendar(int appointmentId)
    {
        await appointments.RetryCalendarAsync(GetUserId(), appointmentId);
        return NoContent();
    }

    [HttpDelete("{appointmentId:int}")]
    public async Task<IActionResult> Cancel(int appointmentId)
    {
        await appointments.CancelPendingAppointmentAsync(GetUserId(), appointmentId);
        return NoContent();
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
