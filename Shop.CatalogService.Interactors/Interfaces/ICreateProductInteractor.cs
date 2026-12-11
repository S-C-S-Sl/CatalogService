using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;

namespace Shop.CatalogService.Interactors.Interfaces;

public interface ICreateProductInteractor
{
    Task<ProductDto> ExecuteAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
}
