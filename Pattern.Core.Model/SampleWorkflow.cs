namespace Pattern.Core.Model;

/// <summary>Internal sample pipeline: in-house factory through design review to final decision.</summary>
public static class SampleWorkflow
{
    public static readonly string[] LinearPipeline =
    [
        SampleStatus.Pending,
        SampleStatus.InDevelopment,
        SampleStatus.Submitted,
        SampleStatus.UnderReview,
        SampleStatus.FitPassed,
        SampleStatus.Approved,
    ];

    public static readonly string[] FactoryStatuses =
        [SampleStatus.InDevelopment];

    public static readonly string[] BuyerStatuses =
    [
        SampleStatus.Pending,
        SampleStatus.Submitted,
        SampleStatus.UnderReview,
        SampleStatus.FitPassed,
        SampleStatus.FitFailed,
        SampleStatus.Approved,
        SampleStatus.Rejected,
    ];

    private static readonly Dictionary<string, HashSet<string>> Transitions = new(StringComparer.Ordinal)
    {
        [SampleStatus.Pending] = [SampleStatus.InDevelopment],
        [SampleStatus.InDevelopment] = [SampleStatus.Submitted, SampleStatus.Pending],
        [SampleStatus.Submitted] = [SampleStatus.UnderReview],
        [SampleStatus.Received] = [SampleStatus.UnderReview],
        [SampleStatus.UnderReview] = [SampleStatus.FitPassed, SampleStatus.FitFailed],
        [SampleStatus.FitPassed] = [SampleStatus.Approved, SampleStatus.Rejected],
        [SampleStatus.FitFailed] = [SampleStatus.InDevelopment, SampleStatus.Rejected],
        [SampleStatus.Approved] = [],
        [SampleStatus.Rejected] = [SampleStatus.Pending],
    };

    public static bool IsOpen(string? status)
    {
        var s = SampleStatus.Normalize(status);
        return s is not (SampleStatus.Approved or SampleStatus.Rejected);
    }

    public static bool IsFactoryQueue(string? status)
    {
        var s = SampleStatus.Normalize(status);
        return s is SampleStatus.Pending or SampleStatus.InDevelopment;
    }

    public static bool IsBuyerQueue(string? status)
    {
        var s = SampleStatus.Normalize(status);
        return s is SampleStatus.Submitted or SampleStatus.Received or SampleStatus.UnderReview
            or SampleStatus.FitPassed or SampleStatus.FitFailed;
    }

    public static int StageIndex(string? status)
    {
        var s = SampleStatus.Normalize(status);
        if (s == SampleStatus.FitFailed)
            return Array.IndexOf(LinearPipeline, SampleStatus.UnderReview);
        if (s == SampleStatus.Rejected) return -1;
        if (s == SampleStatus.Received)
            return Array.IndexOf(LinearPipeline, SampleStatus.Submitted);
        var idx = Array.IndexOf(LinearPipeline, s);
        return idx < 0 ? 0 : idx;
    }

    public static string? NextLinearStatus(string? status)
    {
        var s = SampleStatus.Normalize(status);
        return s switch
        {
            SampleStatus.Pending => SampleStatus.InDevelopment,
            SampleStatus.InDevelopment => SampleStatus.Submitted,
            SampleStatus.Submitted => SampleStatus.UnderReview,
            SampleStatus.Received => SampleStatus.UnderReview,
            SampleStatus.UnderReview => null,
            SampleStatus.FitPassed => SampleStatus.Approved,
            SampleStatus.FitFailed => SampleStatus.InDevelopment,
            SampleStatus.Rejected => SampleStatus.Pending,
            _ => null,
        };
    }

    /// <summary>Short button label for the usual linear advance (not fit/approve).</summary>
    public static string? QuickAdvanceLabel(string? status)
    {
        var s = SampleStatus.Normalize(status);
        return s switch
        {
            SampleStatus.Pending => "Assign & start make",
            SampleStatus.InDevelopment => "Hand to review",
            SampleStatus.Submitted => "Start fit review",
            SampleStatus.Received => "Start fit review",
            SampleStatus.FitPassed => "Approve sample",
            SampleStatus.FitFailed => "Send for remake",
            SampleStatus.Rejected => "Reopen request",
            _ => null,
        };
    }

    public static bool HasQuickAdvance(string? status) => NextLinearStatus(status) is not null;

