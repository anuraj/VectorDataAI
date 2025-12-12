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
    },
    new() {
        Name = "Azure Functions",
        Description = "Event-driven serverless compute for running small pieces of code (functions) without provisioning or managing servers. Ideal for lightweight APIs, background processing, and integrations."
    },
    new() {
        Name = "Azure Cosmos DB",
        Description = "A globally distributed, multi-model database service for low-latency and high-availability applications. Supports document, key-value, wide-column, and graph data models."
    },
    new() {
        Name = "Azure SQL Database",
        Description = "Managed relational database service based on the latest stable version of Microsoft SQL Server. Offers built-in high availability, automated backups, and scaling options."
    },
    new() {
        Name = "Azure Kubernetes Service (AKS)",
        Description = "Managed Kubernetes container orchestration service for deploying, scaling, and managing containerized applications with integrated developer tooling and monitoring."
    },
    new() {
        Name = "Azure Event Grid",
        Description = "A fully managed event routing service enabling reactive and event-driven architectures by delivering events from sources to handlers reliably and at scale."
    },
    new() {
        Name = "Azure Logic Apps",
        Description = "A low-code/no-code workflow orchestration service for building automated business processes and integrations across cloud and on-premises systems."
    },
    new() {
        Name = "Azure Monitor",
        Description = "A full-stack monitoring service that collects, analyzes, and acts on telemetry from cloud and on-premises environments to maximize performance and availability."
    },
    new() {
        Name = "Azure Cognitive Services",
        Description = "Prebuilt AI services and APIs for vision, speech, language, decision, and search capabilities to add intelligence to applications without ML expertise."
    },
    new() {
        Name = "Azure DevOps",
        Description = "Services for managing the full software lifecycle including CI/CD pipelines, repositories, work tracking, and artifact feeds to accelerate delivery."
    },
    new() {
        Name = "Azure Virtual Machines",
        Description = "Provision Windows and Linux virtual machines in minutes for lift-and-shift migrations, custom workloads, or when full control of the OS is required."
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