using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MassTransit.Testing;
using Shared.Contracts.Events;
using Xunit;

namespace ProductService.IntegrationTests.Endpoints;

public class ProductEndpointTests : IClassFixture<ProductServiceFactory>
{
    private readonly HttpClient _client;
    private readonly ProductServiceFactory _factory;

    public ProductEndpointTests(ProductServiceFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetProducts_ShouldReturnOk()
    {
        // Act
        var response = await _client.GetAsync("/api/products");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateProduct_ShouldCreateProduct_AndPublishEvent()
    {
        // Arrange
        var request = new
        {
            Name = "Test Product",
            Code = "PROD-001",
            Description = "A test product for integration testing"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/products", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        // Verify event was published
        var published = await _factory.TestHarness.Published.Any<ProductCreated>();
        published.Should().BeTrue();
    }

    [Fact]
    public async Task GetProductById_ShouldReturnNotFound_WhenProductDoesNotExist()
    {
        // Act
        var response = await _client.GetAsync($"/api/products/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateProduct_ThenGetById_ShouldReturnCreatedProduct()
    {
        // Arrange
        var createRequest = new
        {
            Name = "Retrievable Product",
            Code = $"PROD-{Guid.NewGuid():N}".Substring(0, 20),
            Description = "Product to retrieve"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/products", createRequest);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateProductResponse>();
        createResult.Should().NotBeNull();

        // Act
        var getResponse = await _client.GetAsync($"/api/products/{createResult!.ProductId}");

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateProduct_ShouldUpdateProduct_AndPublishEvent()
    {
        // Arrange - Create product first
        var createRequest = new
        {
            Name = "Original Product",
            Code = $"UPD-{Guid.NewGuid():N}".Substring(0, 20),
            Description = "Original description"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/products", createRequest);
        createResponse.EnsureSuccessStatusCode();
        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateProductResponse>();

        var updateRequest = new
        {
            Name = "Updated Product",
            Code = createRequest.Code,
            Description = "Updated description"
        };

        // Act
        var updateResponse = await _client.PutAsJsonAsync($"/api/products/{createResult!.ProductId}", updateRequest);

        // Assert
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var published = await _factory.TestHarness.Published.Any<ProductUpdated>();
        published.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteProduct_ShouldDeleteProduct_AndPublishEvent()
    {
        // Arrange - Create product first
        var createRequest = new
        {
            Name = "Product to Delete",
            Code = $"DEL-{Guid.NewGuid():N}".Substring(0, 20),
            Description = "This product will be deleted"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/products", createRequest);
        createResponse.EnsureSuccessStatusCode();
        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateProductResponse>();

        // Act
        var deleteResponse = await _client.DeleteAsync($"/api/products/{createResult!.ProductId}");

        // Assert
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var published = await _factory.TestHarness.Published.Any<ProductDeleted>();
        published.Should().BeTrue();
    }

    private record CreateProductResponse(Guid ProductId);
}
