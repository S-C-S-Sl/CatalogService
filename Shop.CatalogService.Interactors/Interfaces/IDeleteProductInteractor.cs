namespace Shop.CatalogService.Interactors.Interfaces;

public interface IDeleteProductInteractor
{
    /// <returns><c>false</c>, wenn das Produkt nicht existiert.</returns>
    Task<bool> ExecuteAsync(Guid id, CancellationToken cancellationToken = default);
}
