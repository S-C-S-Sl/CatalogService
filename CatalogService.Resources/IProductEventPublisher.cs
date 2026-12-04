using CatalogService.Logic;

namespace CatalogService.Resources;

public interface IProductEventPublisher
{
    Task PublishCreatedAsync(Product product, CancellationToken cancellationToken = default);
}
