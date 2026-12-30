using System.Net.Http.Json;
using System.Text.Json;
using Exploration.Application.TourExecuting;
using Exploration.Application.UserPositioning;
using Payment.Application.ProductCatalog;
using Payment.Application.Products;
using Payment.Domain.Products;
using Shared.Domain;

namespace Games.Tests.Integration;

// Games cannot seed Payment or Exploration, so use their endpoints with the free demo tour.
internal sealed class DemoTourScenario
{
    private const string SessionsUrl = "/api/exploration/tour-executions";
    private const string PositionUrl = "/api/exploration/user-positions/mine";
    private readonly JsonSerializerOptions _jsonOptions;

    public DemoTourScenario(JsonSerializerOptions jsonOptions)
    {
        _jsonOptions = jsonOptions;
    }

    public async Task<Guid> BuyAsync(HttpClient client)
    {
        var catalog = await client.GetFromJsonAsync<PageResult<ProductDto>>("/api/payment/products", _jsonOptions);
        var tour = catalog!.Items.Single(product => product.Type == ProductType.Tour && product.Price == 0m);
        using var added = await client.PostAsJsonAsync("/api/payment/cart/items",
            new ProductReferenceDto(ProductType.Tour, tour.EntityId), _jsonOptions);
        added.EnsureSuccessStatusCode();
        using var checkout = await client.PostAsync("/api/payment/cart/checkout", null);
        checkout.EnsureSuccessStatusCode();
        return tour.EntityId;
    }

    public async Task<Guid> StartAsync(HttpClient client, Guid tourId)
    {
        await SavePositionAsync(client, 45.2517, 19.8647);
        using var started = await client.PostAsJsonAsync(SessionsUrl, new StartTourExecutionDto(tourId), _jsonOptions);
        started.EnsureSuccessStatusCode();
        return await started.Content.ReadFromJsonAsync<Guid>(_jsonOptions);
    }

    public async Task<Guid> CompleteAsync(HttpClient client, Guid tourId)
    {
        var sessionId = await StartAsync(client, tourId);
        var session = await client.GetFromJsonAsync<TourExecutionDto>($"{SessionsUrl}/{sessionId}", _jsonOptions);
        foreach (var keypoint in session!.Keypoints)
        {
            await SavePositionAsync(client, keypoint.Location.Latitude, keypoint.Location.Longitude);
            using var reached = await client.PostAsync($"{SessionsUrl}/{sessionId}/position-checks", null);
            reached.EnsureSuccessStatusCode();
        }

        using var completed = await client.PostAsync($"{SessionsUrl}/{sessionId}/complete", null);
        completed.EnsureSuccessStatusCode();
        return sessionId;
    }

    public async Task AbandonAsync(HttpClient client, Guid sessionId)
    {
        using var abandoned = await client.PostAsync($"{SessionsUrl}/{sessionId}/abandon", null);
        abandoned.EnsureSuccessStatusCode();
    }

    private async Task SavePositionAsync(HttpClient client, double latitude, double longitude)
    {
        using var saved = await client.PutAsJsonAsync(PositionUrl, new SaveCurrentPositionDto(latitude, longitude), _jsonOptions);
        saved.EnsureSuccessStatusCode();
    }
}
