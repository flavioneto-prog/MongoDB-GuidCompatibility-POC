using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoDB.GuidCompatibility.POC.Documents;

public sealed class GuidDocument
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid Id { get; set; }

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;
}