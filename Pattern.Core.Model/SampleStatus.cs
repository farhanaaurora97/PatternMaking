namespace Pattern.Core.Model;

/// <summary>End-to-end sample pipeline from request through fit to merchandising decision.</summary>
public static class SampleStatus
{
    public const string Pending = "Pending";
    public const string InDevelopment = "In Development";
    public const string Submitted = "Submitted";
    public const string Received = "Received";
    public const string UnderReview = "Under Review";
    public const string FitPassed = "Fit Passed";
    public const string FitFailed = "Fit Failed";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static readonly string[] All =
    [
        Pending,
        InDevelopment,
        Submitted,
        Received,
        UnderReview,
        FitPassed,
        FitFailed,
        Approved,
        Rejected,
    ];

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && All.Contains(value, StringComparer.Ordinal);

    /// <summary>Maps v1 status labels stored in the database before the full pipeline.</summary>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Pending;
        if (IsValid(value))
            return value;

        return value switch
        {
            "Requested" => Pending,
            "In progress" => InDevelopment,
            "Fit approved" => FitPassed,
            "Closed" => Approved,
            _ => Pending,
        };
    }
}