using System.Diagnostics;
using System.Text;

namespace Straumr.Core.Extensions;

public static class HttpExtensions
{
    private const int ProgressChunkSize = 81920;
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(100);

    public static async Task<StraumrResponse> WithMetrics(
        this Task<HttpResponseMessage> requestTask,
        CancellationToken cancellationToken = default,
        IProgress<StraumrSendProgress>? progress = null)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using HttpResponseMessage response = await requestTask;
            TimeSpan timeToHeaders = stopwatch.Elapsed;
            byte[] raw = progress is null
                ? await response.Content.ReadAsByteArrayAsync(cancellationToken)
                : await ReadWithProgressAsync(response.Content, progress, cancellationToken);
            stopwatch.Stop();
            string body = DecodeBody(raw, response.Content.Headers.ContentType?.CharSet);

            Dictionary<string, IEnumerable<string>> headers = new();
            foreach (KeyValuePair<string, IEnumerable<string>> h in response.Headers)
            {
                headers[h.Key] = h.Value.ToArray();
            }

            foreach (KeyValuePair<string, IEnumerable<string>> h in response.Content.Headers)
            {
                headers[h.Key] = h.Value.ToArray();
            }

            return new StraumrResponse
            {
                StatusCode = response.StatusCode,
                Sent = DateTimeOffset.UtcNow,
                Duration = stopwatch.Elapsed,
                TimeToHeaders = timeToHeaders,
                BodyDownloadDuration = stopwatch.Elapsed - timeToHeaders,
                Content = body,
                RawContent = raw,
                Exception = null,
                ResponseHeaders = headers,
                ReasonPhrase = response.ReasonPhrase,
                HttpVersion = response.Version
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new StraumrResponse
            {
                Content = null,
                RawContent = null,
                Sent = DateTimeOffset.UtcNow,
                Duration = stopwatch.Elapsed,
                Exception = ex,
                StatusCode = null
            };
        }
    }

    private static async Task<byte[]> ReadWithProgressAsync(HttpContent content, IProgress<StraumrSendProgress> progress,
        CancellationToken cancellationToken)
    {
        long? length = content.Headers.ContentLength;
        progress.Report(StraumrSendProgress.ReceivingBody(0, length));
        await using Stream stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream(length is > 0 and < int.MaxValue ? (int)length.Value : 0);
        byte[] chunk = new byte[ProgressChunkSize];
        long reported = Stopwatch.GetTimestamp();
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (Stopwatch.GetElapsedTime(reported) >= ProgressInterval)
            {
                reported = Stopwatch.GetTimestamp();
                progress.Report(StraumrSendProgress.ReceivingBody(buffer.Length, length));
            }
        }

        progress.Report(StraumrSendProgress.ReceivingBody(buffer.Length, length));
        return buffer.ToArray();
    }

    private static string DecodeBody(byte[] raw, string? charset)
    {
        if (raw.Length == 0)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(charset))
        {
            try
            {
                var encoding = Encoding.GetEncoding(charset);
                return encoding.GetString(raw);
            }
            catch (ArgumentException)
            {
            }
        }

        return Encoding.UTF8.GetString(raw);
    }
}
