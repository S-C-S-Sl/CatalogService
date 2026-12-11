using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Shop.CatalogService.Resources.MongoDb.Tests;

public sealed class MongoDbHealthCheckTests
{
    private readonly IMongoClient mongoClient = Substitute.For<IMongoClient>();
    private readonly IMongoDatabase mongoDatabase = Substitute.For<IMongoDatabase>();
    private readonly MongoDbOptions mongoDbOptions = new() { ConnectionString = "mongodb://localhost:27017", DatabaseName = "catalog", HealthCheckTimeoutSeconds = 1 };

    public MongoDbHealthCheckTests()
    {
        mongoClient.GetDatabase("catalog").Returns(mongoDatabase);
    }

    [Fact]
    public async Task CheckHealthAsync_PingSucceeds_ReturnsHealthy()
    {
        var expectedStatus = HealthStatus.Healthy;
        mongoDatabase.RunCommandAsync<BsonDocument>(Arg.Any<Command<BsonDocument>>(), Arg.Any<ReadPreference>(), Arg.Any<CancellationToken>())
            .Returns(new BsonDocument("ok", 1));
        var healthCheck = CreateHealthCheck();

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_PingFails_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "MongoDB ist nicht erreichbar oder die Anmeldung ist fehlgeschlagen";
        mongoDatabase.RunCommandAsync<BsonDocument>(Arg.Any<Command<BsonDocument>>(), Arg.Any<ReadPreference>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("Server nicht gefunden"));
        var healthCheck = CreateHealthCheck();

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_PingDoesNotAnswerInTime_ReturnsUnhealthyWithNotReachableMessage()
    {
        var expectedStatus = HealthStatus.Unhealthy;
        var expectedDescription = "MongoDB ist nicht erreichbar oder die Anmeldung ist fehlgeschlagen";
        ReturnPingThatNeverAnswers();
        var healthCheck = CreateHealthCheck();

        var actualResult = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(expectedStatus, actualResult.Status);
        Assert.Equal(expectedDescription, actualResult.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_CheckIsCancelled_ThrowsException()
    {
        ReturnPingThatNeverAnswers();
        var healthCheck = CreateHealthCheck();
        using var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => healthCheck.CheckHealthAsync(new HealthCheckContext(), cancellationTokenSource.Token));
    }

    private MongoDbHealthCheck CreateHealthCheck()
    {
        return new MongoDbHealthCheck(mongoClient, Options.Create(mongoDbOptions));
    }

    private void ReturnPingThatNeverAnswers()
    {
        mongoDatabase.RunCommandAsync<BsonDocument>(Arg.Any<Command<BsonDocument>>(), Arg.Any<ReadPreference>(), Arg.Any<CancellationToken>())
            .Returns(async callInfo =>
            {
                await Task.Delay(Timeout.Infinite, callInfo.Arg<CancellationToken>());

                return new BsonDocument();
            });
    }
}
