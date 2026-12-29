using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Data;

internal sealed class UserEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string ResidenceAddress { get; set; } = "";
    public double ResidenceLatitude { get; set; }
    public double ResidenceLongitude { get; set; }

    public User ToModel() => new(Id, Name, Email, ResidenceAddress, new GeoLocation(ResidenceLatitude, ResidenceLongitude));

    public static UserEntity FromModel(User u) => new()
    {
        Id = u.Id,
        Name = u.Name,
        Email = u.Email,
        ResidenceAddress = u.ResidenceAddress,
        ResidenceLatitude = u.ResidenceLocation.Latitude,
        ResidenceLongitude = u.ResidenceLocation.Longitude,
    };
}

internal sealed class ToolEntity
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Category Category { get; set; }
    public string? PhotoUrl { get; set; }

    // Kept, not deleted, so past Reservations still point at a real row.
    public bool IsRemoved { get; set; }

    public Tool ToModel() => new(Id, OwnerId, Name, Description, Category, PhotoUrl);

    public static ToolEntity FromModel(Tool t) => new()
    {
        Id = t.Id,
        OwnerId = t.OwnerId,
        Name = t.Name,
        Description = t.Description,
        Category = t.Category,
        PhotoUrl = t.PhotoUrl,
    };
}

internal sealed class AvailabilityWindowEntity
{
    public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public AvailabilityWindow ToModel() => new(Id, ToolId, StartDate, EndDate);

    public static AvailabilityWindowEntity FromModel(AvailabilityWindow w) => new()
    {
        Id = w.Id,
        ToolId = w.ToolId,
        StartDate = w.StartDate,
        EndDate = w.EndDate,
    };
}

internal sealed class ReservationEntity
{
    public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    public Guid BorrowerId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ReservationStatus Status { get; set; }

    public Reservation ToModel() => new(Id, ToolId, BorrowerId, StartDate, EndDate, Status);

    public static ReservationEntity FromModel(Reservation r) => new()
    {
        Id = r.Id,
        ToolId = r.ToolId,
        BorrowerId = r.BorrowerId,
        StartDate = r.StartDate,
        EndDate = r.EndDate,
        Status = r.Status,
    };
}

internal sealed class ToolPhotoEntity
{
    public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    public string ContentType { get; set; } = "";
    public bool IsThumbnail { get; set; }
    public DateTimeOffset UploadedAt { get; set; }
    public byte[] Content { get; set; } = [];

    // No ToModel: ToolPhotoAccessor projects the details in the query, so reading them never loads Content.
    public static ToolPhotoEntity FromModel(ToolPhoto p, byte[] content) => new()
    {
        Id = p.Id,
        ToolId = p.ToolId,
        ContentType = p.ContentType,
        IsThumbnail = p.IsThumbnail,
        UploadedAt = p.UploadedAt,
        Content = content,
    };
}
