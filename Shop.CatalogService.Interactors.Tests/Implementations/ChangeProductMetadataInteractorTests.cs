using Shop.CatalogService.Interactors.Implementations;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using NSubstitute;

namespace Shop.CatalogService.Interactors.Tests.Implementations;

public sealed class ChangeProductMetadataInteractorTests
{
    private static readonly Guid ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IProductRepository productRepository = Substitute.For<IProductRepository>();
    private readonly ChangeProductMetadataInteractor changeProductMetadataInteractor;

    public ChangeProductMetadataInteractorTests()
    {
        changeProductMetadataInteractor = new ChangeProductMetadataInteractor(productRepository, TestMappify.Create(Substitute.For<IProductIdGenerator>()));
    }

    [Fact]
    public async Task ExecuteAsync_ProductExists_ReplacesProductWithNewMetadataAndKeepsPrice()
    {
        var expectedId = ProductId;
        var expectedName = "Tee";
        var expectedDescription = "Schwarz";
        var expectedPrice = 4.99m;
        var expectedProduct = new ProductDto(expectedId, expectedName, expectedDescription, expectedPrice);
        productRepository.GetAsync(expectedId, Arg.Any<CancellationToken>())
            .Returns(new Product(expectedId, "Kaffee", "Gemahlen", new Price(expectedPrice)));
        productRepository.ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(true);

        var actualProduct = await changeProductMetadataInteractor.ExecuteAsync(expectedId, new UpdateProductMetadataRequest(expectedName, expectedDescription));

        Assert.Equal(expectedProduct, actualProduct);
        await productRepository.Received(1).ReplaceAsync(
            Arg.Is<Product>(product => product.Id == expectedId
                                       && product.Name == expectedName
                                       && product.Description == expectedDescription
                                       && product.Price.Amount == expectedPrice),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_ProductDoesNotExist_ReturnsNullObjectAndStoresNoProduct()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>()).Returns(Product.None);

        var actualProduct = await changeProductMetadataInteractor.ExecuteAsync(ProductId, new UpdateProductMetadataRequest("Tee", null));

        Assert.True(actualProduct.IsNull);
        await productRepository.DidNotReceive().ReplaceAsync(Arg.Is<Product>(product => !product.IsNull), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_NameIsMissing_ThrowsExceptionAndStoresNothing()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>())
            .Returns(new Product(ProductId, "Kaffee", "Gemahlen", new Price(4.99m)));

        await Assert.ThrowsAsync<ArgumentException>(() => changeProductMetadataInteractor.ExecuteAsync(ProductId, new UpdateProductMetadataRequest(" ", null)));

        await productRepository.DidNotReceive().ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
    }
}
