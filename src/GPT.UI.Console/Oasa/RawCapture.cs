using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Web;

namespace GPT.UI.Console.Oasa;

/// <summary>
/// An <see cref="HttpMessageHandler"/> that saves every successful response body
/// to <c>{Directory}/{act}/{p1}_{p2}_{p3}.json</c>, as the api returned it (indented).
/// Does nothing while <see cref="Directory"/> is null.
/// </summary>
public sealed class RawCapture : DelegatingHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public RawCapture() : base(new HttpClientHandler())
    {
    }

    /// <summary>
    /// The directory to write to, null disables the capture.
    /// </summary>
    public string? Directory { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        if (Directory is not { } directory || !response.IsSuccessStatusCode || request.RequestUri is not { } uri)
        {
            return response;
        }

        // Read the body once, save it and give the caller a fresh copy.
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var content = new ByteArrayContent(body);
        foreach (var header in response.Content.Headers)
        {
            content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        response.Content = content;

        await Save(directory, uri, body, cancellationToken);
        return response;
    }

    private static async Task Save(string directory, Uri uri, byte[] body, CancellationToken cancellationToken)
    {
        var query = HttpUtility.ParseQueryString(uri.Query);
        var act = Sanitize(query["act"] ?? "unknown");
        var parameters = string.Join('_', new[] { "p1", "p2", "p3" }
            .Select(name => query[name])
            .Where(static value => value is not null)
            .Select(static value => Sanitize(value!)));

        var folder = Path.Combine(directory, act);
        System.IO.Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, (parameters.Length == 0 ? act : parameters) + ".json");

        byte[] output;
        try
        {
            using var document = JsonDocument.Parse(body);
            output = JsonSerializer.SerializeToUtf8Bytes(document.RootElement, JsonOptions);
        }
        catch (JsonException)
        {
            output = body;
        }

        await File.WriteAllBytesAsync(path, output, cancellationToken);
    }

    private static string Sanitize(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            sb.Append(Path.GetInvalidFileNameChars().Contains(c) ? '-' : c);
        }
        return sb.ToString();
    }
}
