using System.Text;
using Straumr.Core.Exceptions;

namespace Straumr.Core.Services;

public partial class StraumrRequestService
{
    public Task<RequestExportModel> ExportAsync(
        StraumrWorkspaceEntry workspace,
        StraumrRequest request,
        RequestExportFormat format,
        bool includeSecrets,
        CancellationToken cancellationToken = default) =>
        InResolutionAsync(false, null, async () =>
        {
            _resolution.Value!.KeepSecretReferences = !includeSecrets;
            List<string> warnings = [];
            Dictionary<string, string> resolved = new(StringComparer.Ordinal);
            StraumrRequest resolvedRequest = await ResolveReferencesAsync(workspace, request, resolved, warnings, cancellationToken);
            KeyValuePair<string, string>? authHeader = request.AuthId is { } authId
                ? await ExportAuthHeaderAsync(workspace, authId, includeSecrets, resolved, warnings, cancellationToken)
                : null;
            string command = RequestExportHelpers.Build(format, resolvedRequest, authHeader, warnings);
            return new RequestExportModel(format, command, warnings);
        });

    private async Task<KeyValuePair<string, string>?> ExportAuthHeaderAsync(
        StraumrWorkspaceEntry workspace,
        Guid authId,
        bool includeSecrets,
        Dictionary<string, string> resolved,
        List<string> warnings,
        CancellationToken cancellationToken)
    {
        StraumrAuth auth;
        try
        {
            auth = await authService.GetAsync(workspace, authId, false, cancellationToken);
        }
        catch (StraumrException exception) when (exception.Reason is StraumrError.EntryNotFound or StraumrError.CorruptEntry)
        {
            warnings.Add("The request's auth could not be read, so no auth header was exported.");
            return null;
        }

        string placeholder = "{{auth:" + auth.Name + "}}";
        StraumrAuthConfig? config = await ResolveAuthReferencesAsync(workspace, auth.Config, resolved, warnings, cancellationToken);
        return config switch
        {
            BearerAuthConfig bearer when includeSecrets && string.IsNullOrWhiteSpace(bearer.Token) => null,
            BearerAuthConfig bearer => Authorization(bearer.Prefix, includeSecrets ? bearer.Token : placeholder),
            BasicAuthConfig basic => Authorization("Basic", includeSecrets
                ? Convert.ToBase64String(Encoding.UTF8.GetBytes($"{basic.Username}:{basic.Password}"))
                : placeholder),
            OAuth2Config oauth => Authorization(oauth.Token?.TokenType, includeSecrets
                ? StoredCredential(oauth.Token is { IsExpired: false } ? oauth.Token.AccessToken : null, auth, placeholder, warnings)
                : placeholder),
            CustomAuthConfig custom => new KeyValuePair<string, string>(custom.ApplyHeaderName,
                custom.ApplyHeaderTemplate.Replace(CustomAuthConfig.ValuePlaceholder, includeSecrets
                    ? StoredCredential(custom.CachedValue, auth, placeholder, warnings)
                    : placeholder)),
            _ => null
        };
    }

    private static string StoredCredential(string? value, StraumrAuth auth, string placeholder, List<string> warnings)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        warnings.Add($"Auth '{auth.Name}' has no valid stored credential; send the request once to fetch one. {placeholder} was exported in its place.");
        return placeholder;
    }

    private static KeyValuePair<string, string> Authorization(string? scheme, string credential) =>
        new("Authorization", $"{(string.IsNullOrWhiteSpace(scheme) ? "Bearer" : scheme)} {credential}");
}
