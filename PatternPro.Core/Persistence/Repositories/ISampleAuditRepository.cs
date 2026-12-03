using Pattern.Core.Model;

namespace PatternPro.Core.Persistence.Repositories;

public interface ISampleAuditRepository
{
    void Append(SampleRequestAuditEntry entry);
    IReadOnlyList<SampleRequestAuditEntry> GetBySampleId(int sampleRequestId);
    void DeleteForSample(int sampleRequestId);
}