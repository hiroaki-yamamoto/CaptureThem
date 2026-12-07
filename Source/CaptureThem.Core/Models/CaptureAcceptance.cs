namespace CaptureThem.Core.Models;

/// <summary>
/// Represents the outcome of a capture designation eligibility check independent of RimWorld UI types.
/// </summary>
/// <param name="Accepted"><c>true</c> if designation is allowed; otherwise, <c>false</c>.</param>
/// <param name="ReasonKey">Optional localization key describing why designation was rejected.</param>
public readonly record struct CaptureAcceptance(bool Accepted, string? ReasonKey = null)
{
    /// <summary>
    /// Creates an accepted result.
    /// </summary>
    /// <returns>A <see cref="CaptureAcceptance"/> representing acceptance.</returns>
    public static CaptureAcceptance Accept() => new(true);

    /// <summary>
    /// Creates a rejected result with an optional localization reason key.
    /// </summary>
    /// <param name="reasonKey">Optional localization key describing why designation was rejected.</param>
    /// <returns>A <see cref="CaptureAcceptance"/> representing rejection.</returns>
    public static CaptureAcceptance Reject(string? reasonKey = null) => new(false, reasonKey);
}
