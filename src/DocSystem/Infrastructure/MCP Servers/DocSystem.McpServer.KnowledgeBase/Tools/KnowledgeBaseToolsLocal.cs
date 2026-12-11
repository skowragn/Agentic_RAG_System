using System.ComponentModel;
using ModelContextProtocol.Server;

namespace DocSystem.McpServer.KnowledgeBase.Tools;

[McpServerToolType]
public sealed class KnowledgeBaseToolsLocal
{
    [McpServerTool(Name = "search_knowledge_base")]
    [Description("Performs a security-trimmed hybrid search across technical schemas and documents.")]
    public Task<string> SearchKnowledgeBaseAsync(
        [Description("Natural language search query or technical keywords")] string query,
        CancellationToken cancellationToken = default)
    {
        var result = $"""
            [Source: Schema_Krakow_2026.pdf | ID: DOC-2026-884]
            Technical requirement for query '{query}': Main transformer station cooling capacity must exceed 450 kW, with redundant N+1 HVAC units and Entra ID RBAC physical access control.
            """;
        return Task.FromResult(result);
    }

    [McpServerTool(Name = "get_full_document_content")]
    [Description("Fetches the raw source text from Azure Blob Storage when chunk context is insufficient.")]
    public Task<string> GetFullDocumentContentAsync(
        [Description("Verified DocumentID returned by search_knowledge_base")] string documentId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult($"[Full Raw Document {documentId}]: Section 4.2 Electrical Schematics - Verified compliant with EU Grid Code 2026.");
    }
}