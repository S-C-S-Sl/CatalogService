using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace CatalogService.Interactors.Tests;

public sealed class ProductInteractorTests
{
    private static readonly Guid ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IProductRepository productRepository = Substitute.For<IProductRepository>();
    private readonly IProductEventPublisher productEventPublisher = Substitute.For<IProductEventPublisher>();
    private readonly IProductIdGenerator productIdGenerator = Substitute.For<IProductIdGenerator>();
    private readonly ProductInteractor productInteractor;

    public ProductInteractorTests()
    {
        var services = new ServiceCollection();
        services.AddSingleton(productIdGenerator);
        services.AddMappify();
        services.AddMappifyProfile<ProductMappingProfile>();
        var mappify = services.BuildServiceProvider().GetRequiredService<IMappify>();

        productInteractor = new ProductInteractor(productRepository, productEventPublisher, mappify);
    }

    [Fact]
    public async Task CreateAsync_RequestIsValid_StoresProductWithGeneratedId()
    {
        var expectedId = ProductId;
        var expectedName = "Kaffee";
        var expectedDescription = "Gemahlen";
        var expectedPrice = 4.99m;
        productIdGenerator.Generate().Returns(expectedId);
        var request = new CreateProductRequest(expectedName, expectedDescription, expectedPrice);

        await productInteractor.CreateAsync(request);

        await productRepository.Received(1).AddAsync(
            Arg.Is<Product>(product => product.Id == expectedId
                                       && product.Name == expectedName
                                       && product.Description == expectedDescription
                                       && product.Price.Amount == expectedPrice),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_RequestIsValid_PublishesProductCreatedEvent()
    {
        var expectedId = ProductId;
        var expectedName = "Kaffee";
        var expectedPrice = 4.99m;
        productIdGenerator.Generate().Returns(expectedId);
        var request = new CreateProductRequest(expectedName, "Gemahlen", expectedPrice);

        await productInteractor.CreateAsync(request);

        await productEventPublisher.Received(1).PublishCreatedAsync(
            Arg.Is<Product>(product => product.Id == expectedId
                                       && product.Name == expectedName
                                       && product.Price.Amount == expectedPrice),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_StoringFails_ThrowsExceptionAndPublishesNothing()
    {
        productIdGenerator.Generate().Returns(ProductId);
        productRepository.AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Speichern fehlgeschlagen"));
        var request = new CreateProductRequest("Kaffee", "Gemahlen", 4.99m);

        await Assert.ThrowsAsync<InvalidOperationException>(() => productInteractor.CreateAsync(request));

        await productEventPublisher.DidNotReceive().PublishCreatedAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_RequestIsValid_ReturnsTheSavedValues()
    {
        var expectedProduct = new ProductDto(ProductId, "Kaffee", "Gemahlen", 4.99m);
        productIdGenerator.Generate().Returns(ProductId);
        var request = new CreateProductRequest("Kaffee", "Gemahlen", 4.99m);

        var actualProduct = await productInteractor.CreateAsync(request);

        Assert.Equal(expectedProduct, actualProduct);
    }

    [Fact]
    public async Task GetAsync_ProductExists_ReturnsProductDto()
    {
        var expectedProduct = new ProductDto(ProductId, "Kaffee", "Gemahlen", 4.99m);
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>())
            .Returns(new Product(ProductId, "Kaffee", "Gemahlen", new Price(4.99m)));

        var actualProduct = await productInteractor.GetAsync(ProductId);

        Assert.Equal(expectedProduct, actualProduct);
    }

    [Fact]
    public async Task GetAsync_ProductDoesNotExist_ReturnsNull()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>()).Returns((Product?)null);

        var actualProduct = await productInteractor.GetAsync(ProductId);

        Assert.Null(actualProduct);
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

        var actualProducts = await productInteractor.GetAllAsync().ToListAsync();

        Assert.Equal(expectedProducts, actualProducts);
    }

    [Fact]
    public async Task ChangeMetadataAsync_ProductExists_ReplacesProductWithNewMetadataAndKeepsPrice()
    {
        var expectedId = ProductId;
        var expectedName = "Tee";
        var expectedDescription = "Schwarz";
        var expectedPrice = 4.99m;
        var expectedProduct = new ProductDto(expectedId, expectedName, expectedDescription, expectedPrice);
        productRepository.GetAsync(expectedId, Arg.Any<CancellationToken>())
            .Returns(new Product(expectedId, "Kaffee", "Gemahlen", new Price(expectedPrice)));
        productRepository.ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(true);

        var actualProduct = await productInteractor.ChangeMetadataAsync(expectedId, new UpdateProductMetadataRequest(expectedName, expectedDescription));

        Assert.Equal(expectedProduct, actualProduct);
        await productRepository.Received(1).ReplaceAsync(
            Arg.Is<Product>(product => product.Id == expectedId
                                       && product.Name == expectedName
                                       && product.Description == expectedDescription
                                       && product.Price.Amount == expectedPrice),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeMetadataAsync_ProductDoesNotExist_ReturnsNullAndStoresNothing()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>()).Returns((Product?)null);

        var actualProduct = await productInteractor.ChangeMetadataAsync(ProductId, new UpdateProductMetadataRequest("Tee", null));

        Assert.Null(actualProduct);
        await productRepository.DidNotReceive().ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePriceAsync_ProductExists_ReplacesProductWithNewPriceAndKeepsMetadata()
    {
        var expectedId = ProductId;
        var expectedName = "Kaffee";
        var expectedDescription = "Gemahlen";
        var expectedPrice = 5.49m;
        var expectedProduct = new ProductDto(expectedId, expectedName, expectedDescription, expectedPrice);
        productRepository.GetAsync(expectedId, Arg.Any<CancellationToken>())
            .Returns(new Product(expectedId, expectedName, expectedDescription, new Price(4.99m)));
        productRepository.ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(true);

        var actualProduct = await productInteractor.ChangePriceAsync(expectedId, new ChangeProductPriceRequest(expectedPrice));

        Assert.Equal(expectedProduct, actualProduct);
        await productRepository.Received(1).ReplaceAsync(
            Arg.Is<Product>(product => product.Id == expectedId
                                       && product.Name == expectedName
                                       && product.Description == expectedDescription
                                       && product.Price.Amount == expectedPrice),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePriceAsync_ProductDoesNotExist_ReturnsNullAndStoresNothing()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>()).Returns((Product?)null);

        var actualProduct = await productInteractor.ChangePriceAsync(ProductId, new ChangeProductPriceRequest(5.49m));

        Assert.Null(actualProduct);
        await productRepository.DidNotReceive().ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePriceAsync_ProductWasRemovedWhileChanging_ReturnsNull()
    {
        productRepository.GetAsync(ProductId, Arg.Any<CancellationToken>())
            .Returns(new Product(ProductId, "Kaffee", null, new Price(4.99m)));
        productRepository.ReplaceAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(false);

        var actualProduct = await productInteractor.ChangePriceAsync(ProductId, new ChangeProductPriceRequest(5.49m));

        Assert.Null(actualProduct);
    }

    [Fact]
    public async Task DeleteAsync_ProductExisted_ReturnsTrue()
    {
        productRepository.DeleteAsync(ProductId, Arg.Any<CancellationToken>()).Returns(true);

        var actualWasDeleted = await productInteractor.DeleteAsync(ProductId);

        Assert.True(actualWasDeleted);
    }

    [Fact]
    public async Task DeleteAsync_ProductDidNotExist_ReturnsFalse()
    {
        productRepository.DeleteAsync(ProductId, Arg.Any<CancellationToken>()).Returns(false);

        var actualWasDeleted = await productInteractor.DeleteAsync(ProductId);

        Assert.False(actualWasDeleted);
    }
}
