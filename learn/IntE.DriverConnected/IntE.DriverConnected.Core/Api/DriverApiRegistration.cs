using Microsoft.Extensions.DependencyInjection;

namespace IntE.DriverConnected.Core.Api;

/// <summary>How the head registers the typed client (section E.1).</summary>
public static class DriverApiRegistration
{
    /// <summary>
    /// How long the app waits for one answer before it says Ohmline cannot be reached.
    /// <see cref="HttpClient"/>'s own default is 100 seconds, far longer than a driver waits.
    /// </summary>
    public static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(15);

    public static IHttpClientBuilder AddDriverApi(this IServiceCollection services, Uri server) =>
        services.AddHttpClient<DriverApiClient>(http =>
        {
            http.BaseAddress = server;
            http.Timeout = AnswerTimeout;
            http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        });
}
