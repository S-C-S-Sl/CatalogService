using Shop.CatalogService.Interactors.Implementations;
using Shop.CatalogService.Resources;
using NSubstitute;

namespace Shop.CatalogService.Interactors.Tests.Implementations;

public sealed class DeleteProductInteractorTests
{
    private static readonly Guid ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IProductRepository productRepository = Substitute.For<IProductRepository>();
    private readonly DeleteProductInteractor deleteProductInteractor;

    public DeleteProductInteractorTests()
    {
        deleteProductInteractor = new DeleteProductInteractor(productRepository);
    }

    [Fact]
    public async Task ExecuteAsync_ProductExisted_ReturnsTrue()
    {
        productRepository.DeleteAsync(ProductId, Arg.Any<CancellationToken>()).Returns(true);

        var actualWasDeleted = await deleteProductInteractor.ExecuteAsync(ProductId);

        Assert.True(actualWasDeleted);
    }

    [Fact]
    public async Task ExecuteAsync_ProductDidNotExist_ReturnsFalse()
    {
        productRepository.DeleteAsync(ProductId, Arg.Any<CancellationToken>()).Returns(false);

        var actualWasDeleted = await deleteProductInteractor.ExecuteAsync(ProductId);

        Assert.False(actualWasDeleted);
    }
}
