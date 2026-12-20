using MongoDb.IntegrationSample.Tests.Fixtures;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using MongoDB.GuidCompatibility.POC.Documents;
using MongoDB.GuidCompatibility.POC.Repositories;
using Xunit;

namespace MongoDb.IntegrationSample.Tests;

public sealed class GuidRepositoryIntegrationTests(MongoDbFixture fixture) : IClassFixture<MongoDbFixture>
{
    [Fact]
    public async Task Standard_guid_should_preserve_binary_subtype_and_value()
    {
        await using var testDatabase = MongoTestDatabase.Create(fixture);

        var repository = new GuidRepository(testDatabase.Database);

        var document = new GuidDocument
        {
            Id = Guid.NewGuid(),
            Description = "GUID Standard"
        };

        await repository.InsertAsync(document, CancellationToken.None);

        var recovered = await repository.GetByIdAsync(document.Id, CancellationToken.None);

        Assert.NotNull(recovered);
        Assert.Equal(document.Id, recovered.Id);

        var rawCollection = testDatabase.Database
            .GetCollection<BsonDocument>("guid_documents");

        var standardBinary = new BsonBinaryData(document.Id, GuidRepresentation.Standard);

        var stored = await rawCollection
            .Find(Builders<BsonDocument>.Filter.Eq("_id", standardBinary))
            .SingleAsync(CancellationToken.None);

        Assert.Equal(BsonType.Binary, stored["_id"].BsonType);
        Assert.Equal(BsonBinarySubType.UuidStandard, stored["_id"].AsBsonBinaryData.SubType);
    }

    [Fact]
    public async Task CSharpLegacy_guid_should_preserve_binary_subtype_and_value()
    {
        await using var testDatabase = MongoTestDatabase.Create(fixture);

        var collection = testDatabase.Database
            .GetCollection<LegacyGuidDocument>("legacy_guid_documents");

        var document = new LegacyGuidDocument
        {
            Id = Guid.NewGuid(),
            Description = "GUID CSharpLegacy"
        };

        await collection.InsertOneAsync(document, cancellationToken: CancellationToken.None);

        var recovered = await collection
            .Find(x => x.Id == document.Id)
            .SingleAsync(CancellationToken.None);

        Assert.Equal(document.Id, recovered.Id);

        var rawCollection = testDatabase.Database
            .GetCollection<BsonDocument>("legacy_guid_documents");

        var legacyBinary = new BsonBinaryData(document.Id, GuidRepresentation.CSharpLegacy);

        var stored = await rawCollection
            .Find(Builders<BsonDocument>.Filter.Eq("_id", legacyBinary))
            .SingleAsync(CancellationToken.None);

        Assert.Equal(BsonType.Binary, stored["_id"].BsonType);
        Assert.Equal(BsonBinarySubType.UuidLegacy, stored["_id"].AsBsonBinaryData.SubType);
    }

    [Fact]
    public async Task String_guid_should_preserve_string_representation_and_value()
    {
        await using var testDatabase = MongoTestDatabase.Create(fixture);

        var collection = testDatabase.Database
            .GetCollection<StringGuidDocument>("string_guid_documents");

        var document = new StringGuidDocument
        {
            Id = Guid.NewGuid(),
            Description = "GUID String"
        };

        await collection.InsertOneAsync(document, cancellationToken: CancellationToken.None);

        var recovered = await collection
            .Find(x => x.Id == document.Id)
            .SingleAsync(CancellationToken.None);

        Assert.Equal(document.Id, recovered.Id);

        var rawCollection = testDatabase.Database
            .GetCollection<BsonDocument>("string_guid_documents");

        var stored = await rawCollection
            .Find(Builders<BsonDocument>.Filter.Eq("_id", document.Id.ToString()))
            .SingleAsync(CancellationToken.None);

        Assert.Equal(BsonType.String, stored["_id"].BsonType);
        Assert.Equal(document.Id.ToString(), stored["_id"].AsString);
    }

    [Fact]
    public async Task Guid_should_throw_BsonSerializationException_when_representation_is_unspecified()
    {
        var serializer = new GuidSerializer(GuidRepresentation.Unspecified);

        var guid = Guid.NewGuid();

        var writer = new BsonDocumentWriter(new BsonDocument());

        var exception = Assert.Throws<BsonSerializationException>(
            () => serializer.Serialize(
                BsonSerializationContext.CreateRoot(writer),
                new BsonSerializationArgs
                {
                    NominalType = typeof(Guid)
                },
                guid));

        Assert.Contains("GuidRepresentation", exception.Message);
    }

    [Fact]
    public async Task Standard_guid_should_reject_CSharpLegacy_binary_representation()
    {
        await using var testDatabase = MongoTestDatabase.Create(fixture);

        var originalGuid = Guid.NewGuid();

        var legacyDocument = new BsonDocument
        {
            {
                "_id",
                new BsonBinaryData(
                    originalGuid,
                    GuidRepresentation.CSharpLegacy)
            },
            { "description", "GUID legado incompatível" }
        };

        var rawCollection = testDatabase.Database.GetCollection<BsonDocument>("guid_documents");

        await rawCollection.InsertOneAsync(legacyDocument, cancellationToken: CancellationToken.None);

        var typedCollection = testDatabase.Database.GetCollection<GuidDocument>("guid_documents");

        await Assert.ThrowsAsync<FormatException>(async () => await typedCollection
            .Find(FilterDefinition<GuidDocument>.Empty)
            .SingleAsync(CancellationToken.None));
    }
}