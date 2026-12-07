using DocSystem.ApiService;
using DocSystem.McpServer.KnowledgeBase.Tools;
using DocSystem.McpServer.LegacyHub.Tools;
using Microsoft.SemanticKernel;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi();

builder.Services.AddHttpContextAccessor();

// 1. Register Local Ollama
var ollamaConnectionString = builder.Configuration.GetConnectionString("chat")!;

var ollamaEndpoint = new Uri(ollamaConnectionString.Split(';')
    .First(p => p.StartsWith("Endpoint=", StringComparison.OrdinalIgnoreCase))
    .Split('=')[1]);

var ollamaHttpClient = new HttpClient
{
    BaseAddress = ollamaEndpoint,
    Timeout = TimeSpan.FromMinutes(5)
};

builder.Services.AddKernel()
    .AddOllamaChatCompletion(
        modelId: "qwen2.5:3b",
        httpClient: ollamaHttpClient);


// 1. Register Semantic Kernel + Azure OpenAI
/*builder.Services.AddKernel()
    .AddAzureOpenAIChatCompletion(
        deploymentName: builder.Configuration["AzureOpenAI:DeploymentName"]!,
        endpoint: builder.Configuration["AzureOpenAI:Endpoint"]!,
        apiKey: builder.Configuration["AzureOpenAI:ApiKey"]!);*/

//builder.Services.AddScoped<AgentOrchestratorService>();
builder.Services.AddScoped<AgentOrchestratorServiceLocal>();

// 2. Register MCP Tools
/*builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<KnowledgeBaseTools>()
    .WithTools<LegacyCrmTools>();*/

// 2. Register MCP Tools - Local
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<KnowledgeBaseToolsLocal>();

var app = builder.Build();


app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// 2. Endpoint MCP
app.MapMcp("/mcp");//.RequireAuthorization();

// 4. Demo Endpoint for UI (request to Agent and response sending)
app.MapPost("/api/ask", async (AskDemoRequest req, AgentOrchestratorServiceLocal orchestrator) =>
{
    var chunks = new List<string>();
    await foreach (var chunk in orchestrator.AskAgentStreamAsync(req.Prompt, "demo-jwt-token", CancellationToken.None))
    {
        chunks.Add(chunk);
    }
    return Results.Ok(new { Answer = string.Join("", chunks) });
});

app.MapDefaultEndpoints();

app.Run();

public sealed record AskDemoRequest(string Prompt);
