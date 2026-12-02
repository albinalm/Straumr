namespace Straumr.Core.Models;

public sealed record StraumrRequestSnapshot
{
    public required string Method { get; set; }
    public required string Uri { get; set; }
    public Dictionary<string, string> Params { get; set; } = new();
    public Dictionary<string, string> Headers { get; set; } = new();
    public BodyType BodyType { get; set; } = BodyType.None;
    public string? Body { get; set; }
    public Guid? AuthId { get; set; }

    public static StraumrRequestSnapshot From(StraumrRequest request) => new()
    {
        Method = request.Method.Method,
        Uri = request.Uri,
        Params = new Dictionary<string, string>(request.Params, request.Params.Comparer),
        Headers = new Dictionary<string, string>(request.Headers, request.Headers.Comparer),
        BodyType = request.BodyType,
        Body = request.BodyType == BodyType.None ? null : request.Bodies.GetValueOrDefault(request.BodyType),
        AuthId = request.AuthId
    };

    public StraumrRequest ToRequest(StraumrRequest current) => new()
    {
        Id = current.Id,
        Name = current.Name,
        Group = current.Group,
        Uri = Uri,
        Method = new HttpMethod(Method),
        Params = new Dictionary<string, string>(Params, StringComparer.Ordinal),
        Headers = new Dictionary<string, string>(Headers, StringComparer.OrdinalIgnoreCase),
        BodyType = BodyType,
        Bodies = Body is null ? new Dictionary<BodyType, string>() : new Dictionary<BodyType, string> { [BodyType] = Body },
        AuthId = AuthId
    };
}
