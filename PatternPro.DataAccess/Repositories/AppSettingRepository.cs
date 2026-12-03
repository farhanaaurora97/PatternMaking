using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PatternPro.Core.Persistence.Repositories;
using PatternPro.DataAccess.Persistence;

namespace PatternPro.DataAccess.Repositories;

internal sealed class PostgresAppSettingRepository(IDbContextFactory<PatternProDbContext> factory)
    : IAppSettingRepository
{
    public string? Get(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        using var db = factory.CreateDbContext();
        return db.AppKeyValues.AsNoTracking().FirstOrDefault(x => x.Key == key)?.Value;
    }

    public void Set(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key is required.", nameof(key));

        using var db = factory.CreateDbContext();
        var row = db.AppKeyValues.FirstOrDefault(x => x.Key == key);
        if (row is null)
            db.AppKeyValues.Add(new AppKeyValue { Key = key, Value = value });
        else
            row.Value = value;
        db.SaveChanges();
    }

    public void Remove(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        using var db = factory.CreateDbContext();
        var row = db.AppKeyValues.FirstOrDefault(x => x.Key == key);
        if (row is null) return;
        db.AppKeyValues.Remove(row);
        db.SaveChanges();
    }
}

internal sealed class JsonAppSettingRepository(string appDataDirectory) : IAppSettingRepository
{
    private readonly string _path = Path.Combine(appDataDirectory, "app-settings.json");
    private readonly object _lock = new();

    private Dictionary<string, string> Load()
    {
        if (!File.Exists(_path))
            return new Dictionary<string, string>(StringComparer.Ordinal);

        try
        {
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json, PersistenceJson.Options)
                   ?? new Dictionary<string, string>(StringComparer.Ordinal);
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }

    private void Save(Dictionary<string, string> map)
    {
        Directory.CreateDirectory(appDataDirectory);
        var json = JsonSerializer.Serialize(map, PersistenceJson.Options);
        File.WriteAllText(_path, json);
    }

    public string? Get(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        lock (_lock)
        {
            var map = Load();
            return map.TryGetValue(key, out var value) ? value : null;
        }
    }

    public void Set(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key is required.", nameof(key));

        lock (_lock)
        {
            var map = Load();
            map[key] = value;
            Save(map);
        }
    }

    public void Remove(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        lock (_lock)
        {
            var map = Load();
            if (!map.Remove(key)) return;
            Save(map);
        }
    }
}