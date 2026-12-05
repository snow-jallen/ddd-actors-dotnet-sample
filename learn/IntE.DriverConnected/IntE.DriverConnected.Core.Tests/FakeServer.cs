using System.Net;
using System.Text;

namespace IntE.DriverConnected.Core.Tests;

/// <summary>
/// Ohmline's server as the tests play it: an <see cref="HttpMessageHandler"/> that answers each
/// request with the next queued answer and remembers what it was sent. It can also fail the way
/// a phone sees failures: no route, or no answer at all.
/// </summary>
internal sealed class FakeServer : HttpMessageHandler
{
    private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> _answers = new();

    public List<(HttpMethod Method, string Path, string? Body)> Requests { get; } = [];

    public HttpClient Client(TimeSpan? timeout = null) => new(this)
    {
        BaseAddress = new Uri("http://10.0.2.2:5180/"),
        Timeout = timeout ?? TimeSpan.FromSeconds(15),
    };

    public FakeServer Answers(
        HttpStatusCode status, string? body = null, string mediaType = "application/json")
    {
        _answers.Enqueue(_ => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = body is null ? null : new StringContent(body, Encoding.UTF8, mediaType),
        }));
        return this;
    }

    public FakeServer IsUnreachable()
    {
        _answers.Enqueue(_ => throw new HttpRequestException(
            HttpRequestError.ConnectionError, "Network is unreachable"));
        return this;
    }

    /// <summary>Takes the request and never answers, as a server behind a dead link does.</summary>
    public FakeServer NeverAnswers()
    {
        _answers.Enqueue(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("Unreachable: the delay never ends.");
        });
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.Method, request.RequestUri!.PathAndQuery, body));
        return await _answers.Dequeue()(cancellationToken);
    }
}
