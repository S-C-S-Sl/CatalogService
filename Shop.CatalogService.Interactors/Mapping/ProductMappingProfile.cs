using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using Mappify;

namespace Shop.CatalogService.Interactors.Mapping;

public sealed class ProductMappingProfile(IProductIdGenerator productIdGenerator) : BaseMappingProfile
{
    public override void CreateMaps(IMappify mappify)
    {
        mappify.CreateMap<Product, ProductDto>(product => product.IsNull
            ? ProductDto.None
            : new ProductDto(product.Id, product.Name, product.Description, product.Price.Amount));

        mappify.CreateMap<CreateProductRequest, Product>(request =>
            new Product(productIdGenerator.Generate(), request.Name, request.Description, new Price(request.Price)));

        mappify.CreateMap<ChangeProductPriceRequest, Price>(request =>
            new Price(request.Price!.Value));
    }
}
