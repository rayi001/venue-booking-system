# Venue Booking System

# Authentication & User Management API Guide

**Last Updated:** 2026-07-25

---

# 1. Clone the Repository

```bash
git clone https://github.com/<organization>/VenueBookingSystem.git
cd VenueBookingSystem
```

Open the solution using:

- Visual Studio 2022
- Visual Studio Code

---

# 2. Restore NuGet Packages

```bash
dotnet restore
```

---

# 3. Configure the Database

Update the connection string in:

```
VenueBookingSystem.Api/appsettings.Development.json
```

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;database=VenueBookingSystem;user=root;password=yourpassword"
  }
}
```

---

# 4. Apply Database Migrations

```bash
dotnet ef database update
```

---

# 5. Run the API

```bash
dotnet run --project VenueBookingSystem.Api
```

Example output:

```
Now listening on:

https://localhost:7123
```

---

# 6. Open Swagger

Open your browser and navigate to:

```
https://localhost:<port>/swagger
```

Example:

```
https://localhost:7123/swagger
```

Swagger provides interactive documentation for all available endpoints.

---

# 7. Recommended Testing Order

```
Register
    ↓
Verify Email
    ↓
Login
    ↓
Copy JWT Token
    ↓
Authorize in Swagger
    ↓
Call Protected APIs
    ↓
Refresh Token
    ↓
Logout
```

---

# 8. Authentication APIs

---

## Register

**POST**

```
/api/auth/register
```

### Request

```json
{
  "email": "student@test.com",
  "password": "Password123!",
  "firstName": "John",
  "lastName": "Smith"
}
```

### Response

```json
{
  "id": "user-guid",
  "email": "student@test.com",
  "firstName": "John",
  "lastName": "Smith"
}
```

Notes

- Password is securely hashed.
- Student role is assigned automatically.
- Verification email/token is generated.
- User cannot log in until the email is verified.

---

## Verify Email

**GET**

```
/api/emailverification/verify?token={verificationToken}
```

Example

```
/api/emailverification/verify?token=xxxxxxxx
```

### Response

```json
{
  "message": "Email verified successfully."
}
```

---

## Resend Verification Email

**POST**

```
/api/emailverification/resend
```

### Request

```json
{
  "email": "student@test.com"
}
```

### Response

```json
{
  "message": "Verification email sent."
}
```

---

## Login

**POST**

```
/api/auth/login
```

### Request

```json
{
  "email": "student@test.com",
  "password": "Password123!"
}
```

### Response

```json
{
  "accessToken": "<jwt-token>",
  "refreshToken": "<refresh-token>",
  "expiresAt": "2026-07-25T12:34:56Z",
  "userId": "guid",
  "email": "student@test.com",
  "firstName": "John",
  "lastName": "Smith",
  "role": "Student"
}
```

Save the following:

- Access Token
- Refresh Token

---

## Refresh Token

**POST**

```
/api/auth/refresh-token
```

### Request

```json
{
  "refreshToken": "<refresh-token>"
}
```

### Response

```json
{
  "accessToken": "<new-access-token>",
  "refreshToken": "<new-refresh-token>",
  "expiresAt": "2026-07-25T13:00:00Z"
}
```

The previous refresh token is revoked after a successful refresh.

---

## Logout

**POST**

```
/api/auth/logout
```

### Request

```json
{
  "refreshToken": "<refresh-token>"
}
```

### Response

```json
{
  "message": "Logged out successfully."
}
```

---

# Password Reset APIs

---

## Request Password Reset

**POST**

```
/api/passwordreset/request
```

### Request

```json
{
  "email": "student@test.com"
}
```

### Response

```json
{
  "message": "Password reset email sent."
}
```

---

## Validate Reset Token

**GET**

```
/api/passwordreset/validate?token={token}
```

### Response

```json
{
  "valid": true
}
```

---

## Reset Password

**POST**

```
/api/passwordreset/reset
```

### Request

```json
{
  "token": "<reset-token>",
  "newPassword": "NewPassword123!"
}
```

### Response

```json
{
  "message": "Password reset successfully."
}
```

---

## Administrator Password Reset

**POST**

```
/api/passwordreset/admin-reset
```

### Request

```json
{
  "userId": "user-guid",
  "newPassword": "Password123!"
}
```

### Response

```json
{
  "message": "Password reset successfully."
}
```

Administrator privileges required.

---

# User APIs

The following APIs require a valid JWT unless otherwise specified.

---

## Get Current User

**GET**

```
/api/user/me
```

Authorization Header

```
Bearer <access-token>
```

### Response

```json
{
  "id": "guid",
  "email": "student@test.com",
  "name": "John Smith",
  "role": "Student"
}
```

---

## Get All Users

**GET**

```
/api/user
```

Administrator only.

Authorization

```
Bearer <access-token>
```

### Response

```json
[
  {
    "id": "guid",
    "email": "student@test.com",
    "firstName": "John",
    "lastName": "Smith",
    "roleId": 2,
    "isActive": true
  }
]
```

---

## Get User by ID

**GET**

```
/api/user/{id}
```

Administrator only.

### Response

```json
{
  "id": "guid",
  "email": "student@test.com",
  "firstName": "John",
  "lastName": "Smith"
}
```

---

## Update User

**PUT**

```
/api/user/{id}
```

Users may update their own profile.

Administrators may update any user.

### Request

```json
{
  "firstName": "John",
  "lastName": "Doe",
  "email": "john.doe@test.com"
}
```

### Response

```json
{
  "id": "guid",
  "email": "john.doe@test.com",
  "firstName": "John",
  "lastName": "Doe"
}
```

---

## Update User Role

**PUT**

```
/api/user/{id}/role
```

Administrator only.

### Request

```json
{
  "roleId": 1
}
```

### Response

```json
{
  "id": "guid",
  "roleId": 1
}
```

---

## Update User Status

**PUT**

```
/api/user/{id}/status
```

Administrator only.

### Request

```json
{
  "isActive": false
}
```

### Response

```json
{
  "id": "guid",
  "isActive": false
}
```

---

## Deactivate User

**DELETE**

```
/api/user/{id}
```

Administrator only.

This endpoint performs a soft delete by setting `IsActive = false`.

### Response

```json
{
  "message": "User deactivated successfully."
}
```

---

# Using JWT in Swagger

1. Log in using `/api/auth/login`.
2. Copy the `accessToken` from the response.
3. Click the **Authorize** button in Swagger.
4. Enter:

```
Bearer <access-token>
```

Example:

```
Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

