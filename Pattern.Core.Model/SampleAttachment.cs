namespace Pattern.Core.Model;

/// <summary>Photo or document linked to a sample (fit issue, markup scan, etc.).</summary>
public class SampleAttachment
{
    public int Id { get; set; }
    public int SampleRequestId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    /// <summary>Relative path under the sample-attachments folder.</summary>
    public string StoredPath { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public string Caption { get; set; } = string.Empty;
}