using MongoDB.Driver;

namespace MongoDb.IntegrationSample.Tests.Fixtures;

/// <summary>
/// Atribui um banco de dados exclusivo a cada teste, mantendo o compartilhamento da fixture do container/cliente.
/// Isso evita que os testes dependam da ordem de execução ou que interfiram na limpeza dos dados uns dos outros.
/// </summary>
public sealed class MongoTestDatabase : IAsyncDisposable
{
    private readonly MongoClient _client;
    private readonly string _databaseName;

    public IMongoDatabase Database { get; }

    private MongoTestDatabase(MongoClient client, string databaseName)
    {
        _client = client;
        _databaseName = databaseName;
        Database = client.GetDatabase(databaseName);
    }

    public static MongoTestDatabase Create(MongoDbFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);

        var databaseName = $"integration_tests_{Guid.NewGuid():N}";
        return new MongoTestDatabase(fixture.Client, databaseName);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DropDatabaseAsync(_databaseName);
    }
}
