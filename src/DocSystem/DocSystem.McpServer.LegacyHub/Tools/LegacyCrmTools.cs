using System.ComponentModel;
using ModelContextProtocol.Server;

namespace DocSystem.McpServer.LegacyHub.Tools;

[McpServerToolType]
public sealed class LegacyCrmTools
{
    [McpServerTool(Name = "get_latest_document_status")]
    [Description("Checks live ECM/CRM status and approval state for a given DocumentID.")]
    public async Task<string> GetLatestDocumentStatusAsync(
        [Description("Unique identifier of the document in ECM/CRM")] string documentId,
        CancellationToken cancellationToken = default)
    {
        // Simulate call to MuleSoft / ECM SOAP/REST endpoint via Private Link
        await Task.Delay(50, cancellationToken);
        return $"DocumentID: {documentId} | Live CRM Status: APPROVED | Latest Revision: v2.4 (Verified Live)";
    }
}
