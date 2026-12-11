using AppointmentBooking.Api.Dtos;
using AppointmentBooking.Api.Models;

namespace AppointmentBooking.Api.Services;

public interface IAppointmentService
{
    Task<PagedResult<AppointmentResponse>> ListAsync(AppointmentStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<AppointmentResponse> GetAsync(int id, CancellationToken ct = default);
    Task<AppointmentResponse> CreateAsync(CreateAppointmentRequest request, CancellationToken ct = default);
    Task<AppointmentResponse> RescheduleAsync(int id, DateTime newStartUtc, CancellationToken ct = default);
    Task<AppointmentResponse> CancelAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
