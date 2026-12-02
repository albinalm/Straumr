using System.Text.Json;
using System.Text.Json.Serialization;

namespace Straumr.Core.Configuration;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    AllowTrailingCommas = true,
    ReadCommentHandling = JsonCommentHandling.Skip)]
[JsonSerializable(typeof(StraumrWorkspace))]
[JsonSerializable(typeof(StraumrRequest))]
[JsonSerializable(typeof(StraumrStoredResponse))]
[JsonSerializable(typeof(List<StraumrStoredResponse>))]
[JsonSerializable(typeof(StraumrSecret))]
[JsonSerializable(typeof(StraumrVariable))]
[JsonSerializable(typeof(VariableSource))]
[JsonSerializable(typeof(ResponseCapture))]
[JsonSerializable(typeof(List<ResponseCapture>))]
[JsonSerializable(typeof(StraumrAuth))]
[JsonSerializable(typeof(StraumrState))]
[JsonSerializable(typeof(StraumrPaneLayout))]
[JsonSerializable(typeof(StraumrAuthConfig))]
[JsonSerializable(typeof(BearerAuthConfig))]
[JsonSerializable(typeof(BasicAuthConfig))]
[JsonSerializable(typeof(OAuth2Config))]
[JsonSerializable(typeof(OAuth2Token))]
[JsonSerializable(typeof(CustomAuthConfig))]
public partial class StraumrJsonContext : JsonSerializerContext;
