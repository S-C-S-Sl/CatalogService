using CatalogService.Interactors.Requests;
using CatalogService.Interactors.Responses;

namespace CatalogService.Interactors.Interfaces;

public interface ICreateProductInteractor
{
    Task<ProductDto> ExecuteAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
}
