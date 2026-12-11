using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DocSystem.Domain.Entities;
using DocSystem.Infrastructure.Persistence.Converters;

namespace DocSystem.Infrastructure.Persistence.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");

        // Ignore domain events due to EF Core does not mapp them into table
        builder.Ignore(d => d.DomainEvents);

        // Primary Key (TenantId + DocumentId) - isolation per tenant
        builder.HasKey(d => new { d.TenantId, d.Id });

        builder.Property(d => d.Id)
            .HasColumnName("DocumentId")
            .HasMaxLength(256)
            .HasConversion<DocumentIdConverter>()
            .IsRequired();

        builder.Property(d => d.TenantId)
            .HasColumnName("TenantId")
            .HasConversion<TenantIdConverter>()
            .IsRequired();

        builder.Property(d => d.Title)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(d => d.Author)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(d => d.Status)
            .HasConversion<string>() // State storing as a text in database (e.g."BlobUploaded")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(d => d.LastSyncedAtUtc)
            .IsRequired();

        // Value Object Mapping: BlobReference as flat columns in the same table
        builder.OwnsOne(d => d.Blob, blob =>
        {
            blob.Property(b => b.ContainerName).HasColumnName("BlobContainer").HasMaxLength(100);
            blob.Property(b => b.BlobPath).HasColumnName("BlobPath").HasMaxLength(1024);
            blob.Property(b => b.ContentHash).HasColumnName("BlobContentHash").HasMaxLength(128);
            blob.Property(b => b.ContentType).HasColumnName("BlobContentType").HasMaxLength(100);
        });

        // Value Object Mapping: AccessControlList as JSON column w Azure SQL
        builder.OwnsOne(d => d.Permissions, perm =>
        {
            perm.ToJson("PermissionsJson");
            perm.Property(p => p.AllowedUserIds);
            perm.Property(p => p.AllowedGroupIds);
        });

        // Supporting indeks for the Azure AI Search indexer (e.g. fetch docuemnts ready to indexing)
        builder.HasIndex(d => new { d.TenantId, d.Status, d.LastSyncedAtUtc })
            .HasDatabaseName("IX_Documents_SyncStatus");
    }
}

