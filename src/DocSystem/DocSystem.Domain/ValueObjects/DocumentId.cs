namespace DocSystem.Domain.ValueObjects;

public readonly record struct DocumentId(string Value)
{
    public static DocumentId Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("DocumentId cannot be empty.", nameof(value));
        return new DocumentId(value);
    }
}

public readonly record struct TenantId(Guid Value)
{
    public static TenantId Create(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(value));
        return new TenantId(value);
    }
}

