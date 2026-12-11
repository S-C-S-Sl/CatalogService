using System.Text.Json;
using Shop.CatalogService.Interactors.Responses;

namespace Shop.CatalogService.Interactors.Tests.Responses;

public sealed class ProductDtoTests
{
    [Fact]
    public void None_NullObject_IsMarkedAsNull()
    {
        var actualProduct = ProductDto.None;

        Assert.True(actualProduct.IsNull);
    }

    [Fact]
    public void Constructor_ProductWithValues_IsNotMarkedAsNull()
    {
        var actualProduct = new ProductDto(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Kaffee", null, 4.99m);

        Assert.False(actualProduct.IsNull);
    }

    [Fact]
    public void Serialize_ProductWithValues_DoesNotContainTheNullFlag()
    {
        var unexpectedPropertyName = "isNull";
        var product = new ProductDto(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Kaffee", null, 4.99m);

        var actualJson = JsonSerializer.Serialize(product, JsonSerializerOptions.Web);

        Assert.DoesNotContain(unexpectedPropertyName, actualJson, StringComparison.OrdinalIgnoreCase);
    }
}
