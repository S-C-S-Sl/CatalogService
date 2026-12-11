using Shop.CatalogService.Logic;

namespace Shop.CatalogService.Resources;

public interface IProductEventPublisher
{
    Task PublishCreatedAsync(Product product, CancellationToken cancellationToken = default);
}
