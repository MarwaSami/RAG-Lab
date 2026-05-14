using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace WelcomeApp
{
    public class Program
    {
        static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder();
            
            builder.Services.AddControllers();
            builder.Services.AddCors(
                options =>
                {
                    options.AddDefaultPolicy(builder =>
                    {
                        builder.AllowAnyOrigin();
                        builder.AllowAnyMethod();
                        builder.AllowAnyHeader();

                    });
                });
            // Kernel
            builder.Services.AddSingleton<ChatHistory>();
            builder.Services.AddKernel().AddOpenAIChatCompletion("gpt-4o-mini",
                builder.Configuration["APIKey"],serviceId:"openai");
            //give embedding model
            builder.Services.AddOpenAITextEmbeddingGeneration(
                modelId:"text-embedding-3-small",
                apiKey: builder.Configuration["APIKey"],serviceId:"openaiembeddedd");
            //connect witg store qdrant
            builder.Services.AddQdrantVectorStore("localhost", port: 6334,https:false);
            var app = builder.Build();
            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseCors();
            app.MapControllers();
            app.Run();
            
           
            
        }
    }
}
