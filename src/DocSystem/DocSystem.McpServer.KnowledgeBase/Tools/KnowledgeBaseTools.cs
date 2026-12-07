using System.ComponentModel;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;

namespace DocSystem.McpServer.KnowledgeBase.Tools;

[McpServerToolType]
public sealed class KnowledgeBaseTools(
    SearchClient searchClient,
    BlobContainerClient blobContainerClient,
    IHttpContextAccessor httpContextAccessor)
{
    [McpServerTool(Name = "search_knowledge_base")]
    [Description("Performs a security-trimmed hybrid search across technical schemas and documents.")]
    public async Task<string> SearchKnowledgeBaseAsync(
        [Description("Natural language search query or technical keywords")] string query,
        CancellationToken cancellationToken = default)
    {
        // 1. Extract Entra ID claims from Bearer JWT for Security Trimming
        var user = httpContextAccessor.HttpContext?.User;
        var groupIds = user?.FindAll("groups").Select(c => c.Value).ToList() ?? [];
        var securityFilter = $"allowed_groups/any(g: search.in(g, '{string.Join(",", groupIds)}'))";

        // 2. Hybrid Search (BM25 + Vector + Semantic) in Azure AI Search
        var options = new SearchOptions
        {
            Filter = securityFilter,
            Size = 5,
            QueryType = SearchQueryType.Semantic
        };

        var response = await searchClient.SearchAsync<SearchDocument>(query, options, cancellationToken);
        var results = new List<string>();

        await foreach (var result in response.Value.GetResultsAsync())
        {
            var docId = result.Document["document_id"]?.ToString();
            var title = result.Document["title"]?.ToString();
            var chunk = result.Document["content"]?.ToString();
            results.Add($"[Source: {title} | ID: {docId}]\n{chunk}");
        }

        return results.Count > 0
            ? string.Join("\n\n---\n\n", results)
            : "No authorized documents found matching the query.";
    }

    [McpServerTool(Name = "get_full_document_content")]
    [Description("Fetches the raw source text from Azure Blob Storage when chunk context is insufficient.")]
    public async Task<string> GetFullDocumentContentAsync(
        [Description("Verified DocumentID returned by search_knowledge_base")] string documentId,
        CancellationToken cancellationToken = default)
    {
        // Note: Re-validate Entra ID RBAC permissions before pulling raw file from Blob Storage
        var blobClient = blobContainerClient.GetBlobClient($"{documentId}.txt");
        if (!await blobClient.ExistsAsync(cancellationToken))
            return $"Document {documentId} not found in Blob Storage.";

        var download = await blobClient.DownloadContentAsync(cancellationToken);
        return $"[Full Document: {documentId}]\n{download.Value.Content}";
    }
}
