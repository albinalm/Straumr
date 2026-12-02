using System.Security.Cryptography;
using System.Text;

namespace Straumr.Core.Helpers;

public static class RequestFingerprintHelpers
{
    public static string Compute(StraumrRequest request)
    {
        StringBuilder text = new();
        text.Append(request.Method.Method).Append('\0').Append(request.Uri).Append('\0');
        foreach ((string key, string value) in request.Params.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            text.Append(key).Append('=').Append(value).Append('\0');
        }

        foreach ((string key, string value) in request.Headers.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            text.Append(key).Append(':').Append(value).Append('\0');
        }

        text.Append(request.BodyType).Append('\0').Append(request.Bodies.GetValueOrDefault(request.BodyType)).Append('\0')
            .Append(request.AuthId);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())), 0, 16);
    }
}
