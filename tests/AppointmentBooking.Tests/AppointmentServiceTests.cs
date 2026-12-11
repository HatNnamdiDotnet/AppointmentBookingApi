using AppointmentBooking.Api.Data;
using AppointmentBooking.Api.Dtos;
using AppointmentBooking.Api.Infrastructure;
using AppointmentBooking.Api.Models;
using AppointmentBooking.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Tests;

public class AppointmentServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }

    private static AppointmentService CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppointmentService(new AppDbContext(options), new FixedTimeProvider(Now));
    }

    private static CreateAppointmentRequest Request(DateTime start, string service = "Consultation", int minutes = 30) => new()
    {
        CustomerName = "Ada Obi",
        CustomerEmail = "ada@example.com",
        ServiceType = service,
        StartsAtUtc = start,
        DurationMinutes = minutes
    };

    [Fact]
    public async Task Create_ValidRequest_ReturnsBookedAppointment()
    {
        var service = CreateService();

        var result = await service.CreateAsync(Request(Now.AddDays(1)));

        Assert.Equal("Booked", result.Status);
        Assert.Equal(Now.AddDays(1).AddMinutes(30), result.EndsAtUtc);
    }

    [Fact]
    public async Task Create_StartInThePast_Throws()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(Now.AddHours(-1))));
    }

    [Fact]
    public async Task Create_NonUtcTime_Throws()
    {
        var service = CreateService();
        var local = DateTime.SpecifyKind(Now.AddDays(1), DateTimeKind.Unspecified);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(local)));
    }

    [Fact]
    public async Task Create_OverlappingSlot_ThrowsConflict()
    {
        var service = CreateService();
        await service.CreateAsync(Request(Now.AddDays(1)));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(Request(Now.AddDays(1).AddMinutes(15))));
    }

    [Fact]
    public async Task Create_BackToBackSlots_AreAllowed()
    {
        var service = CreateService();
        await service.CreateAsync(Request(Now.AddDays(1)));

        var second = await service.CreateAsync(Request(Now.AddDays(1).AddMinutes(30)));

        Assert.Equal("Booked", second.Status);
    }

    [Fact]
    public async Task Cancel_FreesTheSlot_AndIsIdempotent()
    {
        var service = CreateService();
        var first = await service.CreateAsync(Request(Now.AddDays(1)));

        await service.CancelAsync(first.Id);
        var again = await service.CancelAsync(first.Id);
        var rebooked = await service.CreateAsync(Request(Now.AddDays(1)));

        Assert.Equal("Cancelled", again.Status);
        Assert.Equal("Booked", rebooked.Status);
    }

    [Fact]
    public async Task Reschedule_CancelledAppointment_Throws()
    {
        var service = CreateService();
        var created = await service.CreateAsync(Request(Now.AddDays(1)));
        await service.CancelAsync(created.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.RescheduleAsync(created.Id, Now.AddDays(2)));
    }

    [Fact]
    public async Task Get_UnknownId_ThrowsNotFound()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(999));
    }

    [Fact]
    public async Task List_PagesAndFiltersByStatus()
    {
        var service = CreateService();
        for (var i = 0; i < 5; i++)
            await service.CreateAsync(Request(Now.AddDays(1).AddHours(i)));
        await service.CancelAsync((await service.ListAsync(null, 1, 1)).Items[0].Id);

        var page = await service.ListAsync(AppointmentStatus.Booked, page: 1, pageSize: 2);

        Assert.Equal(4, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(2, page.TotalPages);
    }
}
