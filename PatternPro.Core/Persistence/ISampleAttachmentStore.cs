namespace PatternPro.Core.Persistence;

public interface ISampleAttachmentStore
{
    string Save(int sampleRequestId, string originalFileName, Stream content, out long sizeBytes);
    void Delete(string storedPath);
    bool TryOpenRead(string storedPath, out Stream? stream);
    string GetFullPath(string storedPath);
}