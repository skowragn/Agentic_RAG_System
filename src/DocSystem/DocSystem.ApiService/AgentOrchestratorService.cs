using System.Net.Http.Headers;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using ModelContextProtocol.Client;

namespace DocSystem.ApiService;

public sealed class AgentOrchestratorService(
    Kernel kernel,
    IConfiguration configuration)
{
    public async IAsyncEnumerable<string> AskAgentStreamAsync(
        string userPrompt,
        string userEntraJwtToken,
        CancellationToken cancellationToken = default)
    {
        // 1. Connect to MCP Server #1 (Knowledge Base) with User's Entra ID JWT
        await using var kbMcpClient = await CreateAuthenticatedMcpClientAsync(
            "KnowledgeBaseMcp",
            configuration["McpServers:KnowledgeBaseUrl"]!,
            userEntraJwtToken,
            cancellationToken);

        // 2. Connect to MCP Server #2 (Legacy ECM/CRM)
        await using var crmMcpClient = await CreateAuthenticatedMcpClientAsync(
            "LegacyCrmMcp",
            configuration["McpServers:LegacyHubUrl"]!,
            userEntraJwtToken,
            cancellationToken);

        // 3. Dynamically register discovered MCP tools into Semantic Kernel
        var kbTools = await kbMcpClient.ListToolsAsync(cancellationToken: cancellationToken);
        var crmTools = await crmMcpClient.ListToolsAsync(cancellationToken: cancellationToken);

        kernel.Plugins.AddFromFunctions("KnowledgeBase", kbTools.Select(t => t.AsKernelFunction()));
        kernel.Plugins.AddFromFunctions("LegacyCrm", crmTools.Select(t => t.AsKernelFunction()));

        // 4. Configure Autonomous Function Calling (Agentic Loop)
        var executionSettings = new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
            Temperature = 0.1f // Anti-hallucination guardrail
        };

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage("""
            You are an enterprise engineering documentation assistant.
            Answer strictly based on facts retrieved via your MCP tools.
            Always include inline source citations like [Source: DocumentName.pdf].
            Verify document recency via LegacyCrm tools if the user asks about current validity.
            """);
        chatHistory.AddUserMessage(userPrompt);

        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        // 5. Stream grounded response back to Web API -> SignalR -> Blazor UI
        await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(
            chatHistory, executionSettings, kernel, cancellationToken))
        {
            if (!string.IsNullOrEmpty(chunk.Content))
            {
                yield return chunk.Content;
            }
        }
    }

    private static async Task<McpClient> CreateAuthenticatedMcpClientAsync(
        string clientName,
        string sseEndpoint,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(sseEndpoint),
            Name = clientName
        }, httpClient);

        return await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
    }
}
