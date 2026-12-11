using DocSystem.Domain.Common;
using DocSystem.Domain.Events;
using DocSystem.Domain.ValueObjects;

namespace DocSystem.Domain.Entities;

public sealed class Document : AggregateRoot<DocumentId>
{
    public TenantId TenantId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public BlobReference? Blob { get; private set; }
    public AccessControlList Permissions { get; private set; } = null!;
    public DocumentStatus Status { get; private set; }
    public DateTime LastSyncedAtUtc { get; private set; }

    // private constructor for EF Core
    private Document() { }

    public static Document RegisterFromEcm(
        DocumentId docId,
        TenantId tenantId,
        string title,
        string author,
        AccessControlList permissions)
    {
        var document = new Document
        {
            Id = docId,
            TenantId = tenantId,
            Title = string.IsNullOrWhiteSpace(title) ? "Without title" : title.Trim(),
            Author = string.IsNullOrWhiteSpace(author) ? "Unknown" : author.Trim(),
            Permissions = permissions,
            Status = DocumentStatus.PendingBlobUpload,
            LastSyncedAtUtc = DateTime.UtcNow
        };

        return document;
    }

    // Step 1: Store doc in Azure Blob Storage
    public void AttachUploadedBlob(BlobReference blobReference)
    {
        Blob = blobReference ?? throw new ArgumentNullException(nameof(blobReference));
        Status = DocumentStatus.BlobUploaded;
        LastSyncedAtUtc = DateTime.UtcNow;

        AddDomainEvent(new DocumentBlobUploadedEvent(Id, TenantId, blobReference.BlobPath, DateTime.UtcNow));
    }

    // Step 2: Metadata/ACL update
    public void UpdateMetadataAndPermissions(string newTitle, string newAuthor, AccessControlList newPermissions)
    {
        bool hasChanged = Title != newTitle || Author != newAuthor || !Permissions.HasSamePermissionsAs(newPermissions);

        if (!hasChanged) return;

        Title = newTitle;
        Author = newAuthor;
        Permissions = newPermissions;
        Status = DocumentStatus.MetadataPersisted; // re-indexing in Azure AI Serach needed
        LastSyncedAtUtc = DateTime.UtcNow;

        AddDomainEvent(new DocumentReadyForIndexingEvent(Id, TenantId, DateTime.UtcNow));
    }

    public void MarkAsIndexed()
    {
        if (Status == DocumentStatus.PendingBlobUpload)
            throw new InvalidOperationException("Indexing is not available without file upload.");

        Status = DocumentStatus.Indexed;
    }
}
