using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pattern.Core.Model;
using PatternPro.Core.Persistence;
using PatternPro.Core.Persistence.Repositories;
using PatternPro.DataAccess.Persistence;

namespace PatternPro.DataAccess.Repositories;

internal sealed class PostgresSampleRepository(IDbContextFactory<PatternProDbContext> factory) : ISampleRepository
{
    public IReadOnlyList<SampleRequest> GetAll()
    {
        using var db = factory.CreateDbContext();
        return db.SampleRequests.AsNoTracking().OrderByDescending(s => s.RequestedAt).ToList();
    }

    public IReadOnlyList<SampleRequest> GetByPattern(int patternId)
    {
        using var db = factory.CreateDbContext();
        return db.SampleRequests.AsNoTracking()
            .Where(s => s.PatternId == patternId)
            .OrderByDescending(s => s.RequestedAt)
            .ToList();
    }

    public SampleRequest? GetById(int id)
    {
        using var db = factory.CreateDbContext();
        return db.SampleRequests.AsNoTracking().FirstOrDefault(s => s.Id == id);
    }

    public SampleRequest Save(SampleRequest sample)
    {
        NormalizeTimestamps(sample);
        using var db = factory.CreateDbContext();
        if (sample.Id == 0)
        {
            db.SampleRequests.Add(sample);
        }
        else
        {
            var existing = db.SampleRequests.FirstOrDefault(s => s.Id == sample.Id);
            if (existing is null)
            {
                db.SampleRequests.Add(sample);
            }
            else
            {
                db.Entry(existing).CurrentValues.SetValues(sample);
            }
        }

        db.SaveChanges();
        return sample;
    }

    private static void NormalizeTimestamps(SampleRequest sample)
    {
        sample.RequestedAt = ToUtc(sample.RequestedAt);
        if (sample.DueAt.HasValue)
            sample.DueAt = ToUtc(sample.DueAt.Value);
        if (sample.FitReviewedAt.HasValue)
            sample.FitReviewedAt = ToUtc(sample.FitReviewedAt.Value);
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };

    public void Delete(int id)
    {
        using var db = factory.CreateDbContext();
        var row = db.SampleRequests.FirstOrDefault(s => s.Id == id);
        if (row is null) return;
        db.SampleRequests.Remove(row);
        db.SaveChanges();
    }
}

internal sealed class JsonSampleRepository(string appDataDirectory) : ISampleRepository
{
    private readonly string _path = Path.Combine(appDataDirectory, "samples.json");
    private static readonly JsonSerializerOptions JsonOptions = PersistenceJson.Options;

    private SamplesStore LoadStore()
    {
        if (!File.Exists(_path))
            return new SamplesStore();

        try
        {
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<SamplesStore>(json, JsonOptions) ?? new SamplesStore();
        }
        catch
        {
            return new SamplesStore();
        }
    }

    private void SaveStore(SamplesStore store)
    {
        Directory.CreateDirectory(appDataDirectory);
        var json = JsonSerializer.Serialize(store, JsonOptions);
        File.WriteAllText(_path, json);
    }

    public IReadOnlyList<SampleRequest> GetAll() =>
        LoadStore().Samples.OrderByDescending(s => s.RequestedAt).ToList();

    public IReadOnlyList<SampleRequest> GetByPattern(int patternId) =>
        LoadStore().Samples.Where(s => s.PatternId == patternId)
            .OrderByDescending(s => s.RequestedAt)
            .ToList();

    public SampleRequest? GetById(int id) =>
        LoadStore().Samples.FirstOrDefault(s => s.Id == id);

    public SampleRequest Save(SampleRequest sample)
    {
        var store = LoadStore();
        if (sample.Id == 0)
        {
            sample.Id = store.NextId++;
            store.Samples.Add(sample);
        }
        else
        {
            var idx = store.Samples.FindIndex(s => s.Id == sample.Id);
            if (idx < 0)
                store.Samples.Add(sample);
            else
                store.Samples[idx] = sample;
        }

        SaveStore(store);
        return sample;
    }

    public void Delete(int id)
    {
        var store = LoadStore();
        store.Samples.RemoveAll(s => s.Id == id);
        SaveStore(store);
    }

    private sealed class SamplesStore
    {
        public int NextId { get; set; } = 1;
        public List<SampleRequest> Samples { get; set; } = [];
    }
}