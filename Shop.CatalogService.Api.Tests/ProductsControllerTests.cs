using Shop.CatalogService.Api.Controllers;
using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Shop.CatalogService.Api.Tests;

/// <summary>Untersucht die Antworten des Controllers selbst: Statuscode, Inhalt und Verweis auf den neuen Eintrag.</summary>
public sealed class ProductsControllerTests
{
    private static readonly Guid ProductId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly ProductDto ExampleProduct = new(ProductId, "Kaffee", "Gemahlen", 4.99m);

    private readonly IProductQueryInteractor productQueryInteractor = Substitute.For<IProductQueryInteractor>();
    private readonly ICreateProductInteractor createProductInteractor = Substitute.For<ICreateProductInteractor>();
    private readonly IChangeProductMetadataInteractor changeProductMetadataInteractor = Substitute.For<IChangeProductMetadataInteractor>();
    private readonly IChangeProductPriceInteractor changeProductPriceInteractor = Substitute.For<IChangeProductPriceInteractor>();
    private readonly IDeleteProductInteractor deleteProductInteractor = Substitute.For<IDeleteProductInteractor>();
    private readonly ProductsController productsController;

    public ProductsControllerTests()
    {
        productsController = new ProductsController(
            productQueryInteractor,
            createProductInteractor,
            changeProductMetadataInteractor,
            changeProductPriceInteractor,
            deleteProductInteractor);
    }

    [Fact]
    public async Task GetAll_ProductsExist_ReturnsStatus200WithAllProducts()
    {
        var expectedStatusCode = StatusCodes.Status200OK;
        ProductDto[] expectedProducts = [ExampleProduct];
        productQueryInteractor.GetAllAsync(Arg.Any<CancellationToken>()).Returns(expectedProducts.ToAsyncEnumerable());

        var actualResponse = await productsController.GetAll(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, okResult.StatusCode);
        Assert.Equal(expectedProducts, Assert.IsAssignableFrom<IEnumerable<ProductDto>>(okResult.Value));
    }

    [Fact]
    public async Task GetAll_NoProductsExist_ReturnsStatus200WithEmptyList()
    {
        var expectedStatusCode = StatusCodes.Status200OK;
        ProductDto[] noProducts = [];
        productQueryInteractor.GetAllAsync(Arg.Any<CancellationToken>()).Returns(noProducts.ToAsyncEnumerable());

        var actualResponse = await productsController.GetAll(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, okResult.StatusCode);
        Assert.Empty(Assert.IsAssignableFrom<IEnumerable<ProductDto>>(okResult.Value));
    }

    [Fact]
    public async Task Get_ProductExists_ReturnsStatus200WithProduct()
    {
        var expectedStatusCode = StatusCodes.Status200OK;
        var expectedProduct = ExampleProduct;
        productQueryInteractor.GetAsync(ProductId, Arg.Any<CancellationToken>()).Returns(expectedProduct);

        var actualResponse = await productsController.Get(ProductId, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, okResult.StatusCode);
        Assert.Equal(expectedProduct, okResult.Value);
    }

