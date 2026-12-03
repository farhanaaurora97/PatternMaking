namespace PatternPro.Core.Persistence.Repositories;

/// <summary>Small string settings shared by Desktop and Web (stored in DB or local JSON).</summary>
public interface IAppSettingRepository
{
    string? Get(string key);
    void Set(string key, string value);
    void Remove(string key);
}