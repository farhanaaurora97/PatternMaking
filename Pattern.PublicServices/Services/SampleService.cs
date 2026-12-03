using Pattern.Core.Model;
using PatternPro.Core.IServices;
using PatternPro.Core.Options;
using PatternPro.Core.Persistence;
using PatternPro.Core.Persistence.Repositories;

namespace PatternPro.Business.Services;

public sealed class SampleService(
    ISampleRepository samples,
    ISampleAuditRepository audit,
    ISampleAttachmentRepository attachments,
    ISampleAttachmentStore attachmentStore,
    IPatternRepository patterns,
    IPatternService patternService,
    IAppSettingRepository appSettings) : ISampleService
{
    private const long MaxAttachmentBytes = 8 * 1024 * 1024;

    private static readonly HashSet<string> AllowedAttachmentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/gif",
        "image/webp",
        "application/pdf",
    };
    public int SampleListWindowMonths => ResolveWindowMonths();

    public bool TrySetListWindowMonths(int months, out string? error)
    {
        if (months < 0 || months > 120)
        {
            error = "Choose between 0 (all time) and 120 months.";
            return false;
        }

        months = Math.Max(0, months);
        appSettings.Set(SampleListOptions.WindowMonthsKey, months.ToString());
        error = null;
        return true;
    }

    private int ResolveWindowMonths()
    {
        var raw = appSettings.Get(SampleListOptions.WindowMonthsKey);
        if (raw is not null && int.TryParse(raw, out var stored))
            return Math.Max(0, stored);
        return SampleListOptions.DefaultWindowMonths;
    }

    public IReadOnlyList<SampleRequest> GetAll() => NormalizeAll(FilterListWindow(samples.GetAll()));

    public IReadOnlyList<SampleRequest> GetByPattern(int patternId) =>
        NormalizeAll(FilterListWindow(samples.GetByPattern(patternId)));

    public SampleRequest? GetById(int id)
    {
        var row = samples.GetById(id);
        return row is null ? null : NormalizeRow(row);
    }

    public IReadOnlyList<SampleRequestAuditEntry> GetAuditTrail(int sampleRequestId) =>
        audit.GetBySampleId(sampleRequestId);

    public IReadOnlyList<SampleAttachment> GetAttachments(int sampleRequestId) =>
        attachments.GetBySampleId(sampleRequestId);

    public SampleAttachment? AddAttachment(
        int sampleRequestId,
        string fileName,
        string contentType,
        Stream fileStream,
        string uploadedBy,
        string? caption = null)
    {
        if (samples.GetById(sampleRequestId) is null)
            return null;

        var type = contentType?.Trim() ?? "application/octet-stream";
        if (!AllowedAttachmentTypes.Contains(type))
            throw new InvalidOperationException("Allowed: JPEG, PNG, GIF, WebP, or PDF.");

        using var buffer = new MemoryStream();
        fileStream.CopyTo(buffer);
        if (buffer.Length > MaxAttachmentBytes)
            throw new InvalidOperationException("File must be 8 MB or smaller.");
        if (buffer.Length == 0)
            throw new InvalidOperationException("File is empty.");

        buffer.Position = 0;
        var storedPath = attachmentStore.Save(sampleRequestId, fileName, buffer, out var size);

        var row = new SampleAttachment
        {
            SampleRequestId = sampleRequestId,
            FileName = Path.GetFileName(fileName),
            ContentType = type,
            StoredPath = storedPath,
            SizeBytes = size,
            UploadedBy = uploadedBy.Trim(),
            Caption = caption?.Trim() ?? string.Empty,
            UploadedAtUtc = DateTime.UtcNow,
        };

        var saved = attachments.Save(row);
        Log(sampleRequestId, SampleAuditKinds.AttachmentAdded, uploadedBy, null, null,
            Path.GetFileName(fileName));
        return saved;
    }

    public bool DeleteAttachment(int attachmentId, string? actor = null)
    {
        var row = attachments.GetById(attachmentId);
        if (row is null) return false;

        attachmentStore.Delete(row.StoredPath);
        attachments.Delete(attachmentId);
        Log(row.SampleRequestId, SampleAuditKinds.AttachmentRemoved, actor, null, null, row.FileName);
        return true;
    }

    public (byte[] Bytes, string ContentType, string FileName)? ReadAttachment(int attachmentId)
    {
        var row = attachments.GetById(attachmentId);
        if (row is null) return null;
        if (!attachmentStore.TryOpenRead(row.StoredPath, out var stream) || stream is null)
            return null;

        using (stream)
        {
            using var mem = new MemoryStream();
            stream.CopyTo(mem);
            return (mem.ToArray(), row.ContentType, row.FileName);
        }
    }

    public int CountOpen() => GetAll().Count(s => SampleWorkflow.IsOpen(s.Status));

    public int CountFactoryQueue() => GetAll().Count(s => SampleWorkflow.IsFactoryQueue(s.Status));

    public int CountReviewQueue() => GetAll().Count(s => SampleWorkflow.IsBuyerQueue(s.Status));

    public int CountOverdueOpen() => GetAll().Count(s => SampleWorkflow.IsOverdue(s));

    public int CountDueSoonOpen() =>
        GetAll().Count(s => SampleWorkflow.IsOpen(s.Status) && SampleWorkflow.IsDueSoon(s) && !SampleWorkflow.IsOverdue(s));

    public IReadOnlyDictionary<int, int> CountOpenByPattern()
    {
        return GetAll()
            .Where(s => SampleWorkflow.IsOpen(s.Status))
            .GroupBy(s => s.PatternId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public SampleRequest Create(
        int patternId,
        string sampleType,
        string size,
        string? color,
        string requestedBy,
        DateTime? dueAt,
        string? assignedTo = null,
        string? requestNotes = null)
    {
        var pattern = patterns.Load()?.Patterns.FirstOrDefault(p => p.Id == patternId)
            ?? throw new InvalidOperationException("Pattern not found.");

        if (pattern.LifecycleStatus == StyleLifecycle.Idea)
            patternService.SetLifecycleStatus(patternId, StyleLifecycle.Sampling);

        var type = SampleType.IsValid(sampleType) ? sampleType : SampleType.Proto;
        var req = new SampleRequest
        {
            PatternId = patternId,
            RequestType = type,
            Status = SampleStatus.Pending,
            Size = string.IsNullOrWhiteSpace(size) ? "M" : size.Trim(),
            Color = color?.Trim() ?? string.Empty,
            RequestedBy = requestedBy.Trim(),
            AssignedTo = assignedTo?.Trim() ?? string.Empty,
            FitNotes = requestNotes?.Trim() ?? string.Empty,
            RequestedAt = DateTime.UtcNow,
            DueAt = NormalizeDueDate(dueAt),
        };

        var saved = samples.Save(req);
        Log(saved.Id, SampleAuditKinds.Created, requestedBy, null, SampleStatus.Pending,
            $"{type} size {saved.Size}");
        return saved;
    }

    public SampleRequest? UpdateStatus(int id, string status, string? actor = null)
    {
        var normalized = SampleStatus.Normalize(status);
        if (!SampleStatus.IsValid(normalized)) return null;

        var row = samples.GetById(id);
        if (row is null) return null;

        if (!SampleWorkflow.CanTransition(row.Status, normalized, allowCorrection: false))
        {
            var err = SampleWorkflow.TransitionError(row.Status, normalized)
                ?? $"Cannot change status from {row.Status} to {normalized}.";
            throw new InvalidOperationException(err);
        }

        var from = SampleStatus.Normalize(row.Status);
        if (from == SampleStatus.Pending
            && normalized == SampleStatus.InDevelopment
            && string.IsNullOrWhiteSpace(row.AssignedTo))
        {
            throw new InvalidOperationException(
                "Assign who will sew this sample before Start make (Edit → assignee, or Assign & start make).");
        }
        row.Status = normalized;
        if (normalized == SampleStatus.Submitted)
            row.RemakeAfterFitFail = false;

        var saved = samples.Save(row);
        Log(id, SampleAuditKinds.StatusChanged, actor, from, normalized);
        return saved;
    }

    public SampleRequest? RecordFit(int id, bool approved, string reviewedBy, string? notes)
    {
        var row = samples.GetById(id);
        if (row is null) return null;

        var status = SampleStatus.Normalize(row.Status);
        if (status is not (SampleStatus.Received or SampleStatus.UnderReview))
            throw new InvalidOperationException("Record fit when status is Received or Under Review.");

        row.FitApproved = approved;
        row.FitReviewedAt = DateTime.UtcNow;
        row.FitReviewedBy = reviewedBy.Trim();
        if (!string.IsNullOrWhiteSpace(notes))
            row.FitNotes = AppendNote(row.FitNotes, notes);

        row.Status = approved ? SampleStatus.FitPassed : SampleStatus.FitFailed;
        var to = row.Status;
        var saved = samples.Save(row);
        Log(id, SampleAuditKinds.FitRecorded, reviewedBy, status, to,
            approved ? "Fit passed" : "Fit failed");
        return saved;
    }

    public SampleRequest? RecordFinalDecision(int id, bool approved, string decidedBy, string? notes)
    {
        var row = samples.GetById(id);
        if (row is null) return null;

        var status = SampleStatus.Normalize(row.Status);
        if (approved && status != SampleStatus.FitPassed)
            throw new InvalidOperationException("Approve only after Fit Passed.");
        if (!approved && status is not (SampleStatus.FitPassed or SampleStatus.FitFailed))
            throw new InvalidOperationException("Reject after fit review (Fit Passed or Fit Failed).");

        row.Status = approved ? SampleStatus.Approved : SampleStatus.Rejected;
        row.FitReviewedAt = DateTime.UtcNow;
        row.FitReviewedBy = decidedBy.Trim();
        if (!string.IsNullOrWhiteSpace(notes))
            row.FitNotes = AppendNote(row.FitNotes, notes);

        if (approved)
        {
            row.FitApproved = true;
            BumpPatternRevisionIfProto(row);
        }

        var to = row.Status;
        var saved = samples.Save(row);
        Log(id, SampleAuditKinds.FinalDecision, decidedBy, status, to,
            approved ? "Approved for production" : "Rejected");
        return saved;
    }

    public SampleRequest? RequestRemake(int id, string requestedBy, string? notes)
    {
        var row = samples.GetById(id);
        if (row is null) return null;

        if (SampleStatus.Normalize(row.Status) != SampleStatus.FitFailed)
            throw new InvalidOperationException("Remake only when Fit Failed.");

        row.Status = SampleStatus.InDevelopment;
        row.RemakeAfterFitFail = true;
        row.FitApproved = null;
        row.FitReviewedAt = null;
        row.FitReviewedBy = string.Empty;
        row.FitNotes = AppendNote(row.FitNotes, $"Remake after fit fail ({requestedBy}): {notes}");

        var pattern = patterns.Load()?.Patterns.FirstOrDefault(p => p.Id == row.PatternId);
        if (pattern is not null && row.RequestType == SampleType.Proto)
            patternService.SetRevision(row.PatternId, SampleWorkflow.BumpProtoRevision(pattern.Revision));

        var saved = samples.Save(row);
        Log(id, SampleAuditKinds.Remake, requestedBy, SampleStatus.FitFailed, SampleStatus.InDevelopment,
            notes ?? "Remake after fit fail");
        return saved;
    }

    public SampleRequest? AdvanceLinearStep(int id, string? actor = null)
    {
        var row = samples.GetById(id);
        if (row is null) return null;

        var status = SampleStatus.Normalize(row.Status);
        var next = SampleWorkflow.NextLinearStatus(status);
        if (next is null) return null;

        var who = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();

        if (status == SampleStatus.FitFailed && next == SampleStatus.InDevelopment)
            return RequestRemake(id, who, "Quick advance");

        if (next == SampleStatus.Approved)
            return RecordFinalDecision(id, true, who, null);

        return UpdateStatus(id, next, actor);
    }

    public SampleRequest? Duplicate(int id, string requestedBy)
    {
        var row = GetById(id);
        if (row is null) return null;

        var copy = Create(
            row.PatternId,
            row.RequestType,
            row.Size,
            string.IsNullOrWhiteSpace(row.Color) ? null : row.Color,
            requestedBy,
            row.DueAt,
            string.IsNullOrWhiteSpace(row.AssignedTo) ? null : row.AssignedTo,
            string.IsNullOrWhiteSpace(row.FitNotes) ? "Duplicate of prior request" : $"Duplicate — {row.FitNotes}");
        if (copy is not null)
            Log(copy.Id, SampleAuditKinds.Duplicated, requestedBy, null, SampleStatus.Pending, $"Copied from #{id}");
        return copy;
    }

    public SampleRequest? UpdateDetails(int id, string? assignedTo, DateTime? dueAt, string? notes, string? actor = null)
    {
        var row = samples.GetById(id);
        if (row is null) return null;

        var parts = new List<string>();
        if (assignedTo is not null)
        {
            row.AssignedTo = assignedTo.Trim();
            parts.Add($"Assignee → {row.AssignedTo}");
        }
        if (dueAt.HasValue)
        {
            row.DueAt = NormalizeDueDate(dueAt);
            parts.Add($"Due → {row.DueAt:yyyy-MM-dd}");
        }
        if (notes is not null)
        {
            row.FitNotes = notes.Trim();
            parts.Add("Notes updated");
        }

        var saved = samples.Save(row);
        if (parts.Count > 0)
            Log(id, SampleAuditKinds.DetailsUpdated, actor, row.Status, row.Status, string.Join("; ", parts));
        return saved;
    }

    public bool Delete(int id)
    {
        if (samples.GetById(id) is null) return false;
        foreach (var att in attachments.GetBySampleId(id))
            attachmentStore.Delete(att.StoredPath);
        attachments.DeleteForSample(id);
        audit.DeleteForSample(id);
        samples.Delete(id);
        return true;
    }

    private void Log(
        int sampleId,
        string kind,
        string? actor,
        string? fromStatus,
        string? toStatus,
        string? detail = null)
    {
        audit.Append(new SampleRequestAuditEntry
        {
            SampleRequestId = sampleId,
            EventKind = kind,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim(),
            OccurredAtUtc = DateTime.UtcNow,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Detail = detail,
        });
    }

    private void BumpPatternRevisionIfProto(SampleRequest row)
    {
        if (row.RequestType != SampleType.Proto)
            return;

        var pattern = patterns.Load()?.Patterns.FirstOrDefault(p => p.Id == row.PatternId);
        if (pattern is null) return;

        patternService.SetRevision(row.PatternId, SampleWorkflow.BumpProtoRevision(pattern.Revision));
    }

    private static string AppendNote(string existing, string? note)
    {
        var n = note?.Trim();
        if (string.IsNullOrWhiteSpace(n)) return existing;
        return string.IsNullOrWhiteSpace(existing) ? n : existing + Environment.NewLine + n;
    }

    private static IReadOnlyList<SampleRequest> NormalizeAll(IReadOnlyList<SampleRequest> list)
    {
        foreach (var row in list)
            NormalizeRow(row);
        return list;
    }

    private static SampleRequest NormalizeRow(SampleRequest row)
    {
        row.Status = SampleStatus.Normalize(row.Status);
        return row;
    }

    private IReadOnlyList<SampleRequest> FilterListWindow(IReadOnlyList<SampleRequest> list)
    {
        var cutoff = ListCutoffUtc();
        if (cutoff is null)
            return list;
        return list.Where(IsInListWindow).ToList();
    }

    private DateTime? ListCutoffUtc()
    {
        var months = SampleListWindowMonths;
        return months <= 0 ? null : DateTime.UtcNow.Date.AddMonths(-months);
    }

    private bool IsInListWindow(SampleRequest row)
    {
        var cutoff = ListCutoffUtc();
        if (cutoff is null)
            return true;
        if (row.RequestedAt >= cutoff)
            return true;
        return row.FitReviewedAt is { } reviewed && reviewed >= cutoff;
    }

    private static DateTime? NormalizeDueDate(DateTime? dueAt)
    {
        if (!dueAt.HasValue) return null;
        var d = dueAt.Value;
        return d.Kind switch
        {
            DateTimeKind.Utc => d,
            DateTimeKind.Local => d.ToUniversalTime(),
            _ => DateTime.SpecifyKind(d.Date, DateTimeKind.Utc),
        };
    }
}