namespace DocSystem.Domain.Entities;

public enum DocumentStatus
{
    PendingBlobUpload = 1,
    BlobUploaded = 2,
    MetadataPersisted = 3,
    Indexed = 4,
    Failed = 99
}