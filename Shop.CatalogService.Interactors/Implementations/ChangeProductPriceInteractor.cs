using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using Mappify;

namespace Shop.CatalogService.Interactors.Implementations;

public sealed class ChangeProductPriceInteractor(IProductRepository productRepository, IMappify mappify)
    : ChangeProductInteractor<ChangeProductPriceRequest>(productRepository, mappify), IChangeProductPriceInteractor
{
    protected override void Apply(Product product, ChangeProductPriceRequest request)
    {
        product.ChangePrice(ObjectMapper.Map<Price>(request));
    }
}
