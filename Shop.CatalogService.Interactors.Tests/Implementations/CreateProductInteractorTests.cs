using Shop.CatalogService.Interactors.Implementations;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using NSubstitute.ExceptionExtensions;
using NSubstitute;

namespace Shop.CatalogService.Interactors.Tests.Implementations;

public sealed class CreateProductInteractorTests
{
    private static readonly Guid ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IProductRepository productRepository = Substitute.For<IProductRepository>();
    private readonly IProductEventPublisher productEventPublisher = Substitute.For<IProductEventPublisher>();
    private readonly IProductIdGenerator productIdGenerator = Substitute.For<IProductIdGenerator>();
    private readonly CreateProductInteractor createProductInteractor;

    public CreateProductInteractorTests()
    {
        createProductInteractor = new CreateProductInteractor(productRepository, productEventPublisher, TestMappify.Create(productIdGenerator));
    }

    [Fact]
    public async Task ExecuteAsync_RequestIsValid_StoresProductWithGeneratedId()
    {
        var expectedId = ProductId;
        var expectedName = "Kaffee";
        var expectedDescription = "Gemahlen";
        var expectedPrice = 4.99m;
        productIdGenerator.Generate().Returns(expectedId);
        var request = new CreateProductRequest(expectedName, expectedDescription, expectedPrice);

        await createProductInteractor.ExecuteAsync(request);

        await productRepository.Received(1).AddAsync(
            Arg.Is<Product>(product => product.Id == expectedId
                                       && product.Name == expectedName
                                       && product.Description == expectedDescription
                                       && product.Price.Amount == expectedPrice),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_RequestIsValid_PublishesProductCreatedEvent()
    {
        var expectedId = ProductId;
        var expectedName = "Kaffee";
        var expectedPrice = 4.99m;
        productIdGenerator.Generate().Returns(expectedId);
        var request = new CreateProductRequest(expectedName, "Gemahlen", expectedPrice);

        await createProductInteractor.ExecuteAsync(request);

        await productEventPublisher.Received(1).PublishCreatedAsync(
            Arg.Is<Product>(product => product.Id == expectedId
                                       && product.Name == expectedName
                                       && product.Price.Amount == expectedPrice),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_StoringFails_ThrowsExceptionAndPublishesNothing()
    {
        productIdGenerator.Generate().Returns(ProductId);
        productRepository.AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Speichern fehlgeschlagen"));
        var request = new CreateProductRequest("Kaffee", "Gemahlen", 4.99m);

        await Assert.ThrowsAsync<InvalidOperationException>(() => createProductInteractor.ExecuteAsync(request));

        await productEventPublisher.DidNotReceive().PublishCreatedAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_RequestIsValid_ReturnsTheSavedValues()
    {
        var expectedProduct = new ProductDto(ProductId, "Kaffee", "Gemahlen", 4.99m);
        productIdGenerator.Generate().Returns(ProductId);
        var request = new CreateProductRequest("Kaffee", "Gemahlen", 4.99m);

        var actualProduct = await createProductInteractor.ExecuteAsync(request);

        Assert.Equal(expectedProduct, actualProduct);
    }
}
