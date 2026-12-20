using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoDB.GuidCompatibility.POC.Documents;

public sealed class LegacyGuidDocument
{
    [BsonId]
    [BsonGuidRepresentation(GuidRepresentation.CSharpLegacy)]
    public Guid Id { get; set; }

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;
}
