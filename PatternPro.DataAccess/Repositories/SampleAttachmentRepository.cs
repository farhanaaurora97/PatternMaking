using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pattern.Core.Model;
using PatternPro.Core.Persistence.Repositories;
using PatternPro.DataAccess.Persistence;

namespace PatternPro.DataAccess.Repositories;

internal sealed class PostgresSampleAttachmentRepository(IDbContextFactory<PatternProDbContext> factory)
    : ISampleAttachmentRepository
{
    public IReadOnlyList<SampleAttachment> GetBySampleId(int sampleRequestId)
    {
        using var db = factory.CreateDbContext();
        return db.SampleAttachments.AsNoTracking()
            .Where(a => a.SampleRequestId == sampleRequestId)
            .OrderByDescending(a => a.UploadedAtUtc)
            .ToList();
    }

    public SampleAttachment? GetById(int id)
    {
        using var db = factory.CreateDbContext();
        return db.SampleAttachments.AsNoTracking().FirstOrDefault(a => a.Id == id);
    }

    public SampleAttachment Save(SampleAttachment attachment)
    {
        using var db = factory.CreateDbContext();
        if (attachment.UploadedAtUtc == default)
            attachment.UploadedAtUtc = DateTime.UtcNow;

        if (attachment.Id == 0)
        {
            db.SampleAttachments.Add(attachment);
        }
        else
        {
            var row = db.SampleAttachments.FirstOrDefault(a => a.Id == attachment.Id);
            if (row is null)
                db.SampleAttachments.Add(attachment);
            else
            {
                row.FileName = attachment.FileName;
                row.ContentType = attachment.ContentType;
                row.StoredPath = attachment.StoredPath;
                row.SizeBytes = attachment.SizeBytes;
                row.UploadedBy = attachment.UploadedBy;
                row.UploadedAtUtc = attachment.UploadedAtUtc;
                row.Caption = attachment.Caption;
                attachment = row;
            }
        }

        db.SaveChanges();
        return attachment;
    }

    public void Delete(int id)
    {
        using var db = factory.CreateDbContext();
        var row = db.SampleAttachments.FirstOrDefault(a => a.Id == id);
        if (row is null) return;
        db.SampleAttachments.Remove(row);
        db.SaveChanges();
    }

    public void DeleteForSample(int sampleRequestId)
    {
        using var db = factory.CreateDbContext();
        var rows = db.SampleAttachments.Where(a => a.SampleRequestId == sampleRequestId);
        db.SampleAttachments.RemoveRange(rows);
        db.SaveChanges();
    }
}

internal sealed class JsonSampleAttachmentRepository(string appDataDirectory) : ISampleAttachmentRepository
{
    private readonly string _path = Path.Combine(appDataDirectory, "sample-attachments-index.json");
    private readonly object _lock = new();
    private static readonly JsonSerializerOptions JsonOptions = PersistenceJson.Options;

    private AttachmentStore LoadStore()
    {
        if (!File.Exists(_path))
            return new AttachmentStore();
        try
        {
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<AttachmentStore>(json, JsonOptions) ?? new AttachmentStore();
        }
        catch
        {
            return new AttachmentStore();
        }
    }

    private void SaveStore(AttachmentStore store)
    {
        Directory.CreateDirectory(appDataDirectory);
        var json = JsonSerializer.Serialize(store, JsonOptions);
        File.WriteAllText(_path, json);
    }

    public IReadOnlyList<SampleAttachment> GetBySampleId(int sampleRequestId)
    {
        lock (_lock)
        {
            return LoadStore().Attachments
                .Where(a => a.SampleRequestId == sampleRequestId)
                .OrderByDescending(a => a.UploadedAtUtc)
                .ToList();
        }
    }

    public SampleAttachment? GetById(int id)
    {
        lock (_lock)
        {
            return LoadStore().Attachments.FirstOrDefault(a => a.Id == id);
        }
    }

    public SampleAttachment Save(SampleAttachment attachment)
    {
        lock (_lock)
        {
            var store = LoadStore();
            if (attachment.UploadedAtUtc == default)
                attachment.UploadedAtUtc = DateTime.UtcNow;

            if (attachment.Id == 0)
            {
                attachment.Id = ++store.NextId;
                store.Attachments.Add(attachment);
            }
            else
            {
                var idx = store.Attachments.FindIndex(a => a.Id == attachment.Id);
                if (idx < 0)
                    store.Attachments.Add(attachment);
                else
                    store.Attachments[idx] = attachment;
            }

            SaveStore(store);
            return attachment;
        }
    }

    public void Delete(int id)
    {
        lock (_lock)
        {
            var store = LoadStore();
            store.Attachments.RemoveAll(a => a.Id == id);
            SaveStore(store);
        }
    }

    public void DeleteForSample(int sampleRequestId)
    {
        lock (_lock)
        {
            var store = LoadStore();
            store.Attachments.RemoveAll(a => a.SampleRequestId == sampleRequestId);
            SaveStore(store);
        }
    }

    private sealed class AttachmentStore
    {
        public int NextId { get; set; }
        public List<SampleAttachment> Attachments { get; set; } = [];
    }
}