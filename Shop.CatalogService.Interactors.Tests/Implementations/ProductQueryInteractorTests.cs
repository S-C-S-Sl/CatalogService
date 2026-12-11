using Shop.CatalogService.Interactors.Implementations;
using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using NSubstitute;

namespace Shop.CatalogService.Interactors.Tests.Implementations;

public sealed class ProductQueryInteractorTests
{
    private static readonly Guid ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IProductRepository productRepository = Substitute.For<IProductRepository>();
    private readonly ProductQueryInteractor productQueryInteractor;

    public ProductQueryInteractorTests()
    {
        productQueryInteractor = new ProductQueryInteractor(productRepository, TestMappify.Create(Substitute.For<IProductIdGenerator>()));
    }

    [Fact]
    public async Task GetAsync_ProductExists_ReturnsProductDto()
    {
        var expectedProduct = new ProductDto(ProductId, "Kaffee", "Gemahlen", 4.99m);
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>())
            .Returns(new Product(ProductId, "Kaffee", "Gemahlen", new Price(4.99m)));

        var actualProduct = await productQueryInteractor.GetAsync(ProductId);

        Assert.Equal(expectedProduct, actualProduct);
    }

    [Fact]
    public async Task GetAsync_ProductDoesNotExist_ReturnsNullObject()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>()).Returns(Product.None);

        var actualProduct = await productQueryInteractor.GetAsync(ProductId);

        Assert.True(actualProduct.IsNull);
    }

    [Fact]
    public async Task GetAllAsync_ProductsExist_ReturnsAllProductDtos()
    {
        var otherProductId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var storedProducts = new[]
        {
            new Product(ProductId, "Kaffee", null, new Price(4.99m)),
            new Product(otherProductId, "Tee", "Schwarz", new Price(3.50m))
        };
        var expectedProducts = new[]
        {
            new ProductDto(ProductId, "Kaffee", null, 4.99m),
            new ProductDto(otherProductId, "Tee", "Schwarz", 3.50m)
        };
        productRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(storedProducts.ToAsyncEnumerable());

        var actualProducts = await productQueryInteractor.GetAllAsync().ToListAsync();

        Assert.Equal(expectedProducts, actualProducts);
    }
}
