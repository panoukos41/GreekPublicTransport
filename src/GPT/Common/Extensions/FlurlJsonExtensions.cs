using GPT.Common.Serialization;
using System.Text.Json;

namespace Flurl.Http;

public static class FlurlJsonExtensions
{
    /// <summary>
    /// Sends the request and deserializes the json body, <see langword="null"/> when the body is a json null.
    /// </summary>
    /// <remarks>
    /// A request that fails on the network (a dropped or corrupted TLS connection, a timeout), or that OASA
    /// answers with a server error or 403, is sent again up to <paramref name="attempts"/> times in total,
    /// OASA drops requests now and then. Other client errors and a cancellation are not retried.
    /// </remarks>
    /// <typeparam name="T">The type to deserialize to.</typeparam>
    /// <param name="options">Defaults to <see cref="Options.Json"/>.</param>
    /// <param name="attempts">How many times the request is sent at most.</param>
    /// <param name="gate">When given, the request waits for it and holds it until the body is read (and any retry is done).</param>
    public static async Task<T?> ReadJsonAsync<T>(this IFlurlRequest request, CancellationToken cancellationToken = default, JsonSerializerOptions? options = null, int attempts = 3, SemaphoreSlim? gate = null)
    {
        if (gate is not null) await gate.WaitAsync(cancellationToken);
        try
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await using var stream = await request.GetStreamAsync(cancellationToken: cancellationToken);
                    return await JsonSerializer.DeserializeAsync<T>(stream, options ?? Options.Json, cancellationToken);
                }
                catch (Exception ex) when (attempt < attempts && IsTransient(ex, cancellationToken))
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(400 * attempt), cancellationToken);
                }
            }
        }
        finally
        {
            gate?.Release();
        }
    }

    private static bool IsTransient(Exception ex, CancellationToken cancellationToken) =>
        !cancellationToken.IsCancellationRequested
        && ex is not OperationCanceledException
        && ex is not FlurlHttpException { StatusCode: >= 400 and < 500 and not 403 and not 429 };
}
