# VectorDataAI — Simple RAG console app (.NET)

This repository contains a minimal Retrieval-Augmented Generation (RAG) example written in .NET 10.
It demonstrates storing vector embeddings for short documents (Azure cloud service descriptions) in SQL Server,
querying similar items using EF Core vector support, and generating answers using an Ollama local model.

**Features**
- Stores cloud service descriptions with 384-dimension vectors (`SqlVector<float>`).
- Uses `OllamaSharp` to produce embeddings and chat responses.
- Persists data with EF Core and SQL Server; includes migrations under `Src/Data/Migrations`.

**Requirements**
- .NET 10 SDK
- SQL Server (local or remote) accessible from the app
- Ollama local API running (default expected at `http://localhost:11434`) with the embedding and chat models used in `Program.cs` (examples: `all-minilm`, `phi4-mini:latest`).

**Quickstart**

1. Update database connection string

	Edit `Src/appsettings.json` and set `ConnectionStrings:VectorDataAIDbConnection` to your SQL Server connection string. Example:

	```json
	"ConnectionStrings": {
	  "VectorDataAIDbConnection": "Server=localhost;User Id=sa;Password=YourStrong!Passw0rd;Database=VectorDataAIDb;TrustServerCertificate=True;"
	}
	```

2. Ensure Ollama is running

	The app uses an Ollama API at `http://localhost:11434` in `Program.cs`. Start your local Ollama service and ensure the models referenced (e.g., `all-minilm` for embeddings and `phi4-mini:latest` for chat) are available.

3. Apply EF Core migrations (create/update database)

	From the `Src` folder run:

	```bash
	dotnet ef database update
	```

4. Run the application

	From the repository root run:

	```bash
	dotnet run --project Src
	```

	The console app will seed example Azure cloud services (if the database is empty) by generating embeddings via Ollama,
	then prompt you to enter questions about Azure cloud services. Press Enter on an empty line to exit.

**Development notes**
- Project entry: `Src/Program.cs` — contains service registration, seeding logic, and the console interaction loop.
- DbContext: `Src/Data/VectorDataAIDbContext.cs` with a `DbSet<CloudService>`.
- Model: `Src/Models/CloudService.cs` — contains a `SqlVector<float>` property mapped to `vector(384)`.
- Target framework: `net10.0` (see `Src/VectorDataAI.csproj`).

**Troubleshooting**
- If migrations fail, confirm your connection string and that SQL Server is reachable.
- If embeddings or chat responses are empty, confirm Ollama is running and the models specified in `Program.cs` are loaded.
- If vector queries fail, ensure your SQL Server version supports the `vector` column type and EF Core vector functions.

**Next steps / ideas**
- Add richer document ingestion and persistence for larger knowledge bases.
- Add a Web UI or API surface for queries.
- Swap Ollama for another embedding/chat provider by abstracting the AI client.

---