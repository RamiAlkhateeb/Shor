using System.Security.Claims;
using GlobalConnect.API.Controllers;
using GlobalConnect.Application.Modules.Appointments.DTOs;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace GlobalConnect.UnitTests.Services;

public class AppointmentsControllerTests
{
    private readonly Mock<IAppointmentService> _appointments = new();
    private readonly AppointmentsController _controller;

    public AppointmentsControllerTests()
    {
        _controller = new AppointmentsController(_appointments.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "17"), new Claim(ClaimTypes.Role, "Patient")], "test"))
                }
            }
        };
    }

    [Fact]
    public async Task Create_UsesTheAuthenticatedPatient()
    {
        var request = new CreateAppointmentDto { AvailabilitySlotId = 8 };
        var expected = new AppointmentSummaryDto { Id = 4, PatientId = 17 };
        _appointments.Setup(s => s.CreateAppointmentAsync(17, request)).ReturnsAsync(expected);

        var result = await _controller.Create(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        _appointments.Verify(s => s.CreateAppointmentAsync(17, request), Times.Once);
    }

    [Fact]
    public async Task SubmitPayment_UsesTheAuthenticatedPatient()
    {
        var result = await _controller.SubmitPayment(12);

        Assert.IsType<NoContentResult>(result);
        _appointments.Verify(s => s.MarkPaymentSubmittedAsync(17, 12), Times.Once);
    }
}
