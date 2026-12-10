using Pattern.Core.Model;

namespace PatternPro.Core.IServices;

public interface ISampleService
{
    /// <summary>Sample list window in months (fixed at 6).</summary>
    int SampleListWindowMonths { get; }

    /// <summary>Persists list window for all users (UI). Falls back to appsettings when unset.</summary>
    bool TrySetListWindowMonths(int months, out string? error);

    IReadOnlyList<SampleRequest> GetAll();
    IReadOnlyList<SampleRequest> GetByPattern(int patternId);
    SampleRequest? GetById(int id);
    IReadOnlyList<SampleRequestAuditEntry> GetAuditTrail(int sampleRequestId);
    IReadOnlyList<SampleAttachment> GetAttachments(int sampleRequestId);
    Task<SampleAttachment?> AddAttachmentAsync(int sampleRequestId, string fileName, string contentType, Stream fileStream, string uploadedBy, string? caption = null, CancellationToken cancellationToken = default);
    bool DeleteAttachment(int attachmentId, string? actor = null);
    (byte[] Bytes, string ContentType, string FileName)? ReadAttachment(int attachmentId);
    SampleRequest Create(int patternId, string sampleType, string size, string? color, string requestedBy, DateTime? dueAt, string? assignedTo = null, string? requestNotes = null);
    IReadOnlyDictionary<int, int> CountOpenByPattern();
    SampleRequest? UpdateStatus(int id, string status, string? actor = null);
    SampleRequest? RecordFit(int id, bool approved, string reviewedBy, string? notes);
    SampleRequest? RecordFinalDecision(int id, bool approved, string decidedBy, string? notes);
    SampleRequest? RequestRemake(int id, string requestedBy, string? notes);
    SampleRequest? UpdateDetails(int id, string? assignedTo, DateTime? dueAt, string? notes, string? actor = null);
    /// <summary>Moves one step along the usual linear pipeline (Pending → … → Approved, or Rejected → Pending).</summary>
    SampleRequest? AdvanceLinearStep(int id, string? actor = null);
    /// <summary>Copies an existing request as a new Pending row (same style, type, size, etc.).</summary>
    SampleRequest? Duplicate(int id, string requestedBy);
    bool Delete(int id);
    int CountOpen();
    int CountFactoryQueue();
    int CountReviewQueue();
    int CountOverdueOpen();
    int CountDueSoonOpen();
}