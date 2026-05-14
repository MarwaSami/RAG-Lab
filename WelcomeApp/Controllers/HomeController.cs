using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Microsoft.SemanticKernel.Embeddings;
using Microsoft.SemanticKernel.Text;
using System.Text.Json;
using WelcomeApp.datamodels;
using WelcomeApp.Loader;

namespace WelcomeApp
{
    [Route("Home/{action}")]
    [ApiController]

    public class HomeController : ControllerBase
    {
        private IConfiguration configuration;
        private Kernel Kernel;
        private ChatHistory history;
        public HomeController(IConfiguration _configuration, Kernel _kernel, ChatHistory _history)
        {
            configuration = _configuration;
            //kernel 
            Kernel = _kernel;
            history = _history;
        }
        [HttpPost]
        public async Task<string> Index([FromForm] string prompt)
        {
            var fullprompt = @" You are a scientific assistant.
                                You MUST use tools when doing math.
                                Format:
                                result: <value>
                                description: <explanation>
                                User: {{$input}}  ";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var result = await Kernel.InvokePromptAsync(
                fullprompt,
                new KernelArguments(executionSettings)
                {
                    ["input"] = prompt,

                });

            return result.ToString();

        }
        [HttpPost]
        public async Task<List<Hotel>> Test([FromForm] List<IFormFile>? files = null)
        {

            //    Step 1: Load the documents using the pdfloader
            var documents = new List<document>();
            if (files == null)
            {
                throw new Exception("No files uploaded");
            }
            foreach (var file in files)
            {
                Dealwithpdf.downloadpdf(file);
                documents.Add(new document().Pdfloader(file.FileName));
            }
            ////Step  2 : splilt the documents into chunks of 1000 tokens with an overlap of 200 tokens
            var allchunks = new List<string>();
            foreach (var chunks in documents)
            {
                var lines = TextChunker.SplitPlainTextLines(chunks.Content, maxTokensPerLine: 80);
                allchunks.AddRange(TextChunker.SplitPlainTextParagraphs(lines, 300, 50));
            }

            //Step1 : Reqister Service that store database
            var embeddingservice = Kernel.GetRequiredService<ITextEmbeddingGenerationService>("openaiembeddedd");
            var qdrantstore = Kernel.GetRequiredService<VectorStore>();
            //Step2 : Create a collection in the vector database
            var collection = qdrantstore.GetCollection<ulong, Hotel>("hotels");
            // 🔥 THIS is the correct call in your version
            await collection.EnsureCollectionExistsAsync();
            var hotels = JsonSerializer.Deserialize<List<Hotel>>(System.IO.File.ReadAllText("hotels.json"));
            ulong id = 1;
            foreach (var hotel in hotels)
            {
                hotel.HotelId = id++;

                hotel.DescriptionEmbedding =
                    await embeddingservice.GenerateEmbeddingAsync(hotel.Description);

                await collection.UpsertAsync(hotel);
            }
            //  Hotel? retrievedHotel = await collection.GetAsync(1);///
            //get retrieved hotel by semantic search
            var prompt = "Find a luxury hotel in Cairo with a view.";
            var promptembedding = await embeddingservice.GenerateEmbeddingAsync(prompt);
            var retrievedHotel = await collection.SearchAsync<ReadOnlyMemory<float>>(promptembedding, top: 3).ToListAsync();

            foreach (var r in retrievedHotel)
            {
                Console.WriteLine($"Score: {r.Score}");
                Console.WriteLine($"Hotel: {r.Record.HotelName}");
            }
            return retrievedHotel.Select(R => R.Record).ToList();
        }
        public async void Test2([FromForm] List<IFormFile>? files = null)
        {
            //    Step 1: Load the documents using the pdfloader
            var documents = new List<document>();
            if (files == null)
            {
               throw new Exception("No files uploaded");
            }
            foreach (var file in files)
            {
                Dealwithpdf.downloadpdf(file);
                documents.Add(new document().Pdfloader(file.FileName));
            }
           
            //Step  2 : splilt the documents into chunks of 300 tokens with an overlap of 50 tokens
            var allchunks = new List<string>();
            foreach (var docs in documents)
            {
                var lines = TextChunker.SplitPlainTextLines(docs.Content, maxTokensPerLine: 80);
                //
                allchunks.AddRange(TextChunker.SplitPlainTextParagraphs(lines, 300, 50));
                var chunkid = 0;
                //Step1 : Reqister Service that store database
                var embeddingservice = Kernel.GetRequiredService<ITextEmbeddingGenerationService>("openaiembeddedd");
                var qdrantstore = Kernel.GetRequiredService<VectorStore>();
                foreach (var chunk in allchunks)
                {
                    //step3 :generate the embedding for each chunk
                    //for gradnt
                    //convert chunk into vector
                    var vector = await embeddingservice.GenerateEmbeddingAsync(chunk);
                    var documentchunk = new DocumentChunk
                    {
                        Id = (ulong)chunkid + 1,
                        Source = docs.FileName,
                        Text = chunk,
                        Embedding = vector
                    };
                    //Step4 : store the chunks in a vector database (for this example we will use a simple list)
                    //Step4.1 : Create a collection in the vector database
                    var collection = qdrantstore.GetCollection<ulong, DocumentChunk>("pdfchunks");
                    // 🔥 THIS is the correct call in your version
                    await collection.EnsureCollectionExistsAsync();
                    //Step4.2 : Upsert the document chunk into the collection
                    await collection.UpsertAsync(documentchunk);
                }
            }

            //connect to chroma vector database online

            //var client = new QdrantClient(
            //  host: "f734f5fa-792a-4c15-878f-544ab4a96446.us-east4-0.gcp.cloud.qdrant.io",
            //  port: 6334,
            //  https: true,
            //  apiKey: "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhY2Nlc3MiOiJtIiwic3ViamVjdCI6ImFwaS1rZXk6ZGFiOWFmZTctNDI0NS00M2EwLThiYWUtMzFlOTIwNjI1NmY3In0.0zB0cFEm1zUamX5HOaFNCM-zd2APt86vWJWxQUbw5Vo"
            //);

            //  var collections = await client.ListCollectionsAsync();
        }
        //public async Task<List<DocumentChunk>> Search([FromForm] string Prompt)
        public async Task<string> Searchv2([FromForm] string Prompt)
        {

            //Step1 : Reqister Service that store database
            var embeddingservice = Kernel.GetRequiredService<ITextEmbeddingGenerationService>("openaiembeddedd");
            var qdrantstore = Kernel.GetRequiredService<VectorStore>();
            //    Step 1: Embedded the prompt
            var promptembedding = await embeddingservice.GenerateEmbeddingAsync(Prompt);
            ///Step 2 : Search in the vector database for the most similar chunks
            var collection = qdrantstore.GetCollection<ulong, DocumentChunk>("pdfchunks");
            ///Step 3 : Return the most similar chunks to the prompt using web search and cosine similarity
            //Semantic Search 
            var retrievedchunks = await collection.SearchAsync<ReadOnlyMemory<float>>(promptembedding, top: 3).ToListAsync();
            var context = "";
            foreach (var r in retrievedchunks)
            {
                Console.WriteLine($"Score: {r.Score}");
                Console.WriteLine($"Source: {r.Record.Source}");
                Console.WriteLine($"Text: {r.Record.Text}");
                context += r.Record.Text;
            }
            
            //return retrievedchunks.Select(R => R.Record).ToList();
            string systemprompt = @" You are an AI assistant.
                        Use ONLY the provided context to answer the question.
                        If the answer is not in the context, say 'I don't know'.
                        Context:
                        {{$context}}

                        Question:
                        {{$question}}

                        Answer:
";


            var chatcomplationservice = Kernel.GetRequiredService<IChatCompletionService>("openai");
           // string context = string.Join("\n", retrievedchunks.Select(c => c.Record.Text));
            
            history.AddUserMessage(systemprompt.Replace("{{$context}}", context).Replace("{{$question}}", Prompt));
           var respone=await chatcomplationservice.GetChatMessageContentAsync(history);
            return respone.Content;
           
        }
    }
}
