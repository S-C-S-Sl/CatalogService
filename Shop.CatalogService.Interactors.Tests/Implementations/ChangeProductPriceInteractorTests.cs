using Shop.CatalogService.Interactors.Implementations;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using NSubstitute;

namespace Shop.CatalogService.Interactors.Tests.Implementations;

public sealed class ChangeProductPriceInteractorTests
{
    private static readonly Guid ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IProductRepository productRepository = Substitute.For<IProductRepository>();
    private readonly ChangeProductPriceInteractor changeProductPriceInteractor;

    public ChangeProductPriceInteractorTests()
    {
        changeProductPriceInteractor = new ChangeProductPriceInteractor(productRepository, TestMappify.Create(Substitute.For<IProductIdGenerator>()));
    }

    [Fact]
    public async Task ExecuteAsync_ProductExists_ReplacesProductWithNewPriceAndKeepsMetadata()
    {
        var expectedId = ProductId;
        var expectedName = "Kaffee";
        var expectedDescription = "Gemahlen";
        var expectedPrice = 5.49m;
        var expectedProduct = new ProductDto(expectedId, expectedName, expectedDescription, expectedPrice);
        productRepository.GetAsync(expectedId, Arg.Any<CancellationToken>())
            .Returns(new Product(expectedId, expectedName, expectedDescription, new Price(4.99m)));
        productRepository.ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(true);

        var actualProduct = await changeProductPriceInteractor.ExecuteAsync(expectedId, new ChangeProductPriceRequest(expectedPrice));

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

        var actualProduct = await changeProductPriceInteractor.ExecuteAsync(ProductId, new ChangeProductPriceRequest(5.49m));

        Assert.True(actualProduct.IsNull);
        await productRepository.DidNotReceive().ReplaceAsync(Arg.Is<Product>(product => !product.IsNull), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_ProductWasRemovedWhileChanging_ReturnsNullObject()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>())
            .Returns(new Product(ProductId, "Kaffee", null, new Price(4.99m)));
        productRepository.ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(false);

        var actualProduct = await changeProductPriceInteractor.ExecuteAsync(ProductId, new ChangeProductPriceRequest(5.49m));

        Assert.True(actualProduct.IsNull);
    }
}
