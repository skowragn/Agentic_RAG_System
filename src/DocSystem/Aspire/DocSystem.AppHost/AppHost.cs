var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache");

// 1. Local LLM Ollama server with MCP Tool model
var ollama = builder.AddOllama("ollama")
    .WithDataVolume();
var chatModel = ollama.AddModel("chat", "qwen2.5:3b");

var ingestionFunctions = builder.AddDotnetProject("ingestion-functions", "../../API/DocSystem.Ingestion.Functions/DocSystem.Ingestion.Functions.csproj");

// 2. Backend API (Semantic Kernel + MCP Client + MCP Server)
var apiService = builder.AddDotnetProject("apiservice", "../../API/DocSystem.ApiService/DocSystem.ApiService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(chatModel)
    .WaitFor(chatModel);


builder.AddDotnetProject("webfrontend", "../../Web/DocSystem.Web/DocSystem.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();