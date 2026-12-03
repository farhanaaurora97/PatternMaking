using Pattern.Core.Model;

namespace PatternPro.Core.Persistence.Repositories;

public interface ISampleRepository
{
    IReadOnlyList<SampleRequest> GetAll();
    IReadOnlyList<SampleRequest> GetByPattern(int patternId);
    SampleRequest? GetById(int id);
    SampleRequest Save(SampleRequest sample);
    void Delete(int id);
}