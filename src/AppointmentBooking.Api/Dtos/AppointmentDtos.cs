using System.ComponentModel.DataAnnotations;

namespace AppointmentBooking.Api.Dtos;

/// <summary>Payload for booking a new appointment.</summary>
public class CreateAppointmentRequest
{
    [Required, StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>The resource being booked, for example "Consultation".</summary>
    [Required, StringLength(100)]
    public string ServiceType { get; set; } = string.Empty;

    /// <summary>Start time in UTC, ISO 8601 ending with Z, for example 2026-12-20T10:00:00Z.</summary>
    [Required]
    public DateTime StartsAtUtc { get; set; }

    [Range(15, 240)]
    public int DurationMinutes { get; set; } = 30;
}

/// <summary>Payload for moving an appointment to a new start time.</summary>
public class RescheduleRequest
{
    /// <summary>New start time in UTC, ISO 8601 ending with Z.</summary>
    [Required]
    public DateTime StartsAtUtc { get; set; }
}

public record AppointmentResponse(
    int Id,
    string CustomerName,
    string CustomerEmail,
    string ServiceType,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    int DurationMinutes,
    string Status,
    DateTime CreatedAtUtc);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
