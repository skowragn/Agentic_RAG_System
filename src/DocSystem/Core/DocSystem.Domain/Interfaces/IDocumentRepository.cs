using DocSystem.Domain.ValueObjects;
using DocSystem.Domain.Entities;

namespace DocSystem.Domain.Interfaces;

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(DocumentId id, TenantId tenantId, CancellationToken ct = default);
    Task AddAsync(Document document, CancellationToken ct = default);
    Task UpdateAsync(Document document, CancellationToken ct = default);
}

