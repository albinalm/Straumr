using System.Text;
using System.Text.RegularExpressions;
using Straumr.Core.Extensions;

namespace Straumr.Core.Helpers;

public static class RequestExportHelpers
{
    private const string ContentTypeHeader = "Content-Type";
    private static readonly HashSet<string> PowerShellMethods = ["GET", "HEAD", "POST", "PUT", "DELETE", "TRACE", "OPTIONS", "PATCH"];

    public static IReadOnlyList<RequestExportFormat> Formats { get; } = Enum.GetValues<RequestExportFormat>();

    public static string Label(RequestExportFormat format) => format switch
    {
        RequestExportFormat.Curl => "curl",
        RequestExportFormat.Wget => "wget",
        RequestExportFormat.PowerShell => "PowerShell",
        _ => format.ToString()
    };

    public static string Extension(RequestExportFormat format) => format == RequestExportFormat.PowerShell ? ".ps1" : ".sh";

    public static RequestExportFormat? Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "curl" => RequestExportFormat.Curl,
        "wget" => RequestExportFormat.Wget,
        "powershell" or "pwsh" or "ps" => RequestExportFormat.PowerShell,
        _ => null
    };

    public static bool ReferencesSecrets(StraumrRequest request) =>
        request.AuthId is not null ||
        request.Params.Values
            .Concat(request.Headers.Values)
            .Append(request.Uri)
            .Append(request.Bodies.GetValueOrDefault(request.BodyType) ?? string.Empty)
            .Any(value => VariableHelpers.ReferencePattern.Matches(value)
                .Any(match => VariableHelpers.IsSecretName(match.Groups["name"].Value)));

    internal static string Build(RequestExportFormat format, StraumrRequest request, KeyValuePair<string, string>? authHeader, List<string> warnings)
    {
        string? body = request.BodyType != BodyType.None && request.Bodies.TryGetValue(request.BodyType, out string? value) &&
                       !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
        List<KeyValuePair<string, string>>? form = body is not null && request.BodyType == BodyType.MultipartForm
            ? ModelExtensions.ParseSerializedFields(body).ToList()
            : null;
        List<KeyValuePair<string, string>> headers = Headers(request, authHeader, body is not null);
        string method = request.Method.Method.ToUpperInvariant();
        string url = Url(request);
        return format switch
        {
            RequestExportFormat.Curl => Curl(method, url, headers, body, form),
            RequestExportFormat.Wget => Wget(method, url, headers, body, form, warnings),
            RequestExportFormat.PowerShell => PowerShell(method, url, headers, body, form),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
        };
    }

    private static string Curl(string method, string url, List<KeyValuePair<string, string>> headers, string? body,
        List<KeyValuePair<string, string>>? form)
    {
        string verb = method == "HEAD" ? " --head" : method != "GET" || body is not null ? $" -X {method}" : string.Empty;
        List<string> options = [.. headers.Select(header => $"-H {Posix($"{header.Key}: {header.Value}")}")];
        if (form is not null)
        {
            options.AddRange(form.Select(field =>
                $"{(field.Value.StartsWith('@') ? "-F" : "--form-string")} {Posix($"{field.Key}={field.Value}")}"));
        }
        else if (body is not null)
        {
            options.Add($"--data-raw {Posix(body)}");
        }

        return Lines($"curl{verb} {Posix(url)}", options);
    }

    private static string Wget(string method, string url, List<KeyValuePair<string, string>> headers, string? body,
        List<KeyValuePair<string, string>>? form, List<string> warnings)
    {
        string verb = method != "GET" || body is not null ? $" --method={method}" : string.Empty;
        List<string> options = [.. headers.Select(header => $"--header={Posix($"{header.Key}: {header.Value}")}")];
        if (form is not null)
        {
            warnings.Add("wget cannot send multipart form data, so the form body was left out.");
        }
        else if (body is not null)
        {
            options.Add($"--body-data={Posix(body)}");
        }

        return Lines($"wget -q -O - --content-on-error{verb} {Posix(url)}", options);
    }

    private static string Lines(string head, List<string> options) =>
        string.Join(" \\\n  ", options.Prepend(head));

    private static string PowerShell(string method, string url, List<KeyValuePair<string, string>> headers, string? body,
        List<KeyValuePair<string, string>>? form)
    {
        StringBuilder builder = new StringBuilder("$request = @{\n")
            .Append("    Uri = ").Append(PowerShellQuote(url)).Append('\n')
            .Append(PowerShellMethods.Contains(method)
                ? $"    Method = {PowerShellQuote(method[0] + method[1..].ToLowerInvariant())}\n"
                : $"    CustomMethod = {PowerShellQuote(method)}\n");
        KeyValuePair<string, string> contentType = headers.Find(header => header.Key.Equals(ContentTypeHeader, StringComparison.OrdinalIgnoreCase));
        List<KeyValuePair<string, string>> rest = headers.FindAll(header => !header.Key.Equals(ContentTypeHeader, StringComparison.OrdinalIgnoreCase));
        if (rest.Count > 0)
        {
            builder.Append("    Headers = @{\n");
            foreach (KeyValuePair<string, string> header in rest)
            {
                builder.Append("        ").Append(PowerShellQuote(header.Key)).Append(" = ").Append(PowerShellQuote(header.Value)).Append('\n');
            }

            builder.Append("    }\n");
        }

        if (contentType is { Key: not null } type)
        {
            builder.Append("    ContentType = ").Append(PowerShellQuote(type.Value)).Append('\n');
        }

        if (form is not null)
        {
            builder.Append("    Form = @{\n");
            foreach (KeyValuePair<string, string> field in form)
            {
                builder.Append("        ").Append(PowerShellQuote(field.Key)).Append(" = ")
                    .Append(field.Value.StartsWith('@') ? $"Get-Item -LiteralPath {PowerShellQuote(field.Value[1..])}" : PowerShellQuote(field.Value))
                    .Append('\n');
            }

            builder.Append("    }\n");
        }
        else if (body is not null)
        {
            builder.Append("    Body = ").Append(PowerShellQuote(body)).Append('\n');
        }

        return builder.Append("}\nInvoke-WebRequest @request").ToString();
    }

    private static List<KeyValuePair<string, string>> Headers(StraumrRequest request, KeyValuePair<string, string>? authHeader, bool hasBody)
    {
        List<KeyValuePair<string, string>> headers = [];
        if (authHeader is { } auth && !request.Headers.Keys.Any(key => key.Equals(auth.Key, StringComparison.OrdinalIgnoreCase)))
        {
            headers.Add(auth);
        }

        bool bodyOwnsContentType = hasBody && request.BodyType != BodyType.Raw;
        headers.AddRange(request.Headers.Where(header =>
            !bodyOwnsContentType || !header.Key.Equals(ContentTypeHeader, StringComparison.OrdinalIgnoreCase)));
        if ((hasBody ? ContentType(request.BodyType) : null) is { } contentType)
        {
            headers.Add(new KeyValuePair<string, string>(ContentTypeHeader, contentType));
        }

        return headers;
    }

    private static string? ContentType(BodyType bodyType) => bodyType switch
    {
        BodyType.Json => "application/json; charset=utf-8",
        BodyType.Xml => "application/xml; charset=utf-8",
        BodyType.Text => "text/plain; charset=utf-8",
        BodyType.FormUrlEncoded => "application/x-www-form-urlencoded",
        _ => null
    };

    private static string Url(StraumrRequest request)
    {
        if (request.Params.Count == 0)
        {
            return request.Uri;
        }

        string query = string.Join('&', request.Params.Select(pair => $"{Escape(pair.Key)}={Escape(pair.Value)}"));
        string separator = !request.Uri.Contains('?') ? "?" : request.Uri.EndsWith('?') || request.Uri.EndsWith('&') ? string.Empty : "&";
        return request.Uri + separator + query;
    }

    private static string Escape(string value)
    {
        StringBuilder builder = new(value.Length);
        int index = 0;
        foreach (Match match in VariableHelpers.ReferencePattern.Matches(value))
        {
            builder.Append(Uri.EscapeDataString(value[index..match.Index])).Append(match.Value);
            index = match.Index + match.Length;
        }

        return builder.Append(Uri.EscapeDataString(value[index..])).ToString();
    }

    private static string Posix(string value) => $"'{value.Replace("'", "'\\''")}'";

    private static string PowerShellQuote(string value)
    {
        StringBuilder builder = new(value.Length + 2);
        builder.Append('\'');
        foreach (char character in value)
        {
            builder.Append(character);
            if (character is '\'' or '‘' or '’' or '‚' or '‛')
            {
                builder.Append(character);
            }
        }

        return builder.Append('\'').ToString();
    }
}
