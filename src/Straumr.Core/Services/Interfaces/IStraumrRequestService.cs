namespace Straumr.Core.Services.Interfaces;

public interface IStraumrRequestService
{
    Task<StraumrVariable> RefreshVariableAsync(StraumrWorkspaceEntry workspace, Guid id, CancellationToken cancellationToken = default);
    string PathFor(StraumrWorkspaceEntry workspace, Guid id);

    Task<IReadOnlyList<StraumrRequest>> ListAsync(
        StraumrWorkspaceEntry workspace,
        CancellationToken cancellationToken = default);

    Task<StraumrRequest> GetAsync(
        StraumrWorkspaceEntry workspace,
        Guid id,
        bool updateLastAccessed = false,
        CancellationToken cancellationToken = default);

    Task<StraumrRequest> GetAsync(
        StraumrWorkspaceEntry workspace,
        string name,
        bool updateLastAccessed = false,
        CancellationToken cancellationToken = default);

    Task<StraumrRequest> CreateAsync(
        StraumrWorkspaceEntry workspace,
        StraumrRequest request,
        CancellationToken cancellationToken = default);

    Task<StraumrRequest> CopyAsync(
        StraumrWorkspaceEntry source,
        Guid id,
        StraumrWorkspaceEntry destination,
        string name,
        CancellationToken cancellationToken = default);

    Task<StraumrRequest> SaveAsync(
        StraumrWorkspaceEntry workspace,
        StraumrRequest request,
        CancellationToken cancellationToken = default);

    Task StoreResponseAsync(
        StraumrWorkspaceEntry workspace,
        Guid id,
        StraumrStoredResponse? response,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StraumrStoredResponse>> GetResponseHistoryAsync(
        StraumrWorkspaceEntry workspace,
        Guid id,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        StraumrWorkspaceEntry workspace,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<(string ResolvedUrl, IReadOnlyList<string> Warnings)> ResolveUrlAsync(
        StraumrWorkspaceEntry workspace,
        StraumrRequest request,
        CancellationToken cancellationToken = default);

    Task<(string ResolvedUrl, IReadOnlyList<string> Warnings)> ResolveDisplayUrlAsync(
        StraumrWorkspaceEntry workspace,
        string url,
        bool keepSecrets,
        CancellationToken cancellationToken = default);

    Task<RequestExportModel> ExportAsync(
        StraumrWorkspaceEntry workspace,
        StraumrRequest request,
        RequestExportFormat format,
        bool includeSecrets,
        CancellationToken cancellationToken = default);

    Task<StraumrResponse> SendAsync(
        StraumrWorkspaceEntry workspace,
        StraumrRequest request,
        SendOptions? options = null,
        CancellationToken cancellationToken = default,
        IProgress<StraumrSendProgress>? progress = null);

    Task<string> SendAuthAsync(
        StraumrWorkspaceEntry workspace,
        StraumrAuth auth,
        CancellationToken cancellationToken = default);
}
