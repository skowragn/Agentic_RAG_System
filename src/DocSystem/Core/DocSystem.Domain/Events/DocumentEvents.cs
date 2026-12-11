using DocSystem.Domain.Common;
using DocSystem.Domain.ValueObjects;

namespace DocSystem.Domain.Events;

public sealed record DocumentBlobUploadedEvent(
    DocumentId DocumentId,
    TenantId TenantId,
    string BlobPath,
    DateTime OccurredOnUtc) : IDomainEvent;

public sealed record DocumentReadyForIndexingEvent(
    DocumentId DocumentId,
    TenantId TenantId,
    DateTime OccurredOnUtc) : IDomainEvent;