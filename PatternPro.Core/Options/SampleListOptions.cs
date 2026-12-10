namespace PatternPro.Core.Options;

/// <summary>Sample list shows requests from the last N months only (fixed for all users).</summary>
public static class SampleListOptions
{
    /// <summary>Legacy app-settings key (ignored; window is fixed at <see cref="DefaultWindowMonths"/>).</summary>
    public const string WindowMonthsKey = "sample_list_window_months";

    public const int DefaultWindowMonths = 6;
}