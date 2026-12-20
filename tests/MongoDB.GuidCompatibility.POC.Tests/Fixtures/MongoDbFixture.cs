using MongoDB.Driver;
using Testcontainers.MongoDb;
using Xunit;

namespace MongoDb.IntegrationSample.Tests.Fixtures;

/// <summary>
/// Um ​​contêiner MongoDB real por classe de teste. Defina MONGODB_IMAGE com a mesma
/// versão de servidor utilizada em HML/PRD antes de adotar isso como um padrão da equipe.
/// </summary>
public sealed class MongoDbFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _container;

    public MongoClient Client { get; private set; } = null!;

    public string Image { get; }

    public MongoDbFixture()
    {
        Image = Environment.GetEnvironmentVariable("MONGODB_IMAGE") ?? "mongo:8.0";
        _container = new MongoDbBuilder(Image).Build();
    }

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        Client = new MongoClient(_container.GetConnectionString());
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        await _container.DisposeAsync();
    }
}