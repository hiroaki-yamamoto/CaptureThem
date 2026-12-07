using System.Collections.Generic;

namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Provides access to Biotech activation state, work type definitions, and mechanoid definition catalogs.
/// Segregated from pawn-instance work management to adhere to the Interface Segregation Principle.
/// </summary>
/// <typeparam name="TDef">The definition type representing races or things (e.g., RimWorld <c>ThingDef</c>).</typeparam>
/// <typeparam name="TWorkType">The work type definition type (e.g., RimWorld <c>WorkTypeDef</c>).</typeparam>
public interface IMechanoidDefCatalog<TDef, TWorkType>
    where TDef : class
    where TWorkType : class
{
    /// <summary>
    /// Gets a value indicating whether RimWorld Biotech is currently active.
    /// </summary>
    bool IsBiotechActive { get; }

    /// <summary>
    /// Gets the Capture work type definition, or <c>null</c> if unavailable.
    /// </summary>
    TWorkType? CaptureWorkType { get; }

    /// <summary>
    /// Gets the Hauling work type definition, or <c>null</c> if unavailable.
    /// </summary>
    TWorkType? HaulingWorkType { get; }

    /// <summary>
    /// Gets the Doctor/Medical work type definition, or <c>null</c> if unavailable.
    /// </summary>
    TWorkType? DoctorWorkType { get; }

    /// <summary>
    /// Enumerates all loaded definitions to evaluate for mechanoid capture eligibility.
    /// </summary>
    /// <returns>An enumerable sequence of definitions.</returns>
    IEnumerable<TDef> GetAllDefs();

    /// <summary>
    /// Determines whether the specified definition represents a mechanoid.
    /// </summary>
    /// <param name="def">The definition to inspect.</param>
    /// <returns><c>true</c> if <paramref name="def"/> represents a mechanoid; otherwise, <c>false</c>.</returns>
    bool IsMechanoidDef(TDef def);

    /// <summary>
    /// Retrieves the mutable list of enabled work types for a mechanoid definition.
    /// </summary>
    /// <param name="def">The mechanoid definition.</param>
    /// <returns>The mutable list of enabled work types, or <c>null</c> if unavailable.</returns>
    IList<TWorkType>? GetEnabledWorkTypes(TDef def);
}
