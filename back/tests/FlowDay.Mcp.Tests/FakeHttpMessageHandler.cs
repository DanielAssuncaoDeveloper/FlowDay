using System.Net;
using System.Text;

namespace FlowDay.Mcp.Tests;

public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    public Queue<HttpResponseMessage> Responses { get; } = new();

    public List<HttpRequestMessage> Requests { get; } = [];

    public Exception? ExceptionToThrow { get; set; }

    /// <summary>
    /// Grava o request e devolve a próxima resposta enfileirada.
    /// </summary>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests.Add(Clone(request));
        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        if (Responses.Count == 0)
        {
            throw new InvalidOperationException("No fake HTTP response was queued.");
        }

        return Task.FromResult(Responses.Dequeue());
    }

    /// <summary>
    /// Cria uma resposta JSON com o status informado.
    /// </summary>
    public static HttpResponseMessage Json(HttpStatusCode status, string json)
        => new(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private static HttpRequestMessage Clone(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);
        if (request.Content is not null)
        {
            var body = request.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            clone.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        return clone;
    }
}
