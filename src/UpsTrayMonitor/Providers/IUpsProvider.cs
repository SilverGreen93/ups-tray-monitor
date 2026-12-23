namespace UpSTrayMonitor.Providers;

/// <summary>
/// A source of UPS telemetry. Implementations must never throw:
/// return <c>null</c> when no usable data is available.
/// </summary>
public interface IUpsProvider
{
    /// <summary>Short name used in UI / diagnostics (e.g. "HID").</summary>
    string Name { get; }

    /// <summary>
    /// Try to read the current UPS state.
    /// Returns <c>null</c> if this source has nothing useful to report.
    /// </summary>
    UpsState? TryGetSample();
}

/// <summary>
/// Implemented by sources that can explain why they have no data, so the UI can
/// say "another program owns the interface" instead of leaving a blank field.
/// </summary>
public interface IUpsNoticeProvider
{
    /// <summary>A short one-line reason, or <c>null</c> when there is nothing to report.</summary>
    string? Notice { get; }
}
