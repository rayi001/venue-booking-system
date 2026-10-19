# Role Management

## How the current setup works

The application uses a **single role per user** model:
- Each user has one `RoleId`
- Each `Role` has a name and description
- JWT tokens include the user's role name and the permissions mapped from that role

Authorization is **permission-based**, not hardcoded to specific role names.

### Main pieces
- `VenueBookingSystem.Infrastructure/Data/Seed/RoleSeeder.cs`
  - Seeds the default roles into the database
- `VenueBookingSystem.Application/Security/RolePermissionMap.cs`
  - Maps each role to the permissions it should have
- `VenueBookingSystem.Application/Security/AppPermissions.cs`
  - Contains the available permission names
- `VenueBookingSystem.Infrastructure/Security/JwtTokenService.cs`
  - Adds role and permission claims to the JWT
- API controllers
  - Use permission policies instead of direct role-name checks

## How to add a new role in the future

If a new role is needed, follow these steps:

### 1. Add the role to the seed data
Update `VenueBookingSystem.Infrastructure/Data/Seed/RoleSeeder.cs` and add the new `Role` entry.

Example roles:
- `JuniorAdmin`
- `DepartmentAdmin`
- `Auditor`
- `Supervisor`

### 2. Map permissions for that role
Update `VenueBookingSystem.Application/Security/RolePermissionMap.cs`.

Decide what the new role can do by assigning permissions such as:
- `users.view`
- `users.manage-status`
- `users.manage-roles`
- `bookings.manage`
- `bookings.view-statistics`
- `venues.manage`
- `features.manage`
- `document-types.manage`
- `timetables.manage`
- `audit-logs.view`
- `roles.view`
- `roles.manage`

### 3. Apply the role to the database
If the database already exists, the new role will not appear automatically unless you:
- run the updated seeder during startup, or
- add the role with a migration or manual SQL insert

### 4. Test the permissions
Log in with a user assigned to the new role and verify:
- the UI shows the correct actions
- API requests succeed where allowed
- forbidden actions are blocked

## Example
If you add a `Supervisor` role, you might give it:
- `bookings.manage`
- `bookings.view-statistics`
- `audit-logs.view`

But not:
- `users.delete`
- `roles.manage`

That way, the role can help with admin work without having full administrator access.

## Important note
Avoid adding more direct checks like:
- `User.IsInRole("Administrator")`
- `Authorize(Roles = "Administrator")`

Use permissions instead. That keeps the app easier to extend later.
