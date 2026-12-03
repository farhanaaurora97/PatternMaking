using Pattern.Core.Model;

namespace PatternPro.Core.Persistence.Repositories;

public interface ISampleAttachmentRepository
{
    IReadOnlyList<SampleAttachment> GetBySampleId(int sampleRequestId);
    SampleAttachment? GetById(int id);
    SampleAttachment Save(SampleAttachment attachment);
    void Delete(int id);
    void DeleteForSample(int sampleRequestId);
}