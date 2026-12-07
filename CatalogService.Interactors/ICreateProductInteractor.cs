namespace CatalogService.Interactors;

public interface ICreateProductInteractor
{
    Task<ProductDto> ExecuteAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
}
