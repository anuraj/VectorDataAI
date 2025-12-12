using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OllamaSharp;
using VectorDataAI.Data;
using VectorDataAI.Models;

var services = new ServiceCollection();

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

services.AddDbContext<VectorDataAIDbContext>(options =>
{
    var connectionString = configuration.GetConnectionString("VectorDataAIDbConnection");
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure();
    });
});

services.AddLogging(loggingBuilder =>
{
    loggingBuilder.ClearProviders();
});


var ollamaApiEmbedClient = new OllamaApiClient("http://localhost:11434", "all-minilm");
services.AddKeyedSingleton("EmbeddingService", ollamaApiEmbedClient);
var ollamaApiChatClient = new OllamaApiClient("http://localhost:11434", "phi4-mini:latest");
services.AddKeyedSingleton("ChatService", ollamaApiChatClient);

var provider = services.BuildServiceProvider();

List<CloudService> cloudServices =
[
    new() {
            Name = "Azure App Service",
            Description = "Host .NET, Java, Node.js, and Python web applications and APIs in a fully managed Azure service. You only need to deploy your code to Azure. Azure takes care of all the infrastructure management like high availability, load balancing, and autoscaling."
    },
    new() {
            Name = "Azure Service Bus",
            Description = "A fully managed enterprise message broker supporting both point to point and publish-subscribe integrations. It's ideal for building decoupled applications, queue-based load leveling, or facilitating communication between microservices."
    },
    new() {
            Name = "Azure Blob Storage",
            Description = "Azure Blob Storage allows your applications to store and retrieve files in the cloud. Azure Storage is highly scalable to store massive amounts of data and data is stored redundantly to ensure high availability."
    },
    new() {
            Name = "Microsoft Entra ID",
            Description = "Manage user identities and control access to your apps, data, and resources."
    },
    new() {
            Name = "Azure Key Vault",
            Description = "Store and access application secrets like connection strings and API keys in an encrypted vault with restricted access to make sure your secrets and your application aren't compromised."
    },
    new() {
            Name = "Azure AI Search",
            Description = "Information retrieval at scale for traditional and conversational search applications, with security and options for AI enrichment and vectorization."
    }
];

var dbContext = provider.GetRequiredService<VectorDataAIDbContext>();
if (!dbContext.CloudServices.Any())
{
    var embeddingGenerator = provider.GetRequiredService<OllamaApiClient>();
    foreach (var service in cloudServices)
    {
        var embedding = await embeddingGenerator.EmbedAsync(service.Description!);
        service.Vector = new SqlVector<float>(embedding.Embeddings[0].ToArray());
        dbContext.CloudServices.Add(service);
    }
    await dbContext.SaveChangesAsync();
}

while (true)
{
    Console.WriteLine("Enter your question about Azure cloud services, or press Enter to exit:");
    var question = Console.ReadLine();
    //If the user enters an empty question, exit the loop
    if (string.IsNullOrWhiteSpace(question))
    {
        break;
    }
    var questionEmbedding = await ollamaApiEmbedClient.EmbedAsync(question!);
    var questionVector = new SqlVector<float>(questionEmbedding.Embeddings[0].ToArray());
    var topSimilarServices = dbContext.CloudServices
        .OrderBy(b => EF.Functions.VectorDistance("cosine", b.Vector, questionVector))
        .Take(2)
        .ToListAsync();

    var chatPrompt = "You are an expert Azure cloud solutions architect. Based on the following Azure cloud services, answer the question asked by the user.";
    if (topSimilarServices.Result.Count != 0)
    {
        chatPrompt += "\nHere are some Azure cloud services that might be relevant:\n";
        foreach (var service in topSimilarServices.Result)
        {
            chatPrompt += $"Service Name: {service.Name}\nDescription: {service.Description}\n\n";
        }
    }

    chatPrompt += $"\nUser Question: {question}\nProvide a detailed answer with recommendations.";

    var chatResponse = await ollamaApiChatClient.GetResponseAsync(chatPrompt);
    Console.WriteLine("\nAnswer:\n");
    Console.WriteLine(chatResponse.Text);
}