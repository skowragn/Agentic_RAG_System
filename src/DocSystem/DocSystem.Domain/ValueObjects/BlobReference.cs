namespace DocSystem.Domain.ValueObjects;

public sealed record BlobReference(
    string ContainerName,
    string BlobPath,
    string ContentHash,
    string ContentType)
{
    public static BlobReference Create(string containerName, string blobPath, string contentHash, string contentType)
    {
        if (string.IsNullOrWhiteSpace(blobPath))
            throw new ArgumentException("Path to Blob is required.", nameof(blobPath));

        return new BlobReference(containerName, blobPath, contentHash, contentType);
    }
}

