namespace Shelfie.Contracts.Exceptions;

/// <summary>Base type for expected, user-facing failures. The API maps each subtype to an HTTP status.</summary>
public abstract class ShelfieException(string message) : Exception(message);

/// <summary>The requested User, Tool, Window or Reservation does not exist.</summary>
public sealed class NotFoundException(string message) : ShelfieException(message);

/// <summary>The caller is not allowed to act on the target, for example not its Owner.</summary>
public sealed class ForbiddenException(string message) : ShelfieException(message);

/// <summary>The request breaks a domain rule, for example overlapping Windows or a Tool outside the Radius.</summary>
public sealed class RuleViolationException(string message) : ShelfieException(message);
