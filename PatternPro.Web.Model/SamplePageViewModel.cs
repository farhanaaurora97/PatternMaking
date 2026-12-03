using Pattern.Core.Model;

namespace PatternPro.Web.Model;

public sealed class SamplePageViewModel
{
    public IReadOnlyList<SampleListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<(int Id, string Code, string Name)> PatternOptions { get; init; } = [];
    public int OpenCount { get; init; }
    public int FactoryQueueCount { get; init; }
    public int ListWindowMonths { get; init; }
    public int? EditSampleId { get; init; }
    public IReadOnlyDictionary<int, IReadOnlyList<SampleAttachment>> AttachmentsBySampleId { get; init; }
        = new Dictionary<int, IReadOnlyList<SampleAttachment>>();
    public bool CanEditAttachments { get; init; }
}