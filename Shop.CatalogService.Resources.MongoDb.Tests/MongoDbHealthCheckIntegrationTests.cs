using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Shop.CatalogService.Resources.MongoDb.Tests;

public sealed class MongoDbHealthCheckIntegrationTests(MongoDbFixture mongoDbFixture) : IClassFixture<MongoDbFixture>
{
    [Fact]
    public async Task CheckHealthAsync_ServerIsReachable_ReturnsHealthy()
    {
        var expectedStatus = HealthStatus.Healthy;
        var healthCheck = CreateHealthCheck(mongoDbFixture.ConnectionString);

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_PasswordIsWrong_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "MongoDB ist nicht erreichbar oder die Anmeldung ist fehlgeschlagen";
        var healthCheck = CreateHealthCheck(CreateConnectionStringWithWrongPassword());

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_ServerIsNotReachable_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "MongoDB ist nicht erreichbar oder die Anmeldung ist fehlgeschlagen";
        var healthCheck = CreateHealthCheck("mongodb://localhost:1");

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    private string CreateConnectionStringWithWrongPassword()
    {
        var mongoUrlBuilder = new MongoUrlBuilder(mongoDbFixture.ConnectionString)
        {
            Password = "falsches-passwort"
        };

        return mongoUrlBuilder.ToMongoUrl().ToString();
    }

    private static MongoDbHealthCheck CreateHealthCheck(string connectionString)
    {
        var mongoDbOptions = new MongoDbOptions { ConnectionString = connectionString, HealthCheckTimeoutSeconds = 3 };

        return new MongoDbHealthCheck(new MongoClient(connectionString), Options.Create(mongoDbOptions));
    }
}
