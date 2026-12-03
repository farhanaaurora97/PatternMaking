using PatternPro.Core.Persistence;

namespace PatternPro.DataAccess;

internal sealed class SampleAttachmentFileStore(string appDataDirectory) : ISampleAttachmentStore
{
    private readonly string _root = Path.Combine(appDataDirectory, "sample-attachments");

    public string Save(int sampleRequestId, string originalFileName, Stream content, out long sizeBytes)
    {
        var safeName = SanitizeFileName(originalFileName);
        var folder = Path.Combine(_root, sampleRequestId.ToString());
        Directory.CreateDirectory(folder);
        var storedName = $"{Guid.NewGuid():N}_{safeName}";
        var fullPath = Path.Combine(folder, storedName);
        using (var file = File.Create(fullPath))
            content.CopyTo(file);
        sizeBytes = new FileInfo(fullPath).Length;
        return Path.GetRelativePath(_root, fullPath).Replace('\\', '/');
    }

    public void Delete(string storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath)) return;
        var full = GetFullPath(storedPath);
        if (File.Exists(full))
            File.Delete(full);
    }

    public bool TryOpenRead(string storedPath, out Stream? stream)
    {
        stream = null;
        if (string.IsNullOrWhiteSpace(storedPath)) return false;
        var full = GetFullPath(storedPath);
        if (!File.Exists(full)) return false;
        stream = File.OpenRead(full);
        return true;
    }

    public string GetFullPath(string storedPath) =>
        Path.GetFullPath(Path.Combine(_root, storedPath.Replace('/', Path.DirectorySeparatorChar)));

    private static string SanitizeFileName(string name)
    {
        var file = Path.GetFileName(name);
        if (string.IsNullOrWhiteSpace(file)) return "file";
        foreach (var c in Path.GetInvalidFileNameChars())
            file = file.Replace(c, '_');
        return file.Length > 120 ? file[..120] : file;
    }
}