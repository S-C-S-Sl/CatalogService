using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;

namespace Shop.CatalogService.Interactors.Interfaces;

public interface IChangeProductPriceInteractor
{
    Task<ProductDto> ExecuteAsync(Guid id, ChangeProductPriceRequest request, CancellationToken cancellationToken = default);
}
