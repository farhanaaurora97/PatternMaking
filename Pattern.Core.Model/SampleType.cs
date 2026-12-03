namespace Pattern.Core.Model;

public static class SampleType
{
    public const string Proto = "Proto";
    public const string Fit = "Fit";
    public const string Sms = "SMS";
    public const string Top = "TOP";

    public static readonly string[] All = [Proto, Fit, Sms, Top];

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && All.Contains(value, StringComparer.Ordinal);

    public static string Describe(string? value) => Normalize(value) switch
    {
        Proto => "First pattern / construction trial",
        Fit => "Fit validation before SMS",
        Sms => "Salesman sample for merchandising",
        Top => "Top of production reference",
        _ => "Sample request",
    };

    private static string Normalize(string? value) =>
        IsValid(value) ? value!.Trim() : Proto;
}