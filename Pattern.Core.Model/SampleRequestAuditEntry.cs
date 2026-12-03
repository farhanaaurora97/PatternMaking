namespace Pattern.Core.Model;

/// <summary>Immutable activity row for sample pipeline disputes, training, and review.</summary>
public class SampleRequestAuditEntry
{
    public long Id { get; set; }
    public int SampleRequestId { get; set; }
    public string EventKind { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Detail { get; set; }
}