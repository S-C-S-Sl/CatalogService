using CatalogService.Interactors.Interfaces;
using CatalogService.Interactors.Requests;
using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;

namespace CatalogService.Interactors.Implementations;

public sealed class ChangeProductMetadataInteractor(IProductRepository productRepository, IMappify mappify)
    : ChangeProductInteractor<UpdateProductMetadataRequest>(productRepository, mappify), IChangeProductMetadataInteractor
{
    protected override void Apply(Product product, UpdateProductMetadataRequest request)
    {
        product.ChangeMetadata(request.Name, request.Description);
    }
}
