using System.Text.Json;
using Straumr.Core.Configuration;
using Straumr.Core.Exceptions;

namespace Straumr.Core.Services;

public partial class StraumrRequestService
{
    public async Task<IReadOnlyList<StraumrStoredResponse>> GetResponseHistoryAsync(
        StraumrWorkspaceEntry workspace,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (settingsService.ResponseHistory <= 0)
        {
            return [];
        }

        List<StraumrStoredResponse> history = await ReadHistoryAsync(HistoryPath(workspace, id), cancellationToken);
        return history.Count > settingsService.ResponseHistory ? history[..settingsService.ResponseHistory] : history;
    }

    private async Task AppendHistoryAsync(
        StraumrWorkspaceEntry workspace,
        Guid id,
        StraumrStoredResponse response,
        CancellationToken cancellationToken)
    {
        int capacity = settingsService.ResponseHistory;
        if (capacity <= 0)
        {
            return;
        }

        string path = HistoryPath(workspace, id);
        List<StraumrStoredResponse> history = await ReadHistoryAsync(path, cancellationToken);
        if (history.Count > 0 && history[0].Sent == response.Sent)
        {
            return;
        }

        history.Insert(0, response);
        if (history.Count > capacity)
        {
            history.RemoveRange(capacity, history.Count - capacity);
        }

        await fileService.WriteGenericAsync(
            path, history, StraumrJsonContext.Default.ListStraumrStoredResponse, cancellationToken);
    }

    private async Task<List<StraumrStoredResponse>> ReadHistoryAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return await fileService.ReadGenericAsync(
                path, StraumrJsonContext.Default.ListStraumrStoredResponse, cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or StraumrException)
        {
            return [];
        }
    }

    private void DeleteHistory(StraumrWorkspaceEntry workspace, Guid id)
    {
        string path = HistoryPath(workspace, id);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string HistoryPath(StraumrWorkspaceEntry workspace, Guid id) =>
        Path.Combine(settingsService.ResponsesDirectory, workspace.Id.ToString(), id + ".json");
}
