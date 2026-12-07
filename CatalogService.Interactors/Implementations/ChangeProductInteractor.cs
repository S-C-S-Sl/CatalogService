using CatalogService.Interactors.Responses;
using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;
using Serilog;

namespace CatalogService.Interactors.Implementations;

public abstract class ChangeProductInteractor<TRequest>
{
    private readonly IProductRepository _productRepository;
    private readonly IMappify _mappify;
    private readonly ILogger _logger;

    protected ChangeProductInteractor(IProductRepository productRepository, IMappify mappify)
    {
        _productRepository = productRepository;
        _mappify = mappify;
        _logger = Log.ForContext(GetType());
    }

    protected IMappify ObjectMapper => _mappify;

    public async Task<ProductDto?> ExecuteAsync(Guid id, TRequest request, CancellationToken cancellationToken = default)
    {
        _logger.Information("Changing product {ProductId}", id);
        var product = await _productRepository.GetAsync(id, cancellationToken);

        if (product is null)
        {
            _logger.Information("Product {ProductId} was not found and stays unchanged", id);

            return null;
        }

        Apply(product, request);
        var wasReplaced = await _productRepository.ReplaceAsync(product, cancellationToken);

        return wasReplaced ? _mappify.Map<ProductDto>(product) : null;
    }

    protected abstract void Apply(Product product, TRequest request);
}
