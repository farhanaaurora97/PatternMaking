using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pattern.Core.Model;
using PatternPro.Core.Persistence.Repositories;
using PatternPro.DataAccess.Persistence;

namespace PatternPro.DataAccess.Repositories;

internal sealed class PostgresSampleAuditRepository(IDbContextFactory<PatternProDbContext> factory)
    : ISampleAuditRepository
{
    public void Append(SampleRequestAuditEntry entry)
    {
        if (entry.SampleRequestId <= 0)
            throw new ArgumentOutOfRangeException(nameof(entry), "SampleRequestId is required.");

        using var db = factory.CreateDbContext();
        if (entry.OccurredAtUtc == default)
            entry.OccurredAtUtc = DateTime.UtcNow;
        db.SampleRequestAudits.Add(entry);
        db.SaveChanges();
    }

    public IReadOnlyList<SampleRequestAuditEntry> GetBySampleId(int sampleRequestId)
    {
        using var db = factory.CreateDbContext();
        return db.SampleRequestAudits.AsNoTracking()
            .Where(e => e.SampleRequestId == sampleRequestId)
            .OrderByDescending(e => e.OccurredAtUtc)
            .ThenByDescending(e => e.Id)
            .ToList();
    }

    public void DeleteForSample(int sampleRequestId)
    {
        using var db = factory.CreateDbContext();
        var rows = db.SampleRequestAudits.Where(e => e.SampleRequestId == sampleRequestId);
        db.SampleRequestAudits.RemoveRange(rows);
        db.SaveChanges();
    }
}

internal sealed class JsonSampleAuditRepository(string appDataDirectory) : ISampleAuditRepository
{
    private readonly string _path = Path.Combine(appDataDirectory, "sample-audit.json");
    private readonly object _lock = new();
    private static readonly JsonSerializerOptions JsonOptions = PersistenceJson.Options;

    private AuditStore LoadStore()
    {
        if (!File.Exists(_path))
            return new AuditStore();

        try
        {
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<AuditStore>(json, JsonOptions) ?? new AuditStore();
        }
        catch
        {
            return new AuditStore();
        }
    }

    private void SaveStore(AuditStore store)
    {
        Directory.CreateDirectory(appDataDirectory);
        var json = JsonSerializer.Serialize(store, JsonOptions);
        File.WriteAllText(_path, json);
    }

    public void Append(SampleRequestAuditEntry entry)
    {
        if (entry.SampleRequestId <= 0)
            throw new ArgumentOutOfRangeException(nameof(entry), "SampleRequestId is required.");

        lock (_lock)
        {
            var store = LoadStore();
            entry.Id = ++store.NextId;
            if (entry.OccurredAtUtc == default)
                entry.OccurredAtUtc = DateTime.UtcNow;
            store.Events.Add(entry);
            SaveStore(store);
        }
    }

    public IReadOnlyList<SampleRequestAuditEntry> GetBySampleId(int sampleRequestId)
    {
        lock (_lock)
        {
            var store = LoadStore();
            return store.Events
                .Where(e => e.SampleRequestId == sampleRequestId)
                .OrderByDescending(e => e.OccurredAtUtc)
                .ThenByDescending(e => e.Id)
                .ToList();
        }
    }

    public void DeleteForSample(int sampleRequestId)
    {
        lock (_lock)
        {
            var store = LoadStore();
            store.Events.RemoveAll(e => e.SampleRequestId == sampleRequestId);
            SaveStore(store);
        }
    }

    private sealed class AuditStore
    {
        public long NextId { get; set; }
        public List<SampleRequestAuditEntry> Events { get; set; } = [];
    }
}