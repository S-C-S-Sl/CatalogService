using System.Runtime.CompilerServices;
using Shop.CatalogService.Logic;
using Mappify;
using MongoDB.Driver;
using Serilog;

namespace Shop.CatalogService.Resources.MongoDb;

public sealed class MongoProductRepository(IMongoCollection<ProductDocument> productCollection, IMappify mappify)
    : IProductRepository
{
    private static readonly ILogger Logger = Log.ForContext<MongoProductRepository>();

    public async IAsyncEnumerable<Product> GetAllAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Logger.Information("MongoDB: Alle Produkte werden gelesen");
        var documents = productCollection
            .Find(FilterDefinition<ProductDocument>.Empty)
            .SortBy(document => document.Name)
            .ToAsyncEnumerable();

        await foreach (var document in documents.WithCancellation(cancellationToken))
        {
            yield return mappify.Map<Product>(document);
        }
    }

    public async Task<Product> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.Information("MongoDB: Produkt {ProductId} wird gelesen", id);
        var document = await productCollection
            .Find(candidate => candidate.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null ? Product.None : mappify.Map<Product>(document);
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        Logger.Information("MongoDB: Produkt {ProductId} wird gespeichert", product.Id);
        var document = mappify.Map<ProductDocument>(product);
        await productCollection.InsertOneAsync(document, cancellationToken: cancellationToken);
    }

    public async Task<bool> ReplaceAsync(Product product, CancellationToken cancellationToken = default)
    {
        if (product.IsNull)
        {
            return false;
        }

        Logger.Information("MongoDB: Produkt {ProductId} wird ersetzt", product.Id);
        var document = mappify.Map<ProductDocument>(product);
        var result = await productCollection.ReplaceOneAsync(
            candidate => candidate.Id == document.Id, document, cancellationToken: cancellationToken);

        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.Information("MongoDB: Produkt {ProductId} wird gelöscht", id);
        var result = await productCollection.DeleteOneAsync(candidate => candidate.Id == id, cancellationToken);

        return result.DeletedCount > 0;
    }
}
