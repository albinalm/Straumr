namespace Straumr.Core.Models;

internal sealed class RequestResolutionContext(bool allowFetch, SendOptions? options, IProgress<StraumrSendProgress>? progress = null)
{
    public bool AllowFetch { get; } = allowFetch;
    public SendOptions? Options { get; } = options;
    public IProgress<StraumrSendProgress>? Progress { get; } = progress;
    public bool HasVariableLock { get; set; }
    public bool KeepSecretReferences { get; set; }
    public List<(string Key, string Label)> Chain { get; } = [];
    public List<string> Notices { get; } = [];
}