    public static bool IsOverdue(SampleRequest row, DateTime? today = null)
    {
        var t = (today ?? DateTime.UtcNow).Date;
        return row.DueAt.HasValue
            && IsOpen(row.Status)
            && row.DueAt.Value.Date < t;
    }

    public static bool IsDueSoon(SampleRequest row, int withinDays = 3, DateTime? today = null)
    {
        var t = (today ?? DateTime.UtcNow).Date;
        if (!row.DueAt.HasValue || !IsOpen(row.Status)) return false;
        var due = row.DueAt.Value.Date;
        return due >= t && due <= t.AddDays(withinDays);
    }

    public static bool CanTransition(string? from, string? to, bool allowCorrection = true)
    {
        from = SampleStatus.Normalize(from);
        to = SampleStatus.Normalize(to);
        if (from == to) return true;
        if (!SampleStatus.IsValid(to)) return false;

        if (Transitions.TryGetValue(from, out var next) && next.Contains(to))
            return true;

        return allowCorrection && SampleStatus.IsValid(to);
    }

    public static string? TransitionError(string? from, string? to)
    {
        if (CanTransition(from, to, allowCorrection: false))
            return null;

        from = SampleStatus.Normalize(from);
        to = SampleStatus.Normalize(to);
        var suggested = NextLinearStatus(from);
        return suggested is null
            ? $"Cannot move from {from} to {to}."
            : $"Next step from {from} is usually “{suggested}”, not “{to}”.";
    }

    public static IReadOnlyList<string> SuggestedNextStatuses(string? current)
    {
        current = SampleStatus.Normalize(current);
        if (!Transitions.TryGetValue(current, out var set))
            return [];
        return set.OrderBy(s => Array.IndexOf(LinearPipeline, s)).ToList();
    }

    public static bool CanCreateRequest(string role) =>
        role is AppRoles.Admin or AppRoles.Designer or AppRoles.Reviewer;

    public static bool CanRecordFactoryStep(string role) =>
        role is AppRoles.Admin or AppRoles.Designer or AppRoles.SampleRoom;

    public static bool CanRecordReviewStep(string role) =>
        role is AppRoles.Admin or AppRoles.Designer or AppRoles.Reviewer;

    /// <summary>Legacy name; use <see cref="CanRecordReviewStep"/>.</summary>
    public static bool CanRecordBuyerFit(string role) => CanRecordReviewStep(role);

    public static bool CanFinalize(string role) =>
        role is AppRoles.Admin or AppRoles.Designer or AppRoles.Reviewer;

    public static bool CanUpdateSampleDetails(string role) =>
        role is AppRoles.Admin or AppRoles.Designer or AppRoles.SampleRoom or AppRoles.Reviewer;

    public static bool CanEditSampleStatus(string role) =>
        role is AppRoles.Admin or AppRoles.Designer;

    public static bool CanDelete(string role) => role is AppRoles.Admin;

    public static bool ShowsRemakeFromFitFail(SampleRequest row) =>
        row.RemakeAfterFitFail
        && IsOpen(row.Status)
        && SampleStatus.Normalize(row.Status) is SampleStatus.InDevelopment or SampleStatus.Pending;

    public static bool CanQuickAdvance(string role, string? status)
    {
        status = SampleStatus.Normalize(status);
        if (!HasQuickAdvance(status)) return false;
        return status switch
        {
            SampleStatus.Pending or SampleStatus.InDevelopment => CanRecordFactoryStep(role),
            SampleStatus.Submitted or SampleStatus.Received or SampleStatus.UnderReview =>
                CanRecordReviewStep(role),
            SampleStatus.FitPassed => CanFinalize(role),
            SampleStatus.FitFailed => CanRecordFactoryStep(role),
            SampleStatus.Rejected => CanCreateRequest(role),
            _ => false,
        };
    }

    public static string BumpProtoRevision(string? revision)
    {
        if (string.IsNullOrWhiteSpace(revision))
            return "Proto-1";
        var r = revision.Trim();
        if (r.StartsWith("Proto-", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(r.AsSpan(6), out var n))
            return $"Proto-{n + 1}";
        if (r.Equals("Proto-1", StringComparison.OrdinalIgnoreCase))
            return "Proto-2";
        return "Proto-2";
    }
}