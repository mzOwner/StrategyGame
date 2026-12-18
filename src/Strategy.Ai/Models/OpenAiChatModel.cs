using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Strategy.Ai.Models;

/// <summary>
/// Calls a chat model that speaks the OpenAI chat-completions protocol.
/// The API key stays in the request header and is not written into the order text.
/// Temperature is 0.4 so the same position is not one frozen line. The match still rejects an illegal order.
/// </summary>
public sealed class OpenAiChatModel : IBattleModel, IDisposable
{
    private const int MaxResponseBytes = 64 * 1024;
    private const int MaxRequestBytes = 256 * 1024;
    private const int MaxOutputTokens = 256;

    private readonly HttpClient _client;
    private readonly Uri _endpoint;
    private readonly string _model;
    private readonly bool _ownsClient;

    /// <summary>
    /// Creates a client for one chat-completions endpoint.
    /// The handler should not follow redirects. <see cref="TryFromEnvironment"/> turns redirects off.
    /// </summary>
    public OpenAiChatModel(HttpMessageHandler handler, Uri endpoint, string apiKey, string model)
        : this(handler, endpoint, apiKey, model, ownsClient: false)
    {
    }

    private OpenAiChatModel(HttpMessageHandler handler, Uri endpoint, string apiKey, string model, bool ownsClient)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        _endpoint = endpoint;
        _model = model;
        _ownsClient = ownsClient;
        _client = new HttpClient(handler, disposeHandler: ownsClient)
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    /// <summary>
    /// Builds a client from <c>STRATEGY_AI_API_KEY</c>, <c>STRATEGY_AI_BASE_URL</c>, and <c>STRATEGY_AI_MODEL</c>.
    /// Returns null when the key is missing or the URL is not a hosted HTTPS endpoint or localhost.
    /// </summary>
    public static OpenAiChatModel? TryFromEnvironment()
    {
        string? apiKey = Environment.GetEnvironmentVariable("STRATEGY_AI_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        string baseUrl = Environment.GetEnvironmentVariable("STRATEGY_AI_BASE_URL") ?? "https://api.openai.com/v1";
        string model = Environment.GetEnvironmentVariable("STRATEGY_AI_MODEL") ?? "gpt-4o-mini";
        if (!TryEndpoint(baseUrl, out Uri? endpoint))
        {
            return null;
        }

        var handler = new HttpClientHandler { AllowAutoRedirect = false };
        return new OpenAiChatModel(handler, endpoint, apiKey, model, ownsClient: true);
    }

    /// <inheritdoc />
    public string Complete(string system, string user)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(system);
        ArgumentException.ThrowIfNullOrWhiteSpace(user);
        string body = JsonSerializer.Serialize(new
        {
            model = _model,
            temperature = 0.4,
            max_tokens = MaxOutputTokens,
            messages = new object[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            }
        });
        if (Encoding.UTF8.GetByteCount(body) > MaxRequestBytes)
        {
            throw new InvalidOperationException("The briefing is too large to send.");
        }

        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint) { Content = content };
        using HttpResponseMessage response = _client.Send(request);
        using Stream stream = response.Content.ReadAsStream();
        string payload = ReadLimited(stream);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"The model returned {(int)response.StatusCode}.");
        }

        ChatResponse? parsed = JsonSerializer.Deserialize<ChatResponse>(payload, Json);
        string? text = parsed?.Choices?.FirstOrDefault()?.Message?.Content;
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("The model returned no order.");
        }

        return text;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsClient)
        {
            _client.Dispose();
        }
    }

    public static bool TryEndpoint(string baseUrl, out Uri endpoint)
    {
        endpoint = null!;
        if (!Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo) || IsBlockedHost(uri.Host))
        {
            return false;
        }

        bool local = uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host == "127.0.0.1"
            || uri.Host == "::1";
        if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && local))
        {
            return false;
        }

        string path = uri.AbsolutePath.TrimEnd('/');
        if (!path.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            path += "/chat/completions";
        }

        var builder = new UriBuilder(uri)
        {
            Path = path,
            Query = string.Empty,
            Fragment = string.Empty
        };
        endpoint = builder.Uri;
        return true;
    }

    private static string ReadLimited(Stream stream)
    {
        using var limited = new MemoryStream();
        var buffer = new byte[4096];
        int total = 0;
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            total += read;
            if (total > MaxResponseBytes)
            {
                throw new InvalidOperationException("The model response is too large.");
            }

            limited.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(limited.GetBuffer(), 0, (int)limited.Length);
    }

    private static bool IsBlockedHost(string host)
    {
        if (host.Equals("metadata.google.internal", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!IPAddress.TryParse(host, out IPAddress? address))
        {
            return false;
        }

        if (IPAddress.IsLoopback(address))
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6 && address.IsIPv6LinkLocal)
        {
            return true;
        }

        byte[] bytes = address.GetAddressBytes();
        if (bytes.Length != 4)
        {
            return false;
        }

        bool linkLocal = bytes[0] == 169 && bytes[1] == 254;
        bool unspecified = bytes[0] == 0;
        return linkLocal || unspecified;
    }

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 16
    };

    private sealed class ChatResponse
    {
        public List<Choice>? Choices { get; set; }
    }

    private sealed class Choice
    {
        public MessageBody? Message { get; set; }
    }

    private sealed class MessageBody
    {
        public string? Content { get; set; }
    }
}
