using IntE.DriverConnected.Core.Api;
using Microsoft.Extensions.DependencyInjection;

namespace IntE.DriverConnected.Core.Tests.Api;

public sealed class DriverApiRegistrationTests
{
    [Fact]
    public void Given_the_emulator_address_then_the_typed_client_uses_it_with_the_app_timeout()
    {
        var services = new ServiceCollection();
        services.AddDriverApi(new Uri("http://10.0.2.2:5180/"));
        using var provider = services.BuildServiceProvider();

        var http = provider.GetRequiredService<IHttpClientFactory>()
            .CreateClient(nameof(DriverApiClient));

        http.BaseAddress.ShouldBe(new Uri("http://10.0.2.2:5180/"));
        http.Timeout.ShouldBe(TimeSpan.FromSeconds(15));
        provider.GetRequiredService<DriverApiClient>()
            .ShouldNotBeSameAs(provider.GetRequiredService<DriverApiClient>());
    }
}
