using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using Mappify;

namespace Shop.CatalogService.Interactors.Implementations;

public sealed class ChangeProductMetadataInteractor(IProductRepository productRepository, IMappify mappify)
    : ChangeProductInteractor<UpdateProductMetadataRequest>(productRepository, mappify), IChangeProductMetadataInteractor
{
    protected override void Apply(Product product, UpdateProductMetadataRequest request)
    {
        product.ChangeMetadata(request.Name, request.Description);
    }
}
