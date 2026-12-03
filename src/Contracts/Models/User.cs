namespace Shelfie.Contracts.Models;

/// <summary>A registered person. Owner and Borrower are roles, not account types.</summary>
public sealed record User(
    Guid Id,
    string Name,
    string Email,
    string ResidenceAddress,
    GeoLocation ResidenceLocation);
