namespace AppointmentBooking.Api.Infrastructure;

/// <summary>The requested record does not exist (404).</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>The request clashes with existing data, such as a double booking (409).</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>The request is well formed but breaks a business rule (422).</summary>
public class BusinessRuleException(string message) : Exception(message);
