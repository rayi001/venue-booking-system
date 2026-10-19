namespace VenueBookingSystem.Application.Security;

public static class RolePermissionMap
{
    public static class RoleNames
    {
        public const string Administrator = "Administrator";
        public const string JuniorAdmin = "JuniorAdmin";
        public const string Lecturer = "Lecturer";
    }

    private static readonly IReadOnlyDictionary<string, string[]> PermissionsByRole =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [RoleNames.Administrator] = AppPermissions.All.ToArray(),
            [RoleNames.JuniorAdmin] =
            [
                AppPermissions.Users.View,
                AppPermissions.Users.ManageStatus,
                AppPermissions.Bookings.Manage,
                AppPermissions.Bookings.ViewStatistics,
                AppPermissions.Venues.Manage,
                AppPermissions.Features.Manage,
                AppPermissions.DocumentTypes.Manage,
                AppPermissions.Timetables.Manage,
                AppPermissions.AuditLogs.View,
                AppPermissions.Roles.View
            ],
            [RoleNames.Lecturer] =
            [
                AppPermissions.Bookings.Manage
            ]
        };

    public static IReadOnlyCollection<string> GetPermissionsForRole(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            return Array.Empty<string>();
        }

        return PermissionsByRole.TryGetValue(roleName.Trim(), out var permissions)
            ? permissions
            : Array.Empty<string>();
    }

    public static bool HasPermission(string? roleName, string permission)
    {
        return GetPermissionsForRole(roleName).Contains(permission, StringComparer.OrdinalIgnoreCase);
    }
}
