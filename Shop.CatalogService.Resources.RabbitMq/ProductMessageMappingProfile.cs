using Shop.CatalogService.Logic;
using Mappify;

namespace Shop.CatalogService.Resources.RabbitMq;

public sealed class ProductMessageMappingProfile : BaseMappingProfile
{
    public override void CreateMaps(IMappify mappify)
    {
        mappify.CreateMap<Product, ProductCreatedMessage>(product =>
            new ProductCreatedMessage(product.Id, product.Name, product.Price.Amount));
    }
}
