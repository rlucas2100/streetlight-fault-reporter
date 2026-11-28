using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using StreetlightReports.Services;

namespace StreetlightReports.Tests;

/// <summary>
/// Unit tests for the Nominatim client. A stub HttpMessageHandler stands in for the network,
/// so we can check the request we send and how we read the reply.
/// (Laravel equivalent: Http::fake().)
/// </summary>
public class StreetFinderTests
{
    private const string BalhamReply = """
        {
          "place_id": 1,
          "licence": "Data © OpenStreetMap contributors, ODbL 1.0. http://osm.org/copyright",
          "name": "Balham High Road",
          "address": { "road": "Balham High Road", "suburb": "Balham", "city": "London", "postcode": "SW12 9AZ" }
        }
        """;

    [Fact]
    public async Task It_asks_Nominatim_for_the_road_at_a_point_and_reads_the_reply()
    {
        var handler = new StubHandler(_ => Json(BalhamReply));
        var finder = CreateFinder(handler);

        var street = await finder.FindNearestStreetAsync(51.44399, -0.15226, CancellationToken.None);

        Assert.Equal(new NearestStreet("Balham High Road", "Balham"), street);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://nominatim.example/reverse?format=jsonv2&zoom=17&addressdetails=1&lat=51.444&lon=-0.1523",
            request.RequestUri!.ToString());
    }

    [Fact]
    public async Task Nearby_pins_share_one_cached_answer()
    {
        var handler = new StubHandler(_ => Json(BalhamReply));
        var finder = CreateFinder(handler);

        // Both round to (51.444, -0.1523), so only the first one goes to the network.
        await finder.FindNearestStreetAsync(51.44401, -0.15226, CancellationToken.None);
        await finder.FindNearestStreetAsync(51.44399, -0.15234, CancellationToken.None);

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task A_point_with_no_road_finds_nothing()
    {
        var finder = CreateFinder(new StubHandler(_ => Json("""{ "address": { "park": "Wandsworth Common" } }""")));

        Assert.Null(await finder.FindNearestStreetAsync(51.45, -0.165, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task A_failing_service_means_no_suggestion_rather_than_an_error(HttpStatusCode status)
    {
        var finder = CreateFinder(new StubHandler(_ => new HttpResponseMessage(status)));

        Assert.Null(await finder.FindNearestStreetAsync(51.45, -0.19, CancellationToken.None));
    }

    [Fact]
    public async Task The_registered_client_identifies_the_app_as_Nominatim_requires()
    {
        await using var app = new TestAppFactory();
        var factory = app.Services.GetRequiredService<IHttpClientFactory>();

        // A typed client is a named client, named after its interface.
        var client = factory.CreateClient(nameof(IStreetFinder));

        Assert.Equal("StreetlightReportsDemo/1.0", client.DefaultRequestHeaders.UserAgent.ToString());
        Assert.Equal(new Uri("https://nominatim.openstreetmap.org/"), client.BaseAddress);
    }

    private static NominatimStreetFinder CreateFinder(StubHandler handler) => new(
        new HttpClient(handler) { BaseAddress = new Uri("https://nominatim.example/") },
        new MemoryCache(new MemoryCacheOptions()),
        NullLogger<NominatimStreetFinder>.Instance);

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }
}
