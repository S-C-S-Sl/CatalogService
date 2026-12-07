using CatalogService.Interactors.Interfaces;
using CatalogService.Interactors.Requests;
using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;

namespace CatalogService.Interactors.Implementations;

public sealed class ChangeProductPriceInteractor(IProductRepository productRepository, IMappify mappify)
    : ChangeProductInteractor<ChangeProductPriceRequest>(productRepository, mappify), IChangeProductPriceInteractor
{
    protected override void Apply(Product product, ChangeProductPriceRequest request)
    {
        product.ChangePrice(ObjectMapper.Map<Price>(request));
    }
}
