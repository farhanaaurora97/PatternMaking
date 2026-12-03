namespace PatternPro.Web.Model;

public sealed class SampleListItemViewModel
{
    public int Id { get; set; }
    public int PatternId { get; set; }
    public string StyleCode { get; set; } = string.Empty;
    public string StyleName { get; set; } = string.Empty;
    public string Revision { get; set; } = string.Empty;
    public string LifecycleStatus { get; set; } = string.Empty;

    public string SampleType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public DateTime? DueAt { get; set; }
    public string RequestedBy { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;
    public bool? FitApproved { get; set; }
    public string FitNotes { get; set; } = string.Empty;
}