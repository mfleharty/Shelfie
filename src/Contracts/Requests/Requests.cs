using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Requests;

public sealed record RegisterUserRequest(string Name, string Email, string ResidenceAddress);

public sealed record ChangeResidenceRequest(string ResidenceAddress);

public sealed record AddToolRequest(string Name, string Description, Category Category, string? PhotoUrl);

public sealed record PublishWindowRequest(DateOnly StartDate, DateOnly EndDate);

public sealed record RequestReservationRequest(DateOnly StartDate, DateOnly EndDate);

/// <summary>Sets the simulated date (demo clock). Provide exactly one of the two fields.</summary>
public sealed record SetDemoClockRequest(DateOnly? Date, int? AdvanceDays);

/// <summary>The current time as the API sees it, and whether it is simulated.</summary>
public sealed record DemoClockStatus(DateOnly Today, bool IsSimulated, int OffsetDays);

/// <summary>A Reservation on one of the caller's Tools, with the Tool and Borrower names for display.</summary>
public sealed record IncomingReservation(Reservation Reservation, string ToolName, string BorrowerName);
