using MongoDB.Driver;
using MongoDB.GuidCompatibility.POC.Documents;

namespace MongoDB.GuidCompatibility.POC.Repositories;

public class GuidRepository
{
    private readonly IMongoCollection<GuidDocument> _collection;

    public GuidRepository(IMongoDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);

        _collection = database.GetCollection<GuidDocument>("guid_documents");
    }

    public Task InsertAsync(GuidDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        return _collection.InsertOneAsync(document, cancellationToken: cancellationToken);
    }

    public Task<GuidDocument> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _collection
            .Find(document => document.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}