
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using DocSystem.Domain.Entities;

namespace DocSystem.Infrastructure.Persistence.Converters;

public sealed class DocumentIdConverter() : ValueConverter<DocumentId, string>(
    id => id.Value,
    value => DocumentId.Create(value));

public sealed class TenantIdConverter() : ValueConverter<TenantId, Guid>(
    id => id.Value,
    value => TenantId.Create(value));