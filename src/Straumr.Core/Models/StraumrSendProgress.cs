namespace Straumr.Core.Models;

public sealed record StraumrSendProgress(StraumrSendPhase Phase, string? Name = null, long Bytes = 0, long? ContentLength = null)
{
    public static StraumrSendProgress ResolvingVariable(string name) => new(StraumrSendPhase.ResolvingVariable, name);
    public static StraumrSendProgress FetchingToken(string authName) => new(StraumrSendPhase.FetchingToken, authName);
    public static StraumrSendProgress Sending { get; } = new(StraumrSendPhase.Sending);
    public static StraumrSendProgress ReceivingBody(long bytes, long? contentLength) => new(StraumrSendPhase.ReceivingBody, null, bytes, contentLength);
}
