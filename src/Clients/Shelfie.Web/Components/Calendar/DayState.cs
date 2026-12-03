namespace Shelfie.Web.Components.Calendar;

/// <summary>How one calendar day is drawn: CSS classes, whether it can be clicked, and a tooltip.</summary>
public sealed record DayState(string Css, bool Enabled, string? Title);
