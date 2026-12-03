namespace PatternPro.Core.Options;

/// <summary>Sample list history window — controlled only via UI, stored in <see cref="Persistence.Repositories.IAppSettingRepository"/>.</summary>
public static class SampleListOptions
{
    /// <summary>Key in app settings store when set from the Samples Show dropdown.</summary>
    public const string WindowMonthsKey = "sample_list_window_months";

    /// <summary>Months when nothing is saved yet (before first UI choice). Not read from appsettings.</summary>
    public const int DefaultWindowMonths = 6;
}