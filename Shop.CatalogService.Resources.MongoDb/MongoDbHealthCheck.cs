using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Shop.CatalogService.Resources.MongoDb;

public sealed class MongoDbHealthCheck(IMongoClient mongoClient, IOptions<MongoDbOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(options.Value.HealthCheckTimeoutSeconds));

        try
        {
            await PingDatabaseAsync(timeoutSource.Token);

            return HealthCheckResult.Healthy("MongoDB ist erreichbar und die Anmeldung ist gelungen");
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("MongoDB ist nicht erreichbar oder die Anmeldung ist fehlgeschlagen", exception);
        }
    }

    private async Task PingDatabaseAsync(CancellationToken cancellationToken)
    {
        var database = mongoClient.GetDatabase(options.Value.DatabaseName);

        await database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);
    }
}
