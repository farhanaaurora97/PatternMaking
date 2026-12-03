namespace Pattern.Core.Model;

/// <summary>One physical or fit sample round tied to a style (pattern) row.</summary>
public class SampleRequest
{
    public int Id { get; set; }

    public int PatternId { get; set; }

    /// <summary>Proto, Fit, SMS, TOP, etc. (<see cref="SampleType"/>).</summary>
    public string RequestType { get; set; } = SampleType.Proto;

    /// <summary>Workflow status (<see cref="SampleStatus"/>).</summary>
    public string Status { get; set; } = SampleStatus.Pending;

    public string Size { get; set; } = "M";
    public string Color { get; set; } = string.Empty;

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueAt { get; set; }

    public string RequestedBy { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;

    public string FitNotes { get; set; } = string.Empty;

    /// <summary>null = not reviewed; true/false = fit pass or fail.</summary>
    public bool? FitApproved { get; set; }

    public DateTime? FitReviewedAt { get; set; }
    public string FitReviewedBy { get; set; } = string.Empty;

    /// <summary>True when sample room is remaking after <see cref="SampleStatus.FitFailed"/>.</summary>
    public bool RemakeAfterFitFail { get; set; }
}