using CatalogService.Interactors.Requests;
using CatalogService.Interactors.Responses;

namespace CatalogService.Interactors.Interfaces;

public interface IChangeProductPriceInteractor
{
    Task<ProductDto?> ExecuteAsync(Guid id, ChangeProductPriceRequest request, CancellationToken cancellationToken = default);
}
