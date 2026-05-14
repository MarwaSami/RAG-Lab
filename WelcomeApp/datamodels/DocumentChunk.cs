  using Microsoft.Extensions.VectorData;
namespace WelcomeApp.datamodels
{

    public class DocumentChunk
    {
        [VectorStoreKey]  //qdrant ulong,strin => guid
        public ulong Id { get; set; }

        [VectorStoreData(IsIndexed = true)]
        public string Source { get; set; } = "";

        [VectorStoreData(IsIndexed = true)]
        public int Page { get; set; }

        [VectorStoreData(IsFullTextIndexed = true)]  // enables full-text search too
        public string Text { get; set; } = "";

        [VectorStoreVector(Dimensions: 1536, DistanceFunction = DistanceFunction.CosineSimilarity)]
        public ReadOnlyMemory<float> Embedding { get; set; }
    }
}
