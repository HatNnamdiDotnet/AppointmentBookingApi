using AppointmentBooking.Api.Data;
using AppointmentBooking.Api.Dtos;
using AppointmentBooking.Api.Infrastructure;
using AppointmentBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Api.Services;

public class AppointmentService(AppDbContext db, TimeProvider time) : IAppointmentService
{
    public async Task<PagedResult<AppointmentResponse>> ListAsync(
        AppointmentStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Appointments.AsNoTracking();
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(a => a.StartsAtUtc).ThenBy(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<AppointmentResponse>(items.Select(Map).ToList(), page, pageSize, total);
    }

    public async Task<AppointmentResponse> GetAsync(int id, CancellationToken ct = default)
        => Map(await FindAsync(id, ct));

    public async Task<AppointmentResponse> CreateAsync(CreateAppointmentRequest request, CancellationToken ct = default)
    {
        EnsureUtcAndInFuture(request.StartsAtUtc);

        var serviceType = request.ServiceType.Trim();
        var start = request.StartsAtUtc;
        var end = start.AddMinutes(request.DurationMinutes);

        await EnsureNoClashAsync(serviceType, start, end, ignoreId: null, ct);

        var entity = new Appointment
        {
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = request.CustomerEmail.Trim(),
            ServiceType = serviceType,
            StartsAtUtc = start,
            EndsAtUtc = end,
            DurationMinutes = request.DurationMinutes,
            Status = AppointmentStatus.Booked,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime
        };

        db.Appointments.Add(entity);
        await db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<AppointmentResponse> RescheduleAsync(int id, DateTime newStartUtc, CancellationToken ct = default)
    {
        var entity = await FindAsync(id, ct);

        if (entity.Status != AppointmentStatus.Booked)
            throw new BusinessRuleException("Only booked appointments can be rescheduled.");

        EnsureUtcAndInFuture(newStartUtc);

        var newEnd = newStartUtc.AddMinutes(entity.DurationMinutes);
        await EnsureNoClashAsync(entity.ServiceType, newStartUtc, newEnd, ignoreId: entity.Id, ct);

        entity.StartsAtUtc = newStartUtc;
        entity.EndsAtUtc = newEnd;
        await db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<AppointmentResponse> CancelAsync(int id, CancellationToken ct = default)
    {
        var entity = await FindAsync(id, ct);

        // Idempotent: cancelling twice is not an error.
        if (entity.Status != AppointmentStatus.Cancelled)
        {
            entity.Status = AppointmentStatus.Cancelled;
            await db.SaveChangesAsync(ct);
        }

        return Map(entity);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await FindAsync(id, ct);
        db.Appointments.Remove(entity);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Appointment> FindAsync(int id, CancellationToken ct)
        => await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct)
           ?? throw new NotFoundException($"Appointment {id} was not found.");

    private void EnsureUtcAndInFuture(DateTime startUtc)
    {
        if (startUtc.Kind != DateTimeKind.Utc)
            throw new BusinessRuleException("Start time must be in UTC (ISO 8601 ending with Z).");

        if (startUtc <= time.GetUtcNow().UtcDateTime)
            throw new BusinessRuleException("Start time must be in the future.");
    }

    private async Task EnsureNoClashAsync(string serviceType, DateTime start, DateTime end, int? ignoreId, CancellationToken ct)
    {
        var clash = await db.Appointments.AnyAsync(a =>
            a.ServiceType == serviceType &&
            a.Status == AppointmentStatus.Booked &&
            (ignoreId == null || a.Id != ignoreId) &&
            a.StartsAtUtc < end &&
            a.EndsAtUtc > start, ct);

        if (clash)
            throw new ConflictException($"'{serviceType}' is already booked for that time slot.");
    }

    private static AppointmentResponse Map(Appointment a) => new(
        a.Id, a.CustomerName, a.CustomerEmail, a.ServiceType,
        a.StartsAtUtc, a.EndsAtUtc, a.DurationMinutes,
        a.Status.ToString(), a.CreatedAtUtc);
}