5. Click **Authorize**.
6. Close the dialog.
7. Test protected endpoints.

---

# Common HTTP Status Codes

| Status | Meaning |
|---------|---------|
| 200 OK | Request completed successfully |
| 201 Created | Resource created |
| 400 Bad Request | Validation or business rule failed |
| 401 Unauthorized | Missing or invalid JWT |
| 403 Forbidden | Insufficient permissions |
| 404 Not Found | Resource not found |
| 500 Internal Server Error | Unexpected server error |

---

# Running Unit Tests

Run all tests:

```bash
dotnet test
```

Run only the test project:

```bash
dotnet test VenueBookingSystem.Tests
```

---

# Authentication Features Implemented

- ✅ User registration
- ✅ Email verification
- ✅ Resend verification email
- ✅ Secure password hashing (PBKDF2)
- ✅ JWT authentication
- ✅ Refresh token support
- ✅ Refresh token rotation
- ✅ Logout with refresh token revocation
- ✅ Password reset
- ✅ Administrator password reset
- ✅ Get current user
- ✅ Update profile
- ✅ Administrator user management
- ✅ Activate/deactivate users
- ✅ Soft delete users
- ✅ Role-based authorization for administrator endpoints

---

# Notes

Before sharing this guide with the team, verify that:

- The API endpoint paths match the current controllers.
- The sample request and response bodies reflect the current DTOs.
- The configured port matches your development environment.
- The Git repository URL is updated with the actual organization and repository name.

Once verified, commit this file as `Auth.md` in the repository so all contributors can follow the same setup and testing process.