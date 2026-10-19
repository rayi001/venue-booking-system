namespace VenueBookingSystem.Application.Security;

public static class AppPermissions
{
    public const string ClaimType = "permission";

    public static class Users
    {
        public const string View = "users.view";
        public const string ManageStatus = "users.manage-status";
        public const string ManageRoles = "users.manage-roles";
        public const string Delete = "users.delete";
    }

    public static class Bookings
    {
        public const string Manage = "bookings.manage";
        public const string ViewStatistics = "bookings.view-statistics";
    }

    public static class Venues
    {
        public const string Manage = "venues.manage";
    }

    public static class Features
    {
        public const string Manage = "features.manage";
    }

    public static class DocumentTypes
    {
        public const string Manage = "document-types.manage";
    }

    public static class Timetables
    {
        public const string Manage = "timetables.manage";
    }

    public static class AuditLogs
    {
        public const string View = "audit-logs.view";
    }

    public static class Roles
    {
        public const string View = "roles.view";
        public const string Manage = "roles.manage";
    }

    public static IReadOnlyCollection<string> All =>
        new[]
        {
            Users.View,
            Users.ManageStatus,
            Users.ManageRoles,
            Users.Delete,
            Bookings.Manage,
            Bookings.ViewStatistics,
            Venues.Manage,
            Features.Manage,
            DocumentTypes.Manage,
            Timetables.Manage,
            AuditLogs.View,
            Roles.View,
            Roles.Manage
        };
}
