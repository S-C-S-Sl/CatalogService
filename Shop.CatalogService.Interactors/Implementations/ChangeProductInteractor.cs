using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using Mappify;
using Serilog;

namespace Shop.CatalogService.Interactors.Implementations;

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

    public async Task<ProductDto> ExecuteAsync(Guid id, TRequest request, CancellationToken cancellationToken = default)
    {
        _logger.Information("Changing product {ProductId}", id);
        var product = await _productRepository.GetAsync(id, cancellationToken);

        Apply(product, request);
        var wasReplaced = await _productRepository.ReplaceAsync(product, cancellationToken);

        if (!wasReplaced)
        {
            _logger.Information("Product {ProductId} was not found and stays unchanged", id);
        }

        return wasReplaced ? _mappify.Map<ProductDto>(product) : ProductDto.None;
    }

    protected abstract void Apply(Product product, TRequest request);
}