    [Fact]
    public async Task Get_ProductDoesNotExist_ReturnsStatus404()
    {
        var expectedStatusCode = StatusCodes.Status404NotFound;
        productQueryInteractor.GetAsync(ProductId, Arg.Any<CancellationToken>()).Returns(ProductDto.None);

        var actualResponse = await productsController.Get(ProductId, CancellationToken.None);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, notFoundResult.StatusCode);
    }

    [Fact]
    public async Task Get_ProductIdRequested_AsksInteractorForThatProduct()
    {
        var expectedId = ProductId;
        using var cancellationTokenSource = new CancellationTokenSource();
        productQueryInteractor.GetAsync(expectedId, cancellationTokenSource.Token).Returns(ExampleProduct);

        await productsController.Get(expectedId, cancellationTokenSource.Token);

        await productQueryInteractor.Received(1).GetAsync(expectedId, cancellationTokenSource.Token);
    }

    [Fact]
    public async Task Create_RequestIsValid_ReturnsStatus201WithCreatedProduct()
    {
        var expectedStatusCode = StatusCodes.Status201Created;
        var expectedProduct = ExampleProduct;
        var request = new CreateProductRequest("Kaffee", "Gemahlen", 4.99m);
        createProductInteractor.ExecuteAsync(request, Arg.Any<CancellationToken>()).Returns(expectedProduct);

        var actualResponse = await productsController.Create(request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedAtRouteResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, createdResult.StatusCode);
        Assert.Equal(expectedProduct, createdResult.Value);
    }

    [Fact]
    public async Task Create_RequestIsValid_PointsLocationToNewProduct()
    {
        var expectedRouteName = nameof(ProductsController.Get);
        var expectedId = ProductId;
        var request = new CreateProductRequest("Kaffee", "Gemahlen", 4.99m);
        createProductInteractor.ExecuteAsync(request, Arg.Any<CancellationToken>()).Returns(ExampleProduct);

        var actualResponse = await productsController.Create(request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedAtRouteResult>(actualResponse.Result);
        Assert.Equal(expectedRouteName, createdResult.RouteName);
        Assert.Equal(expectedId, createdResult.RouteValues!["id"]);
    }

    [Fact]
    public async Task Create_RequestIsValid_PassesRequestToInteractor()
    {
        var expectedRequest = new CreateProductRequest("Kaffee", "Gemahlen", 4.99m);
        createProductInteractor.ExecuteAsync(expectedRequest, Arg.Any<CancellationToken>()).Returns(ExampleProduct);

        await productsController.Create(expectedRequest, CancellationToken.None);

        await createProductInteractor.Received(1).ExecuteAsync(expectedRequest, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeMetadata_ProductExists_ReturnsStatus200WithChangedProduct()
    {
        var expectedStatusCode = StatusCodes.Status200OK;
        var expectedProduct = ExampleProduct;
        var request = new UpdateProductMetadataRequest("Kaffee", "Gemahlen");
        changeProductMetadataInteractor.ExecuteAsync(ProductId, request, Arg.Any<CancellationToken>()).Returns(expectedProduct);

        var actualResponse = await productsController.ChangeMetadata(ProductId, request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, okResult.StatusCode);
        Assert.Equal(expectedProduct, okResult.Value);
    }

    [Fact]
    public async Task ChangeMetadata_ProductDoesNotExist_ReturnsStatus404()
    {
        var expectedStatusCode = StatusCodes.Status404NotFound;
        var request = new UpdateProductMetadataRequest("Kaffee", "Gemahlen");
        changeProductMetadataInteractor.ExecuteAsync(ProductId, request, Arg.Any<CancellationToken>()).Returns(ProductDto.None);

        var actualResponse = await productsController.ChangeMetadata(ProductId, request, CancellationToken.None);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, notFoundResult.StatusCode);
    }

    [Fact]
    public async Task ChangeMetadata_RequestIsValid_PassesIdAndRequestToInteractor()
    {
        var expectedId = ProductId;
        var expectedRequest = new UpdateProductMetadataRequest("Kaffee", "Gemahlen");
        changeProductMetadataInteractor.ExecuteAsync(expectedId, expectedRequest, Arg.Any<CancellationToken>()).Returns(ExampleProduct);

        await productsController.ChangeMetadata(expectedId, expectedRequest, CancellationToken.None);

        await changeProductMetadataInteractor.Received(1).ExecuteAsync(expectedId, expectedRequest, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePrice_ProductExists_ReturnsStatus200WithChangedProduct()
    {
        var expectedStatusCode = StatusCodes.Status200OK;
        var expectedProduct = ExampleProduct;
        var request = new ChangeProductPriceRequest(4.99m);
        changeProductPriceInteractor.ExecuteAsync(ProductId, request, Arg.Any<CancellationToken>()).Returns(expectedProduct);

        var actualResponse = await productsController.ChangePrice(ProductId, request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actualResponse.Result);
        Assert.Equal(expectedStatusCode, okResult.StatusCode);
        Assert.Equal(expectedProduct, okResult.Value);
    }

    [Fact]
    public async Task ChangePrice_ProductDoesNotExist_ReturnsStatus404WithMessageAboutTheProduct()
    {
        var expectedStatusCode = StatusCodes.Status404NotFound;
        var expectedDetail = $"Das Produkt {ProductId} existiert nicht.";
        var request = new ChangeProductPriceRequest(4.99m);
        changeProductPriceInteractor.ExecuteAsync(ProductId, request, Arg.Any<CancellationToken>()).Returns(ProductDto.None);

        var actualResponse = await productsController.ChangePrice(ProductId, request, CancellationToken.None);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actualResponse.Result);
        var actualProblem = Assert.IsType<ProblemDetails>(notFoundResult.Value);
        Assert.Equal(expectedStatusCode, notFoundResult.StatusCode);
        Assert.Equal(expectedDetail, actualProblem.Detail);
    }

    [Fact]
    public async Task ChangePrice_RequestIsValid_PassesIdAndRequestToInteractor()
    {
        var expectedId = ProductId;
        var expectedRequest = new ChangeProductPriceRequest(4.99m);
        changeProductPriceInteractor.ExecuteAsync(expectedId, expectedRequest, Arg.Any<CancellationToken>()).Returns(ExampleProduct);

        await productsController.ChangePrice(expectedId, expectedRequest, CancellationToken.None);

        await changeProductPriceInteractor.Received(1).ExecuteAsync(expectedId, expectedRequest, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_ProductExisted_ReturnsStatus204()
    {
        var expectedStatusCode = StatusCodes.Status204NoContent;
        deleteProductInteractor.ExecuteAsync(ProductId, Arg.Any<CancellationToken>()).Returns(true);

        var actualResponse = await productsController.Delete(ProductId, CancellationToken.None);

        var noContentResult = Assert.IsType<NoContentResult>(actualResponse);
        Assert.Equal(expectedStatusCode, noContentResult.StatusCode);
    }

    [Fact]
    public async Task Delete_ProductDidNotExist_ReturnsStatus404()
    {
        var expectedStatusCode = StatusCodes.Status404NotFound;
        deleteProductInteractor.ExecuteAsync(ProductId, Arg.Any<CancellationToken>()).Returns(false);

        var actualResponse = await productsController.Delete(ProductId, CancellationToken.None);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actualResponse);
        Assert.Equal(expectedStatusCode, notFoundResult.StatusCode);
    }
}
