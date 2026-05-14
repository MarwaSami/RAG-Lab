namespace WelcomeApp.datamodels
{
    using Microsoft.Extensions.VectorData;

    public class Hotel
    {
        //Data maping for data in database
        [VectorStoreKey]
        public ulong HotelId { get; set; }

        [VectorStoreData(IsIndexed = true, StorageName = "hotel_name")]
        public string HotelName { get; set; }

        [VectorStoreData(IsFullTextIndexed = true, StorageName = "hotel_description")]
        public string Description { get; set; }
        [VectorStoreData(IsFullTextIndexed = true, StorageName = "hotel_city")]
        public string City { get; set; }

        [VectorStoreVector(1536, DistanceFunction = DistanceFunction.CosineSimilarity, IndexKind = IndexKind.Hnsw, StorageName = "hotel_description_embedding")]
        public ReadOnlyMemory<float>? DescriptionEmbedding { get; set; }
    }
}
Q