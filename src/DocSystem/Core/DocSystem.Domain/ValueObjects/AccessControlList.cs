namespace DocSystem.Domain.ValueObjects;

public sealed record AccessControlList
{
    //  Required by EF Core for JSON deserialization
    public HashSet<string> AllowedUserIds { get; private set; } = [];
    public HashSet<string> AllowedGroupIds { get; private set; } = [];

    private AccessControlList() { } // For EF Core

    private AccessControlList(HashSet<string> allowedUserIds, HashSet<string> allowedGroupIds)
    {
        AllowedUserIds = allowedUserIds;
        AllowedGroupIds = allowedGroupIds;
    }

    public static AccessControlList Create(IEnumerable<string> userIds, IEnumerable<string> groupIds)
    {
        var users = userIds.Where(u => !string.IsNullOrWhiteSpace(u)).ToHashSet();
        var groups = groupIds.Where(g => !string.IsNullOrWhiteSpace(g)).ToHashSet();

        if (users.Count == 0 && groups.Count == 0)
            throw new InvalidOperationException("Document must have at least one user or one group in ACL.");

        return new AccessControlList(users, groups);
    }

    public bool HasSamePermissionsAs(AccessControlList other) =>
        AllowedUserIds.SetEquals(other.AllowedUserIds) &&
        AllowedGroupIds.SetEquals(other.AllowedGroupIds);
}