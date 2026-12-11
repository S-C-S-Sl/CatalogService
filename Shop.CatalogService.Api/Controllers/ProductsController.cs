using Asp.Versioning;
using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Shop.CatalogService.Api.Controllers
{
    [ApiController]
    [ApiVersion(1.0)]
    [Route("v{version:apiVersion}/products")]
    public sealed class ProductsController(
        IProductQueryInteractor productQueryInteractor,
        ICreateProductInteractor createProductInteractor,
        IChangeProductMetadataInteractor changeProductMetadataInteractor,
        IChangeProductPriceInteractor changeProductPriceInteractor,
        IDeleteProductInteractor deleteProductInteractor) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetAll(CancellationToken cancellationToken)
        {
            var products = await productQueryInteractor.GetAllAsync(cancellationToken).ToListAsync(cancellationToken);

            return Ok(products);
        }

        [HttpGet("{id:guid}", Name = nameof(Get))]
        public async Task<ActionResult<ProductDto>> Get(Guid id, CancellationToken cancellationToken)
        {
            var product = await productQueryInteractor.GetAsync(id, cancellationToken);
            if (product.IsNull)
            {
                return ProductNotFound(id);
            }

            return Ok(product);
        }

        [HttpPost]
        public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request, CancellationToken cancellationToken)
        {
            var product = await createProductInteractor.ExecuteAsync(request, cancellationToken);

            return CreatedAtRoute(nameof(Get), new { id = product.Id }, product);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ProductDto>> ChangeMetadata(Guid id, UpdateProductMetadataRequest request, CancellationToken cancellationToken)
        {
            var product = await changeProductMetadataInteractor.ExecuteAsync(id, request, cancellationToken);
            if (product.IsNull)
            {
                return ProductNotFound(id);
            }

            return Ok(product);
        }

        [HttpPut("{id:guid}/price")]
        public async Task<ActionResult<ProductDto>> ChangePrice(Guid id, ChangeProductPriceRequest request, CancellationToken cancellationToken)
        {
            var product = await changeProductPriceInteractor.ExecuteAsync(id, request, cancellationToken);
            if (product.IsNull)
            {
                return ProductNotFound(id);
            }

            return Ok(product);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var wasDeleted = await deleteProductInteractor.ExecuteAsync(id, cancellationToken);
            if (!wasDeleted)
            {
                return ProductNotFound(id);
            }

            return NoContent();
        }

        private NotFoundObjectResult ProductNotFound(Guid id)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Produkt nicht gefunden",
                Detail = $"Das Produkt {id} existiert nicht."
            };

            return NotFound(problem);
        }
    }
}
