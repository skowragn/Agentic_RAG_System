using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using ModelContextProtocol.Client;

namespace DocSystem.ApiService;

public sealed class AgentOrchestratorServiceLocal(
    Kernel kernel,
    IConfiguration configuration)
{
    public async IAsyncEnumerable<string> AskAgentStreamAsync(
        string userPrompt,
        string userEntraJwtToken,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // 1. Connect to local MCP endpoint (hosting both KnowledgeBase & LegacyHub tools)
        await using var mcpClient = await CreateAuthenticatedMcpClientAsync(
            "DocSystemMcpClient",
            configuration["McpServers:LocalMcpUrl"]!,
            userEntraJwtToken,
            cancellationToken);

        // 2. Dynamically register discovered MCP tools into Semantic Kernel (avoid duplicates)
        var mcpTools = await mcpClient.ListToolsAsync(cancellationToken: cancellationToken);
        if (!kernel.Plugins.Contains("EnterpriseMcpTools"))
        {
            kernel.Plugins.AddFromFunctions("EnterpriseMcpTools", mcpTools.Select(t => t.AsKernelFunction()));
        }

        // 3. Configure Autonomous Function Calling compatible with Ollama
        var executionSettings = new PromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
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

        var response = await chatService.GetChatMessageContentAsync(
            chatHistory,
            executionSettings,
            kernel,
            cancellationToken);

        if (!string.IsNullOrEmpty(response.Content))
        {
            yield return response.Content;
        }


        // 4. Stream grounded response back to Web API -> Blazor UI
        /*await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(
            chatHistory, executionSettings, kernel, cancellationToken))
        {
            if (!string.IsNullOrEmpty(chunk.Content))
            {
                yield return chunk.Content;
            }
        }*/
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
